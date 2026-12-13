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
        public const float TotalDurationSec = 3.8f;

        private readonly float[] _landTimes = new float[6];
        private readonly bool[] _triggered = new bool[6];
        private readonly bool[] _exitTriggered = new bool[6];
        private readonly float _pitch;
        private uint _rng;
        private volatile bool _paused;
        private volatile float _volume = 1.0f;

        private float _elapsed;
        private float _gruntPhase;
        private float _exitPopEnv;
        private float _exitPopPhase;
        private float _exitPopFreq = 160f;
        private float _splatEnv;
        private float _splatFreq = 180f;
        private float _thudPhase;
        private float _thudFreq = 95f;
        private float _svfLp;
        private float _svfBp;

        public AnimalDumpStream(float dropHeight, float scale = 1.0f, uint seed = 71u, float pitch = 1.0f)
        {
            _rng = seed == 0u ? 71u : seed;
            _pitch = Math.Clamp(pitch, 0.6f, 2.0f);
            float safeH = Math.Clamp(dropHeight, 2.0f, 35.0f);
            float baseFall = MathF.Sqrt(2.0f * safeH / 58.0f);
            for (int b = 0; b < 6; b++)
            {
                _landTimes[b] = b * 0.34f + baseFall;
            }
        }

        public void SetState(bool paused, float volume)
        {
            _paused = paused;
            _volume = Math.Clamp(volume, 0f, 2f);
        }

        private float NextRand01()
        {
            uint x = _rng;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rng = x == 0u ? 71u : x;
            return (_rng & 0x00FFFFFFu) / (float)0x01000000u;
        }

        public void Read(Span<float> buffer)
        {
            const float dt = 1.0f / AnimalAudioSpec.SampleRate;
            if (_paused || _volume <= 0.001f || _elapsed >= TotalDurationSec + 0.3f)
            {
                buffer.Clear();
                return;
            }

            float vol = _volume;
            for (int i = 0; i < buffer.Length; i++)
            {
                _elapsed += dt;
                float sample = 0f;

                if (_elapsed < 0.72f)
                {
                    float gEnv = Math.Clamp(_elapsed / 0.08f, 0f, 1f) * (1.0f - Math.Clamp((_elapsed - 0.14f) / 0.56f, 0f, 1f));
                    float gPitch = (88f - 28f * Math.Clamp(_elapsed / 0.65f, 0f, 1f)) * _pitch;
                    _gruntPhase += gPitch * dt;
                    if (_gruntPhase > 1f) _gruntPhase -= 1f;
                    float pw = _gruntPhase * MathF.Tau;
                    float gruntWave = MathF.Sin(pw) * 0.62f + MathF.Sin(pw * 2f) * 0.28f + MathF.Sin(pw * 3f) * 0.12f;
                    float breath = (NextRand01() * 2f - 1f) * 0.18f;
                    sample += (gruntWave + breath) * gEnv * 0.42f;
                }

                for (int b = 0; b < 6; b++)
                {
                    float exitAt = b * 0.34f;
                    if (!_exitTriggered[b] && _elapsed >= exitAt)
                    {
                        _exitTriggered[b] = true;
                        _exitPopEnv = 0.52f + 0.24f * NextRand01();
                        _exitPopFreq = (140f + 22f * NextRand01()) * _pitch;
                    }
                    if (!_triggered[b] && _elapsed >= _landTimes[b])
                    {
                        _triggered[b] = true;
                        _splatEnv = 0.85f + 0.15f * NextRand01();
                        _thudFreq = (108f - b * 4f) * _pitch;
                        _splatFreq = (320f + 180f * NextRand01()) * _pitch;
                    }
                }

                if (_exitPopEnv > 0.002f)
                {
                    _exitPopFreq = MathF.Min(380f, _exitPopFreq + 1800f * dt);
                    _exitPopPhase += _exitPopFreq * dt;
                    if (_exitPopPhase > 1f) _exitPopPhase -= 1f;
                    float wetPop = (MathF.Sin(_exitPopPhase * MathF.Tau) * 0.65f + (NextRand01() * 2f - 1f) * 0.35f) * _exitPopEnv * 0.44f;
                    sample += wetPop;
                    _exitPopEnv *= MathF.Exp(-48.0f * dt);
                }

                if (_splatEnv > 0.002f)
                {
                    _thudFreq = MathF.Max(38f, _thudFreq - 260f * dt);
                    _thudPhase += _thudFreq * dt;
                    if (_thudPhase > 1f) _thudPhase -= 1f;
                    float thud = MathF.Sin(_thudPhase * MathF.Tau) * _splatEnv * 0.56f;

                    float wn = NextRand01() * 2f - 1f;
                    float fCut = 2f * MathF.Sin(MathF.PI * Math.Clamp(_splatFreq * (0.4f + 0.7f * _splatEnv), 160f, 3200f) / AnimalAudioSpec.SampleRate);
                    float hp = wn - _svfLp - 0.42f * _svfBp;
                    _svfBp += fCut * hp;
                    _svfLp += fCut * _svfBp;

                    sample += thud + _svfBp * (_splatEnv * 0.78f);
                    _splatEnv *= MathF.Exp(-11.5f * dt);
                }

                float outVal = MathF.Tanh(sample * vol * 0.92f);
                buffer[i] = float.IsFinite(outVal) ? outVal : 0f;
            }
        }
    }

