// TimeLight Animal Dung and Slobber: pure procedural ISampleStream DSP generators with species pitch scaling.
// Copyright (C) 2026 TimeLight contributors
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
#if !NO_MEITOU_REFS
using Meitou.Game.Audio;
#endif

namespace TimeLightAnimalDung
{
    internal static class AnimalAudioSpec
    {
        public const int SampleRate = 24000;
    }

#if !NO_MEITOU_REFS
    public sealed class AnimalSlobberStream : ISampleStream
#else
    public sealed class AnimalSlobberStream
#endif
    {
        private uint _rng;
        private volatile bool _active = true;
        private volatile bool _paused;
        private volatile float _volume = 1.0f;
        private volatile float _jawDelta;
        private volatile float _activity = 0.35f;
        private volatile float _wetness = 1.0f;
        private volatile float _pitch = 1.0f;

        private float _smackCountdown = 0.06f;
        private float _dripCountdown = 0.24f;
        private float _smackEnv;
        private float _smackFreq = 320f;
        private float _smackPhase;
        private float _dripEnv;
        private float _dripFreq = 540f;
        private float _dripPhase;

        private float _svfLp;
        private float _svfBp;

        public AnimalSlobberStream(uint seed = 917u)
        {
            _rng = seed == 0u ? 917u : seed;
        }

        public void SetFrameState(bool active, bool paused, float volume, float jawDelta, float activity, float wetness, float pitch = 1.0f)
        {
            _active = active;
            _paused = paused;
            _volume = Math.Clamp(volume, 0f, 2f);
            _jawDelta = Math.Clamp(jawDelta, 0f, 12f);
            _activity = Math.Clamp(activity, 0.05f, 1.5f);
            _wetness = Math.Clamp(wetness, 0f, 2f);
            _pitch = Math.Clamp(pitch, 0.55f, 2.0f);
        }

        private float NextRand01()
        {
            uint x = _rng;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rng = x == 0u ? 917u : x;
            return (_rng & 0x00FFFFFFu) / (float)0x01000000u;
        }

        public void Read(Span<float> buffer)
        {
            const float dt = 1.0f / AnimalAudioSpec.SampleRate;
            if (_paused || !_active || _volume <= 0.001f || _wetness <= 0.01f)
            {
                buffer.Clear();
                return;
            }

            float vol = _volume * Math.Clamp(_wetness * 0.75f + 0.25f, 0.2f, 1.5f);
            float rateMul = Math.Clamp(0.85f + _activity * 0.65f + _jawDelta * 0.35f, 0.6f, 2.8f);
            float pitch = _pitch;

            for (int i = 0; i < buffer.Length; i++)
            {
                _smackCountdown -= dt * rateMul;
                if (_smackCountdown <= 0f)
                {
                    _smackCountdown = 0.09f + 0.20f * NextRand01();
                    _smackEnv = 0.48f + 0.52f * NextRand01();
                    _smackFreq = (240f + 420f * NextRand01()) * pitch;
                }

                _dripCountdown -= dt * rateMul;
                if (_dripCountdown <= 0f)
                {
                    _dripCountdown = 0.14f + 0.28f * NextRand01();
                    _dripEnv = 0.42f + 0.58f * NextRand01();
                    _dripFreq = (480f + 560f * NextRand01()) * pitch;
                }

                float noise = NextRand01() * 2.0f - 1.0f;
                float fCut = 2.0f * MathF.Sin(MathF.PI * Math.Clamp(_smackFreq * (1.25f - 0.5f * _smackEnv), 180f, 3600f) / AnimalAudioSpec.SampleRate);
                float hp = noise - _svfLp - 0.34f * _svfBp;
                _svfBp += fCut * hp;
                _svfLp += fCut * _svfBp;

                _smackPhase += _smackFreq * (1.0f - 0.35f * (1.0f - _smackEnv)) * dt;
                if (_smackPhase > 1f) _smackPhase -= 1f;
                float squelch = (_svfBp * 0.62f + MathF.Sin(_smackPhase * MathF.Tau) * 0.22f) * _smackEnv;

                _dripFreq = MathF.Min(1700f, _dripFreq + 1650f * dt);
                _dripPhase += _dripFreq * dt;
                if (_dripPhase > 1f) _dripPhase -= 1f;
                float drip = MathF.Sin(_dripPhase * MathF.Tau) * _dripEnv * 0.45f;

                _smackEnv *= MathF.Exp(-26.0f * dt);
                _dripEnv *= MathF.Exp(-42.0f * dt);

                float s = MathF.Tanh((squelch * 0.55f + drip * 0.48f) * vol * 0.72f);
                buffer[i] = float.IsFinite(s) ? s : 0f;
            }
        }
    }

#if !NO_MEITOU_REFS
    public sealed class AnimalDumpStream : ISampleStream
#else
    public sealed class AnimalDumpStream
#endif
    {
        public const float TotalDurationSec = 4.2f;
        private static readonly short[][] HorseClips = ReadClipSet(
            "TimeLightAnimalDung.dung_drop_0.pcm",
            "TimeLightAnimalDung.dung_drop_1.pcm",
            "TimeLightAnimalDung.dung_drop_2.pcm");
        private static readonly short[][] CowClips = ReadClipSet(
            "TimeLightAnimalDung.dung_cow_0.pcm",
            "TimeLightAnimalDung.dung_cow_1.pcm");
        private static readonly short[][] ApeClips =
        {
            CowClips[0],
            HorseClips[1],
            HorseClips[2],
        };
        private static readonly short[][] DogClips = ReadClipSet(
            "TimeLightAnimalDung.dung_dog_0.pcm");
        private static readonly short[][] GoatClips = ReadClipSet(
            "TimeLightAnimalDung.dung_goat_0.pcm");

        private readonly short[] _clip;
        private readonly double _rate;
        private readonly int _delaySamples;
        private readonly int _fadeOutSamples;
        private volatile bool _paused;
        private volatile float _volume = 1f;
        private float _currentGain;
        private int _delayDone;
        private double _pos;

        public bool Finished => _pos >= _clip.Length - 1;

        private static short[][] ReadClipSet(params string[] names)
        {
            var asm = typeof(AnimalDumpStream).Assembly;
            var clips = new short[names.Length][];
            for (int i = 0; i < names.Length; i++)
            {
                using var s = asm.GetManifestResourceStream(names[i]);
                if (s == null)
                    throw new InvalidOperationException("Missing embedded audio resource: " + names[i]);
                var data = new short[checked((int)s.Length / 2)];
                s.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(data.AsSpan()));
                clips[i] = data;
            }
            return clips;
        }

