using Godot;
using System;
using CelestialHearts2.Systems.SpitefulCartography;

namespace CelestialHearts2.Systems.Audio
{
    public partial class CelestialFoleyEngine : Node3D
    {
        public enum FoleyCue
        {
            Jump,
            Landing,
            MiningCarve,
            BusterShot,
            CombatHit,
            CombatZoneBreak,
            ElementalReaction
        }

        [Export] public int VoicePoolSize { get; set; } = 12;
        [Export] public float MaxHearingDistance { get; set; } = 45.0f;

        private sealed class FoleyVoice
        {
            public AudioStreamPlayer3D Player = null!;
            public AudioStreamGeneratorPlayback Playback = null!;
            public bool Active;
            public float TimeRemaining;
            public float Duration;
            public FoleyCue Cue;
            public float PitchScale;
            public float FilterCutoff;
            public float Resonance;
            public float Y1, Y2; // Biquad state
            public uint Rng = 0x9E3779B9u;
        }

        private FoleyVoice[] _voices = Array.Empty<FoleyVoice>();
        private const int SampleRate = 22050; // Crisp & fast for 3D procedural SFX
        private readonly Vector2[] _buf = new Vector2[256];

        public override void _Ready()
        {
            _voices = new FoleyVoice[VoicePoolSize];
            for (int i = 0; i < VoicePoolSize; i++)
            {
                var p = new AudioStreamPlayer3D
                {
                    Bus = "SFX",
                    MaxDistance = MaxHearingDistance,
                    AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                    Stream = new AudioStreamGenerator { MixRate = SampleRate, BufferLength = 0.05f }
                };
                AddChild(p);
                p.Play();

                _voices[i] = new FoleyVoice
                {
                    Player = p,
                    Playback = (AudioStreamGeneratorPlayback)p.GetStreamPlayback(),
                    Rng = (uint)(0x1234567 + i * 7919)
                };
            }
        }

        public void PlayAt(FoleyCue cue, Vector3 worldPos, float intensity = 1.0f, PhysicalMaterialType material = PhysicalMaterialType.Stone)
        {
            FoleyVoice? voice = ClaimVoice();
            if (voice == null) return;

            voice.Player.GlobalPosition = worldPos;
            voice.Cue = cue;
            voice.Active = true;
            voice.Y1 = 0f;
            voice.Y2 = 0f;

            // Tune Farnell physical parameters by action & surface material
            float matPitch = material switch
            {
                PhysicalMaterialType.Crystal => 1.65f,
                PhysicalMaterialType.Metal => 1.35f,
                PhysicalMaterialType.Soil or PhysicalMaterialType.Foliage => 0.65f,
                PhysicalMaterialType.Ice => 1.25f,
                _ => 1.0f
            };

            switch (cue)
            {
                case FoleyCue.Jump:
                    voice.Duration = 0.16f;
                    voice.PitchScale = 190f * Math.Clamp(intensity, 0.8f, 1.3f);
                    voice.FilterCutoff = 900f;
                    voice.Resonance = 4f;
                    break;

                case FoleyCue.Landing:
                    voice.Duration = 0.22f;
                    voice.PitchScale = 110f * matPitch;
                    voice.FilterCutoff = material == PhysicalMaterialType.Crystal ? 2400f : 550f;
                    voice.Resonance = material == PhysicalMaterialType.Metal ? 18f : 6f;
                    break;

                case FoleyCue.MiningCarve:
                    voice.Duration = 0.28f;
                    voice.PitchScale = 340f * matPitch;
                    voice.FilterCutoff = 1800f * matPitch;
                    voice.Resonance = material == PhysicalMaterialType.Crystal ? 32f : 12f;
                    break;

                case FoleyCue.BusterShot:
                    voice.Duration = 0.18f;
                    voice.PitchScale = 880f;
                    voice.FilterCutoff = 3200f;
                    voice.Resonance = 10f;
                    break;

                case FoleyCue.CombatHit:
                    voice.Duration = 0.20f;
                    voice.PitchScale = 260f * intensity;
                    voice.FilterCutoff = 1500f;
                    voice.Resonance = 14f;
                    break;

                case FoleyCue.CombatZoneBreak:
                    voice.Duration = 0.45f;
                    voice.PitchScale = 520f;
                    voice.FilterCutoff = 2800f;
                    voice.Resonance = 28f;
                    break;

                case FoleyCue.ElementalReaction:
                    voice.Duration = 0.50f;
                    voice.PitchScale = 640f;
                    voice.FilterCutoff = 3600f;
                    voice.Resonance = 22f;
                    break;
            }

            voice.TimeRemaining = voice.Duration;
        }

