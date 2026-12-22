// TimeLight Animal Dung and Slobber: procedural 3D audio via official API 4 ModContext.Streams.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Meitou.Game.Audio;
using Meitou.Modding;

namespace TimeLightAnimalDung
{
    internal static class AnimalSoundEngine
    {
        public const int SampleRate = AnimalAudioSpec.SampleRate;
        private const float SlobberReach = 55.0f;
        private const float FliesReach = 62.0f;
        private const int MaxFlyStreams = 2;

        private sealed class FlySlot
        {
            public AnimalFliesStream Stream;
            public ModStream Handle;
            public Vector3 Pos;
            public float Ramp;
        }

        private sealed class WavRecorder
        {
            private readonly string _path;
            private readonly FileStream _fs;
            private readonly BinaryWriter _bw;
            private readonly float[] _monoScratch = new float[2400];
            private long _dataBytes;
            private uint _windRng = 0x51A7BEEFu;
            private float _windLp1;
            private float _windLp2;
            private double _windPhase;

            public WavRecorder(string path)
            {
                _path = path;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                _fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
                _bw = new BinaryWriter(_fs);
                WriteHeader(0);
            }

            public string PathOnDisk => _path;

            public void WriteSilence(int frames)
            {
                if (frames <= 0) return;
                Span<byte> zeros = stackalloc byte[256];
                zeros.Clear();
                int bytes = frames * 4;
                while (bytes > 0)
                {
                    int n = Math.Min(bytes, zeros.Length);
                    _bw.Write(zeros.Slice(0, n));
                    _dataBytes += n;
                    bytes -= n;
                }
            }

            public void MixFrame(
                float dtSec,
                Vector3 camEye,
                Vector3 camTarget,
                bool hasMouth,
                Vector3 mouthPos,
                AnimalSlobberStream mouthStream,
                List<FlySlot> flies,
                float masterVol)
            {
                int frames = Math.Clamp((int)MathF.Round(dtSec * SampleRate), 1, _monoScratch.Length);
                Span<float> left = stackalloc float[frames];
                Span<float> right = stackalloc float[frames];
                left.Clear();
                right.Clear();

                Vector3 camFwd = camTarget - camEye;
                if (camFwd.LengthSquared() < 1e-4f) camFwd = new Vector3(0f, -0.3f, 1f);
                else camFwd = Vector3.Normalize(camFwd);

                Vector3 camRight = Vector3.Cross(camFwd, Vector3.UnitY);
                if (camRight.LengthSquared() < 1e-4f) camRight = Vector3.UnitX;
                else camRight = Vector3.Normalize(camRight);

                float windFreq = 2f * MathF.Sin(MathF.PI * 260f / SampleRate);
                for (int i = 0; i < frames; i++)
                {
                    _windRng ^= _windRng << 13;
                    _windRng ^= _windRng >> 17;
                    _windRng ^= _windRng << 5;
                    float wn = ((_windRng & 0xFFFFFF) / (float)0x800000) - 1.0f;
                    _windLp1 += windFreq * (wn - _windLp1);
                    _windLp2 += windFreq * (_windLp1 - _windLp2);
                    _windPhase += 1.0 / SampleRate;
                    float gust = 0.65f + 0.35f * MathF.Sin((float)_windPhase * 1.15f);
                    float w = _windLp2 * (0.018f * gust * Math.Min(masterVol, 1.5f));
                    left[i] += w;
                    right[i] += w * 0.96f;
                }

                if (hasMouth && mouthStream != null)
                {
                    MixSpatial(mouthStream, mouthPos, SlobberReach, 1.05f, camEye, camRight, frames, left, right);
                }

                if (_tapDrop != null && !_tapDrop.Finished)
                    MixSpatial(_tapDrop, _dropPosition, FliesReach, 1f, camEye, camRight, frames, left, right);

                for (int i = 0; i < flies.Count; i++)
                {
                    var fl = flies[i];
                    if (fl.Stream != null && fl.Ramp > 0.01f)
                    {
                        MixSpatial(fl.Stream, fl.Pos, FliesReach, 1.10f, camEye, camRight, frames, left, right);
                    }
                }

                for (int i = 0; i < frames; i++)
                {
                    float l = MathF.Tanh(left[i]);
                    float r = MathF.Tanh(right[i]);
                    short sl = (short)Math.Clamp((int)MathF.Round(l * 32760f), short.MinValue, short.MaxValue);
                    short sr = (short)Math.Clamp((int)MathF.Round(r * 32760f), short.MinValue, short.MaxValue);
                    _bw.Write(sl);
                    _bw.Write(sr);
                }
                _dataBytes += frames * 4L;
            }