        public AnimalDumpStream(float dropHeight, float scale = 1f, uint seed = 71u, float pitch = 1f, DungStyle style = DungStyle.HorseBolus)
        {
            short[][] bank = style switch
            {
                DungStyle.CowPatty => CowClips,
                DungStyle.ApeMound => ApeClips,
                DungStyle.CanineLogs => DogClips,
                DungStyle.GoatPellets => GoatClips,
                _ => HorseClips,
            };
            _clip = bank[(int)(seed % (uint)bank.Length)];
            float baseRate = style switch
            {
                DungStyle.HorseBolus => Math.Clamp(pitch, 0.86f, 1.18f),
                DungStyle.ApeMound => 0.94f,
                _ => 1.0f,
            };
            float jitter = 0.95f + 0.10f * (((seed * 2654435761u) >> 24) / 255f);
            float scaleFactor = MathF.Pow(Math.Clamp(scale, 0.65f, 1.8f), 0.15f);
            _rate = Math.Clamp(baseRate * jitter / scaleFactor, 0.85f, 1.18f);
            float fallSec = MathF.Sqrt(2f * Math.Clamp(dropHeight, 1f, 35f) / 58f);
            _delaySamples = Math.Clamp((int)(fallSec * 0.72f * AnimalAudioSpec.SampleRate), 0, (int)(0.65f * AnimalAudioSpec.SampleRate));
            _fadeOutSamples = Math.Max(1, AnimalAudioSpec.SampleRate / 100);
        }

        public void SetState(bool paused, float volume)
        {
            _paused = paused;
            _volume = Math.Clamp(volume, 0f, 2f);
        }

        // Streams one of three embedded CC0 layered wet manure drop recordings
        // with linear-interpolated species pitch/scale resampling and zero allocations.
        public void Read(Span<float> buffer)
        {
            if (_paused || Finished) { buffer.Clear(); return; }
            float target = _volume;
            int lastIdx = _clip.Length - 1;
            int fadeStart = Math.Max(0, lastIdx - _fadeOutSamples);
            for (int i = 0; i < buffer.Length; i++)
            {
                if (_delayDone < _delaySamples)
                {
                    _delayDone++;
                    buffer[i] = 0f;
                    continue;
                }
                if (_pos >= lastIdx)
                {
                    buffer.Slice(i).Clear();
                    return;
                }

                _currentGain += 0.01f * (target - _currentGain);
                int idx = (int)_pos;
                float frac = (float)(_pos - idx);
                float s0 = _clip[idx] * (1f / 32768f);
                float s1 = _clip[idx + 1] * (1f / 32768f);
                float s = s0 + (s1 - s0) * frac;
                if (idx >= fadeStart)
                {
                    float remain = Math.Clamp((float)(lastIdx - _pos) / _fadeOutSamples, 0f, 1f);
                    s *= remain;
                }
                float outSample = MathF.Tanh(s * _currentGain);
                buffer[i] = float.IsFinite(outSample) ? outSample : 0f;
                _pos += _rate;
            }
        }
    }

#if !NO_MEITOU_REFS
    public sealed class AnimalFliesStream : ISampleStream
#else
    public sealed class AnimalFliesStream
#endif
    {
        // Real housefly field recording, mono 24 kHz. The seam is crossfaded offline.
        // Load before audio callbacks and share one immutable copy across all piles.
        private static readonly short[] Clip = ReadClip();
        private int _pos;
        private volatile bool _paused;
        private volatile float _gain = 1f;
        private float _current;

        private static short[] ReadClip()
        {
            using var s = typeof(AnimalFliesStream).Assembly.GetManifestResourceStream("TimeLightAnimalDung.housefly.pcm");
            var data = new short[checked((int)s.Length / 2)];
            s.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(data.AsSpan()));
            return data;
        }

        public AnimalFliesStream(uint seed = 301u)
        {
            _pos = (int)((seed * 7919u) % (uint)Clip.Length);
        }

        public void SetState(bool paused, float volume, float ramp)
        {
            _paused = paused;
            _gain = Math.Clamp(volume, 0f, 2f) * Math.Clamp(ramp, 0f, 1f);
        }

        public void Read(Span<float> buffer)
        {
            if (_paused) { buffer.Clear(); _current = 0f; return; }
            float target = _gain;
            for (int i = 0; i < buffer.Length; i++)
            {
                _current += .0025f * (target - _current);
                buffer[i] = Math.Clamp(Clip[_pos] * (_current / 32768f), -1f, 1f);
                if (++_pos == Clip.Length) _pos = 0;
            }
        }
    }
}