        private FoleyVoice? ClaimVoice()
        {
            for (int i = 0; i < _voices.Length; i++)
                if (!_voices[i].Active) return _voices[i];
            return _voices[0]; // Steal oldest voice if saturated
        }

        public override void _Process(double delta)
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                var v = _voices[i];
                if (!v.Active) continue;

                int avail = v.Playback.GetFramesAvailable();
                while (avail > 0 && v.TimeRemaining > 0f)
                {
                    int n = Math.Min(avail, _buf.Length);
                    SynthesizeVoice(v, n);
                    for (int s = 0; s < n; s++)
                        v.Playback.PushFrame(_buf[s]);
                    avail -= n;
                }

                if (v.TimeRemaining <= 0f)
                    v.Active = false;
            }
        }

        private float _stepAccum;

        /// <summary>Drives subtle footsteps / slide scrapes from PlayerGroundMotionEvent.</summary>
        public void UpdatePlayerGroundMotion(
            Vector3 worldPos,
            float horizontalSpeed,
            bool isOnFloor,
            bool isSliding,
            PhysicalMaterialType material = PhysicalMaterialType.Stone)
        {
            if (!isOnFloor || horizontalSpeed < 1.2f)
            {
                _stepAccum = 0f;
                return;
            }

            float stepInterval = isSliding ? 0.14f : Math.Clamp(1.9f / horizontalSpeed, 0.22f, 0.55f);
            _stepAccum += (float)GetPhysicsProcessDeltaTime();
            if (_stepAccum >= stepInterval)
            {
                _stepAccum = 0f;
                float intensity = Math.Clamp(horizontalSpeed / 16f, 0.25f, 0.85f);
                PlayAt(isSliding ? FoleyCue.MiningCarve : FoleyCue.Landing, worldPos, intensity, material);
            }
        }

        /// <summary>Spatial reaction stinger foley scaled by ReactionSignature.</summary>
        public void PlayReactionAt(ReactionSignature sig, Vector3 worldPos)
        {
            float intensity = sig switch
            {
                ReactionSignature.SolarLunarEclipse => 1.35f,
                ReactionSignature.AstralVoidRift => 1.40f,
                ReactionSignature.VentusTerraQuake => 1.25f,
                ReactionSignature.IgnisAquaSteam => 1.15f,
                _ => 1.0f
            };
            PlayAt(FoleyCue.ElementalReaction, worldPos, intensity, PhysicalMaterialType.Crystal);
        }

        private void SynthesizeVoice(FoleyVoice v, int count)
        {
            float dt = 1.0f / SampleRate;
            for (int i = 0; i < count; i++)
            {
                if (v.TimeRemaining <= 0f)
                {
                    _buf[i] = Vector2.Zero;
                    continue;
                }

                float normT = 1.0f - (v.TimeRemaining / v.Duration); // 0 -> 1
                float env = MathF.Pow(1.0f - normT, 2.2f);

                // Xorshift white noise
                v.Rng ^= v.Rng << 13;
                v.Rng ^= v.Rng >> 17;
                v.Rng ^= v.Rng << 5;
                float noise = (v.Rng / (float)uint.MaxValue) * 2.0f - 1.0f;

                // Pitch sweep (upward for Jump, downward for Buster/Landings)
                float sweepFreq = v.Cue switch
                {
                    FoleyCue.Jump => v.PitchScale * (1.0f + normT * 1.4f),
                    FoleyCue.BusterShot => v.PitchScale * MathF.Pow(0.18f, normT),
                    FoleyCue.Landing => v.PitchScale * MathF.Pow(0.45f, normT),
                    _ => v.PitchScale * (1.0f - normT * 0.25f)
                };

                // 2-pole resonant bandpass excited by noise + impulse body
                float omega = MathF.Tau * Math.Clamp(sweepFreq, 50f, SampleRate * 0.45f) / SampleRate;
                float alpha = MathF.Sin(omega) / (2.0f * Math.Max(1.0f, v.Resonance));
                float a0 = 1.0f + alpha;
                float b0 = alpha / a0;
                float a1 = (-2.0f * MathF.Cos(omega)) / a0;
                float a2 = (1.0f - alpha) / a0;

                float exciter = (v.Cue == FoleyCue.BusterShot)
                    ? MathF.Sin(normT * v.Duration * MathF.Tau * sweepFreq) + noise * 0.25f
                    : noise;

                float y = b0 * exciter - a1 * v.Y1 - a2 * v.Y2;
                v.Y2 = v.Y1;
                v.Y1 = y;

                float outVal = Math.Clamp(y * env * 2.8f, -0.95f, 0.95f);
                _buf[i] = new Vector2(outVal, outVal);
                v.TimeRemaining -= dt;
            }
        }
    }
}