            private void MixSpatial(
                ISampleStream stream,
                Vector3 pos,
                float reach,
                float gainBoost,
                Vector3 camEye,
                Vector3 camRight,
                int frames,
                Span<float> left,
                Span<float> right)
            {
                Vector3 delta = pos - camEye;
                float dist = delta.Length();
                float atten = 1.0f - Math.Clamp(dist / Math.Max(reach, 1f), 0f, 1f);
                if (atten <= 0.005f) return;

                atten *= gainBoost;
                float pan = dist > 0.25f ? Math.Clamp(Vector3.Dot(delta / dist, camRight), -1f, 1f) : 0f;
                float angle = (pan * 0.5f + 0.5f) * (MathF.PI * 0.5f);
                float gl = MathF.Cos(angle) * atten * 1.35f;
                float gr = MathF.Sin(angle) * atten * 1.35f;

                var buf = _monoScratch.AsSpan(0, frames);
                buf.Clear();
                stream.Read(buf);
                for (int i = 0; i < frames; i++)
                {
                    float s = buf[i];
                    left[i] += s * gl;
                    right[i] += s * gr;
                }
            }

            public long Finish()
            {
                _bw.Flush();
                _fs.Seek(0, SeekOrigin.Begin);
                WriteHeader((uint)Math.Min(_dataBytes, uint.MaxValue - 44));
                _bw.Dispose();
                _fs.Dispose();
                return _dataBytes;
            }

            private void WriteHeader(uint dataBytes)
            {
                const int channels = 2;
                const int bitsPerSample = 16;
                int byteRate = SampleRate * channels * (bitsPerSample / 8);
                short blockAlign = (short)(channels * (bitsPerSample / 8));

                _bw.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
                _bw.Write(36u + dataBytes);
                _bw.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
                _bw.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                _bw.Write(16u);
                _bw.Write((ushort)1);
                _bw.Write((ushort)channels);
                _bw.Write((uint)SampleRate);
                _bw.Write((uint)byteRate);
                _bw.Write((ushort)blockAlign);
                _bw.Write((ushort)bitsPerSample);
                _bw.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
                _bw.Write(dataBytes);
            }
        }

        private static ModContext _context;
        private static AnimalSlobberStream _slobberStream;
        private static ModStream _slobberHandle;
        private static AnimalSlobberStream _tapSlobber;
        private static AnimalDumpStream _liveDrop, _tapDrop;
        private static Vector3 _dropPosition;
        private static ModStream _dropHandle;
        private static float _dropTime;
        private static float _prevNearestJawGap = -1f;
        private static bool _hasNearestMouth;
        private static Vector3 _nearestMouthPos;

        private static readonly List<FlySlot> LiveFlies = new(MaxFlyStreams);
        private static readonly List<FlySlot> TapFlies = new(MaxFlyStreams);

        private static readonly object TapLock = new();
        private static WavRecorder _wavRecorder;

        public static int ActiveStreamCount
        {
            get
            {
                int count = 0;
                if (_dropHandle != null && _dropHandle.Alive) count++;
                if (_slobberHandle != null && _slobberHandle.Alive) count++;
                for (int i = 0; i < LiveFlies.Count; i++)
                {
                    if (LiveFlies[i].Handle != null && LiveFlies[i].Handle.Alive) count++;
                }
                return count;
            }
        }

        public static void Initialize(ModContext context)
        {
            StopAll();
            _context = context;
        }

        public static bool StartRecordingWav(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            lock (TapLock)
            {
                try
                {
                    if (_wavRecorder != null)
                    {
                        _wavRecorder.Finish();
                        _wavRecorder = null;
                    }
                    TapFlies.Clear();
                    _tapSlobber = new AnimalSlobberStream(seed: 1337u);
                    _wavRecorder = new WavRecorder(path.Trim());
                    return true;
                }
                catch
                {
                    _wavRecorder = null;
                    return false;
                }
            }
        }

        public static (bool Ok, string Path, long Bytes) StopRecordingWav()
        {
            lock (TapLock)
            {
                if (_wavRecorder == null) return (false, "", 0L);
                string p = _wavRecorder.PathOnDisk;
                long bytes = _wavRecorder.Finish();
                _wavRecorder = null;
                _tapSlobber = null;
                _tapDrop = null;
                TapFlies.Clear();
                return (true, p, bytes);
            }
        }