#if !NO_MEITOU_REFS
    public sealed class AnimalFliesStream : ISampleStream
#else
    public sealed class AnimalFliesStream
#endif
    {
        private uint _rng;
        private volatile bool _paused;
        private volatile float _volume = 1.0f;
        private volatile float _ramp = 1.0f;

        private float _p1;
        private float _p2;
        private float _p3;
        private float _lfo1;
        private float _lfo2;
        private float _lfo3;
        private float _svfLp;
        private float _svfBp;

        public AnimalFliesStream(uint seed = 301u)
        {
            _rng = seed == 0u ? 301u : seed;
            _lfo1 = (seed % 17u) * 0.37f;
            _lfo2 = (seed % 23u) * 0.41f;
            _lfo3 = (seed % 29u) * 0.29f;
        }

        public void SetState(bool paused, float volume, float ramp)
        {
            _paused = paused;
            _volume = Math.Clamp(volume, 0f, 2f);
            _ramp = Math.Clamp(ramp, 0f, 1f);
        }

        private float NextRand01()
        {
            uint x = _rng;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rng = x == 0u ? 301u : x;
            return (_rng & 0x00FFFFFFu) / (float)0x01000000u;
        }

        private static float InsectHarmonic(float phase)
        {
            float w = phase * MathF.Tau;
            return MathF.Sin(w) * 0.50f
                 + MathF.Sin(w * 2f) * 0.34f
                 + MathF.Sin(w * 3f) * 0.22f
                 + MathF.Sin(w * 5f) * 0.14f;
        }

        public void Read(Span<float> buffer)
        {
            const float dt = 1.0f / AnimalAudioSpec.SampleRate;
            if (_paused || _volume <= 0.001f || _ramp <= 0.01f)
            {
                buffer.Clear();
                return;
            }

            float gain = _volume * _ramp * 0.34f;
            for (int i = 0; i < buffer.Length; i++)
            {
                _lfo1 += 1.45f * dt;
                _lfo2 += 1.95f * dt;
                _lfo3 += 2.65f * dt;

                float a1 = 0.28f + 0.72f * MathF.Pow(0.5f + 0.5f * MathF.Sin(_lfo1 * MathF.Tau), 2.0f);
                float a2 = 0.22f + 0.78f * MathF.Pow(0.5f + 0.5f * MathF.Sin(_lfo2 * MathF.Tau), 2.2f);
                float a3 = 0.20f + 0.80f * MathF.Pow(0.5f + 0.5f * MathF.Sin(_lfo3 * MathF.Tau), 2.4f);

                _p1 += (156f + 16f * MathF.Sin(_lfo1 * 4.3f)) * dt;
                _p2 += (184f + 22f * MathF.Sin(_lfo2 * 5.1f)) * dt;
                _p3 += (218f + 26f * MathF.Cos(_lfo3 * 3.7f)) * dt;
                if (_p1 > 1f) _p1 -= 1f;
                if (_p2 > 1f) _p2 -= 1f;
                if (_p3 > 1f) _p3 -= 1f;

                float buzz = InsectHarmonic(_p1) * a1 + InsectHarmonic(_p2) * a2 + InsectHarmonic(_p3) * a3;
                buzz += (NextRand01() * 2f - 1f) * 0.06f;

                float fCut = 2f * MathF.Sin(MathF.PI * 1050f / AnimalAudioSpec.SampleRate);
                float hp = buzz - _svfLp - 0.45f * _svfBp;
                _svfBp += fCut * hp;
                _svfLp += fCut * _svfBp;

                float s = MathF.Tanh((_svfBp * 0.78f + buzz * 0.14f) * gain);
                buffer[i] = float.IsFinite(s) ? s : 0f;
            }
        }
    }
}