        private static void StopDrop()
        {
            if (_dropHandle != null && _dropHandle.Alive)
                try { _context?.Streams.Stop(_dropHandle, .06f); } catch { }
            _dropHandle = null;
            _liveDrop = _tapDrop = null;
        }

        public static void TriggerDump(Vector3 groundPos, Vector3 dropOrigin, float scale, float seed, float volume, float pitch = 1f, DungStyle style = DungStyle.HorseBolus)
        {
            var cfg = AnimalDungConfig.Current;
            if (!cfg.On || !cfg.DungEnabled || !cfg.SoundEffectsEnabled || !cfg.DungSoundEnabled || volume <= 0.01f) return;
            // One nearby drop at a time, even when the console triggers a whole herd.
            if (_liveDrop != null && _dropTime < AnimalDumpStream.TotalDurationSec) return;
            StopDrop();
            _dropTime = 0;
            _dropPosition = Vector3.Lerp(groundPos, dropOrigin, .4f);
            float height = dropOrigin.Y - groundPos.Y;
            uint tone = BitConverter.SingleToUInt32Bits(seed);
            _liveDrop = new AnimalDumpStream(height, scale, tone, pitch, style);
            _liveDrop.SetState(false, volume);
            try { _dropHandle = _context?.Streams.Play(_liveDrop, SampleRate, _dropPosition, -4.0f, FliesReach); } catch { }
            lock (TapLock)
                if (_wavRecorder != null) _tapDrop = new AnimalDumpStream(height, scale, tone, pitch, style);
        }

        internal static void Update(
            AnimalDungConfigData cfg,
            bool paused,
            float realDt,
            Vector3 camEye,
            Vector3 camTarget,
            List<AnimalDungRuntime.AnimalCandidate> animals,
            List<AnimalDungRuntime.DungPile> piles,
            double simTimeAccum)
        {
            if (cfg == null || !cfg.On || !cfg.SoundEffectsEnabled || cfg.SoundVolume <= 0.01f)
            {
                StopLiveStreams();
                WritePausedTapSilence(paused, realDt);
                return;
            }

            float vol = Math.Clamp(cfg.SoundVolume, 0f, 2f);
            _hasNearestMouth = false;
            float mouthActivity = 0f;
            float jawDelta = 0f;
            float mouthPitch = 1.0f;

            if (animals != null && animals.Count > 0)
            {
                AnimalDungRuntime.AnimalCandidate best = animals[0];
                float bestDSq = float.MaxValue;
                for (int i = 0; i < animals.Count; i++)
                {
                    float dSq = Vector3.DistanceSquared(animals[i].UpC, camEye);
                    if (dSq < bestDSq)
                    {
                        bestDSq = dSq;
                        best = animals[i];
                    }
                }

                if (bestDSq <= SlobberReach * SlobberReach * 1.44f)
                {
                    _hasNearestMouth = true;
                    _nearestMouthPos = (best.UpC + best.LoC) * 0.5f;
                    mouthActivity = Math.Clamp(best.Activity * best.FadeWeight, 0.05f, 1.5f);
                    mouthPitch = best.AudioPitch;
                    if (_prevNearestJawGap >= 0f && realDt > 0.0005f)
                    {
                        jawDelta = MathF.Abs(best.JawGap - _prevNearestJawGap) / Math.Max(realDt, 0.01f);
                    }
                    _prevNearestJawGap = best.JawGap;
                }
                else
                {
                    _prevNearestJawGap = -1f;
                }
            }
            else
            {
                _prevNearestJawGap = -1f;
            }

            if (_hasNearestMouth && !paused)
            {
                if (_slobberHandle == null || !_slobberHandle.Alive)
                {
                    _slobberStream = new AnimalSlobberStream(seed: 917u);
                    _slobberStream.SetFrameState(true, false, vol, jawDelta, mouthActivity, cfg.WetnessStrength, mouthPitch);
                    try
                    {
                        _slobberHandle = _context?.Streams.Play(_slobberStream, SampleRate, _nearestMouthPos, -4.0f, SlobberReach);
                    }
                    catch { _slobberHandle = null; }
                }
                else
                {
                    _slobberStream.SetFrameState(true, false, vol, jawDelta, mouthActivity, cfg.WetnessStrength, mouthPitch);
                    try { _context?.Streams.Move(_slobberHandle, _nearestMouthPos); } catch { }
                }
            }
            else
            {
                _slobberStream?.SetFrameState(false, paused, vol, 0f, 0f, 0f, mouthPitch);
                if (!_hasNearestMouth && _slobberHandle != null && _slobberHandle.Alive)
                {
                    try { _context?.Streams.Stop(_slobberHandle, 0.35f); } catch { }
                    _slobberHandle = null;
                }
            }

            UpdateFliesStreams(cfg, paused, vol, camEye, piles, simTimeAccum);
            if (_liveDrop != null)
            {
                if (!paused) _dropTime += realDt;
                _liveDrop.SetState(paused, vol);
                _tapDrop?.SetState(paused, vol);
                if (!cfg.DungEnabled || !cfg.DungSoundEnabled || piles == null || piles.Count == 0 ||
                    _dropTime > AnimalDumpStream.TotalDurationSec + .25f) StopDrop();
            }

            lock (TapLock)
            {
                if (_wavRecorder != null)
                {
                    if (paused || realDt <= 0.0001f)
                    {
                        _wavRecorder.WriteSilence(Math.Clamp((int)MathF.Round(Math.Max(realDt, 0.01f) * SampleRate), 1, 2400));
                    }
                    else
                    {
                        _tapSlobber?.SetFrameState(_hasNearestMouth, false, vol, jawDelta, mouthActivity, cfg.WetnessStrength, mouthPitch);
                        SyncTapFlies(cfg, vol, camEye, piles, simTimeAccum);
                        _wavRecorder.MixFrame(
                            realDt,
                            camEye,
                            camTarget,
                            _hasNearestMouth,
                            _nearestMouthPos,
                            _tapSlobber,
                            TapFlies,
                            vol);
                    }
                }
            }
        }

        private static void WritePausedTapSilence(bool paused, float realDt)
        {
            lock (TapLock)
            {
                if (_wavRecorder != null && realDt > 0.0001f)
                {
                    _wavRecorder.WriteSilence(Math.Clamp((int)MathF.Round(realDt * SampleRate), 1, 2400));
                }
            }
        }

        private static void UpdateFliesStreams(
            AnimalDungConfigData cfg,
            bool paused,
            float vol,
            Vector3 camEye,
            List<AnimalDungRuntime.DungPile> piles,
            double simTimeAccum)
        {
            if (!cfg.DungEnabled || !cfg.DungFlies || piles == null || piles.Count == 0 || paused)
            {
                for (int i = 0; i < LiveFlies.Count; i++)
                {
                    LiveFlies[i].Stream?.SetState(paused, vol, 0f);
                    if (!paused && LiveFlies[i].Handle != null && LiveFlies[i].Handle.Alive)
                    {
                        try { _context?.Streams.Stop(LiveFlies[i].Handle, 0.4f); } catch { }
                    }
                }
                if (!paused) LiveFlies.Clear();
                return;
            }

            Span<int> bestIdx = stackalloc int[MaxFlyStreams];
            Span<float> bestDist = stackalloc float[MaxFlyStreams];
            for (int k = 0; k < MaxFlyStreams; k++)
            {
                bestIdx[k] = -1;
                bestDist[k] = FliesReach * FliesReach * 1.44f;
            }

            for (int i = 0; i < piles.Count; i++)
            {
                var p = piles[i];
                float ageSec = (float)Math.Max(0.0, simTimeAccum - p.SpawnSimTime);
                if (ageSec <= 4.5f || ageSec >= p.LifetimeSec - 18.0f) continue;

                Vector3 pos = p.GroundPos + new Vector3(0f, p.Height * 0.95f, 0f);
                float dSq = Vector3.DistanceSquared(pos, camEye);
                if (dSq >= bestDist[MaxFlyStreams - 1]) continue;

                for (int k = 0; k < MaxFlyStreams; k++)
                {
                    if (dSq < bestDist[k])
                    {
                        for (int m = MaxFlyStreams - 1; m > k; m--)
                        {
                            bestIdx[m] = bestIdx[m - 1];
                            bestDist[m] = bestDist[m - 1];
                        }
                        bestIdx[k] = i;
                        bestDist[k] = dSq;
                        break;
                    }
                }
            }

            int wanted = 0;
            for (int k = 0; k < MaxFlyStreams; k++)
            {
                if (bestIdx[k] >= 0) wanted++;
            }

            while (LiveFlies.Count > wanted)
            {
                int last = LiveFlies.Count - 1;
                if (LiveFlies[last].Handle != null && LiveFlies[last].Handle.Alive)
                {
                    try { _context?.Streams.Stop(LiveFlies[last].Handle, 0.35f); } catch { }
                }
                LiveFlies.RemoveAt(last);
            }

            int slotIdx = 0;
            for (int k = 0; k < MaxFlyStreams; k++)
            {
                if (bestIdx[k] < 0) continue;
                var p = piles[bestIdx[k]];
                float ageSec = (float)Math.Max(0.0, simTimeAccum - p.SpawnSimTime);
                float ramp = Math.Clamp((ageSec - 4.5f) / 5.0f, 0.05f, 1.0f);
                Vector3 pos = p.GroundPos + new Vector3(0f, p.Height * 0.95f, 0f);

                if (slotIdx >= LiveFlies.Count)
                {
                    var fs = new AnimalFliesStream((uint)(301 + slotIdx * 97));
                    fs.SetState(false, vol, ramp);
                    ModStream handle = null;
                    try { handle = _context?.Streams.Play(fs, SampleRate, pos, -3.5f, FliesReach); } catch { }
                    LiveFlies.Add(new FlySlot { Stream = fs, Handle = handle, Pos = pos, Ramp = ramp });
                }
                else
                {
                    var slot = LiveFlies[slotIdx];
                    slot.Pos = pos;
                    slot.Ramp = ramp;
                    slot.Stream.SetState(false, vol, ramp);
                    if (slot.Handle == null || !slot.Handle.Alive)
                    {
                        try { slot.Handle = _context?.Streams.Play(slot.Stream, SampleRate, pos, -3.5f, FliesReach); } catch { }
                    }
                    else
                    {
                        try { _context?.Streams.Move(slot.Handle, pos); } catch { }
                    }
                }
                slotIdx++;
            }
        }

        private static void SyncTapFlies(
            AnimalDungConfigData cfg,
            float vol,
            Vector3 camEye,
            List<AnimalDungRuntime.DungPile> piles,
            double simTimeAccum)
        {
            if (!cfg.DungEnabled || !cfg.DungFlies || piles == null || piles.Count == 0)
            {
                TapFlies.Clear();
                return;
            }

            // Retain phase and filter memory between recording blocks.
            int count = 0;
            for (int i = 0; i < piles.Count && count < MaxFlyStreams; i++)
            {
                var p = piles[i];
                float ageSec = (float)Math.Max(0.0, simTimeAccum - p.SpawnSimTime);
                if (ageSec <= 4.5f || ageSec >= p.LifetimeSec - 18.0f) continue;

                Vector3 pos = p.GroundPos + new Vector3(0f, p.Height * 0.95f, 0f);
                if (Vector3.DistanceSquared(pos, camEye) > FliesReach * FliesReach * 1.44f) continue;

                float ramp = Math.Clamp((ageSec - 4.5f) / 5.0f, 0.05f, 1.0f);
                if (count == TapFlies.Count)
                    TapFlies.Add(new FlySlot { Stream = new AnimalFliesStream((uint)(701 + i * 53)) });
                var slot = TapFlies[count++];
                slot.Stream.SetState(false, vol, ramp);
                slot.Pos = pos;
                slot.Ramp = ramp;
            }
            if (count < TapFlies.Count) TapFlies.RemoveRange(count, TapFlies.Count - count);
        }

        public static void StopLiveStreams()
        {
            StopDrop();
            if (_slobberHandle != null)
            {
                if (_slobberHandle.Alive)
                {
                    try { _context?.Streams.Stop(_slobberHandle, 0.25f); } catch { }
                }
                _slobberHandle = null;
            }
            _slobberStream = null;
            _hasNearestMouth = false;
            _prevNearestJawGap = -1f;

            for (int i = 0; i < LiveFlies.Count; i++)
            {
                if (LiveFlies[i].Handle != null && LiveFlies[i].Handle.Alive)
                {
                    try { _context?.Streams.Stop(LiveFlies[i].Handle, 0.25f); } catch { }
                }
            }
            LiveFlies.Clear();
        }

        public static void StopAll()
        {
            StopLiveStreams();
            StopRecordingWav();
        }
    }
}
