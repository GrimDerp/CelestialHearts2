using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.SpitefulCartography;
using CelestialHearts2.Systems.Zones;

namespace CelestialHearts2.Systems.Audio
{
    public enum ReactionSignature
    {
        GenericFusion,
        SolarLunarEclipse,   // Solar + Lunar
        AstralVoidRift,      // Astral + Void
        IgnisAquaSteam,      // Ignis + Aqua
        VentusTerraQuake     // Ventus + Terra
    }

    public partial class CelestialMusicConductor : AudioStreamPlayer
    {
        [Export] public NodePath SkyboxPath { get; set; } = new();
        [Export] public float StarBreathCycleSeconds { get; set; } = 12.0f;
        [Export(PropertyHint.Range, "0,1")] public float RhythmGrooveVolume { get; set; } = 0.28f;
        [Export] public bool EnableMainThemeMotif { get; set; } = true;
        [Export(PropertyHint.Range, "0,0.4")] public float SwingAmount { get; set; } = 0.22f;

        // Original 8-16bit space-bebop main theme ("Heliotrope Strut"):
        // Syncopated minor-blues/dorian lead riff (-1 = rest) + walking bebop bassline.
        private static readonly int[] MainThemeLead =
            { 0, -1, 3, -1, 5, 6, 5, 3, 0, -1, 10, 7, 6, 5, 3, -1 };
        private static readonly int[] MainThemeBass =
            { 0, 3, 5, 6, 7, 10, 7, 5 };

        private int _motifShift;
        private bool _motifInvert;
        private int _motifBarCounter;

        private AudioStreamGeneratorPlayback? _playback;
        private StarfieldSkybox? _skybox;

        private const int SampleRate = 44100;
        private const int TableSize = 32;
        private readonly Vector2[] _frameBuffer = new Vector2[512];

        // 5 HuC6280-style 32-step x 5-bit channels:
        // Ch0: Tag Pad Carrier, Ch1: Star-Breath LFO, Ch2: Sub-Bass / Combat Arp,
        // Ch3: GM Speech / Reaction Stinger, Ch4: Generative Rhythm & Boss Drum Kit
        private readonly byte[][] _waveRam = new byte[5][];
        private readonly float[] _phases = new float[5];
        private readonly float[] _freqs = { 220f, 0.25f, 110f, 440f, 110f };
        private readonly float[] _vols = { 0.32f, 0.0f, 0.26f, 0.0f, 0.0f };

        private double _breathTime;
        private float _baseRootHz = 196.00f;
        private int _currentSeed = 1337;

        // Tracery Mood Chord Progressions
        private static readonly int[][] ProgSereneLydian = { new[] { 0, 7, 14 }, new[] { 2, 9, 16 }, new[] { 4, 11, 18 }, new[] { -1, 6, 14 } };
        private static readonly int[][] ProgDreadPhrygian = { new[] { 0, 7, 13 }, new[] { 1, 8, 15 }, new[] { -2, 5, 12 }, new[] { 0, 7, 13 } };
        private static readonly int[][] ProgAncientDorian = { new[] { 0, 7, 15 }, new[] { 5, 12, 19 }, new[] { -2, 5, 14 }, new[] { 3, 10, 17 } };
        private static readonly int[][] ProgWonderMixolydian = { new[] { 0, 7, 16 }, new[] { -2, 5, 14 }, new[] { 5, 12, 21 }, new[] { 0, 7, 16 } };

        private int[][] _activeProgression = ProgWonderMixolydian;
        private int _chordIndex;
        private float _chordTimer;

        // 16-Step Generative Rhythm & Boss Drum Kit (0=Rest, 1=ClosedHat, 2=Snare/Pluck, 3=Kick, 4=OpenHat)
        private readonly byte[] _rhythmPattern = new byte[16];
        private float _rhythmStepTimer;
        private int _rhythmStepIndex;
        private float _rhythmEnv;
        private byte _rhythmHitType;
        private uint _noiseRng = 0x5A17C3u;
        private float _heldNoiseSample;
        private int _noiseDivCounter;

        // Combat & Boss State
        private bool _inCombat;
        private bool _isBossEncounter;
        private float _combatTension = 0.5f;
        private float _arpTimer;
        private int _arpStep;

        // GM Speech & Reaction Stinger State (Ch3)
        private float _chimeDecay;
        private int _gmNoteStep;
        private int[] _stingerSemitones = Array.Empty<int>();
        private int _stingerIdx;
        private float _stingerStepTimer;
        private static readonly float[] PentatonicRatios = { 1.0f, 1.125f, 1.25f, 1.5f, 1.667f, 2.0f };

        public override void _Ready()
        {
            Bus = "Music";
            Stream = new AudioStreamGenerator { MixRate = SampleRate, BufferLength = 0.06f };
            Play();
            _playback = (AudioStreamGeneratorPlayback)GetStreamPlayback();

            if (!SkyboxPath.IsEmpty)
                _skybox = GetNodeOrNull<StarfieldSkybox>(SkyboxPath);

            for (int c = 0; c < 5; c++)
                _waveRam[c] = new byte[TableSize];

            UpdateZoneContext(_currentSeed, Array.Empty<string>(), string.Empty);
        }

        public void UpdateZoneContext(int derivedSeed, IReadOnlyCollection<string> tags, string tracerySummary)
        {
            _motifShift = Math.Abs(derivedSeed) % MainThemeLead.Length;
            _motifInvert = (Math.Abs(derivedSeed) & 1) == 1;
            _motifBarCounter = 0;
            _currentSeed = derivedSeed;
            string joinedTags = string.Join(" ", tags);

            bool isVoidOrAbyssal = ContainsAny(joinedTags, "VOID", "ABYSSAL");
            bool isSolarOrAstral = ContainsAny(joinedTags, "SOLAR", "ASTRAL", "LUNAR");

            if (ContainsAny(tracerySummary, "dread", "ominous", "corrupt", "abyss", "shadow") || isVoidOrAbyssal)
                _activeProgression = ProgDreadPhrygian;
            else if (ContainsAny(tracerySummary, "serene", "sanctuary", "shrine", "ethereal", "dream") || isSolarOrAstral)
                _activeProgression = ProgSereneLydian;
            else if (ContainsAny(tracerySummary, "ancient", "ruin", "monolith", "forgotten", "temple"))
                _activeProgression = ProgAncientDorian;
            else
                _activeProgression = ProgWonderMixolydian;

            _baseRootHz = isVoidOrAbyssal ? 146.83f : (isSolarOrAstral ? 261.63f : 196.00f);
            _chordIndex = 0;
            ApplyCurrentChord();
            BuildAetherTagWavetables(joinedTags);
            GenerateRhythmPattern(derivedSeed, _inCombat, _isBossEncounter);
        }

        public override void _ExitTree()
        {
            SetCombatState(false, 0f, false);
        }

        public void SetCombatState(bool inCombat, float tension = 0.65f, bool isBoss = false)
        {
            _inCombat = inCombat;
            _isBossEncounter = inCombat && isBoss;
            _combatTension = inCombat ? Math.Clamp(tension, 0.1f, 1.0f) : 0f;
            _arpStep = 0;
            _arpTimer = 0f;
            _rhythmStepIndex = 0;
            _rhythmStepTimer = 0f;
            _chordTimer = 0f;
            PitchScale = 1.0f;

            for (int i = 0; i < TableSize; i++)
            {
                _waveRam[2][i] = inCombat
                    ? (byte)(i < 8 ? 30 : 2)
                    : (byte)Math.Clamp((int)((MathF.Sin((float)i / TableSize * MathF.Tau) * 0.5f + 0.5f) * 31f), 0, 31);
            }
            _phases[2] = 0f;
            GenerateRhythmPattern(_currentSeed, inCombat, _isBossEncounter);
            ApplyCurrentChord();
        }

        public void TriggerGmSpeechMotif(string line)
        {
            _stingerSemitones = Array.Empty<int>();
            int hash = Math.Abs(line.GetHashCode());
            if (EnableMainThemeMotif)
            {
                // Quote the remixed main theme so Friday speaks in leitmotif.
                int idx = (hash + _motifShift + _gmNoteStep++) % MainThemeLead.Length;
                int semi = MainThemeLead[idx];
                if (semi < 0) semi = MainThemeBass[idx % MainThemeBass.Length];
                if (_motifInvert) semi = -semi;
                _freqs[3] = SemitoneToHz(_baseRootHz * 2.0f, semi);
            }
            else
            {
                float ratio = PentatonicRatios[(hash + _gmNoteStep++) % PentatonicRatios.Length];
                _freqs[3] = _freqs[0] * 2.0f * ratio;
            }
            _chimeDecay = 1.0f;
            _phases[3] = 0f;
        }

        /// <summary>Cues a short brassy 8-16bit quote of the current zone's remixed main theme.</summary>
        private Tween _fadeTween;

        /// <summary>Restarts the procedural theme from bar 0/step 0 and fades volume smoothly in.</summary>
        public void RestartThemeWithFade(float fadeInSeconds = 1.2f)
        {
            _rhythmStepIndex = 0;
            _rhythmStepTimer = 0f;
            _motifBarCounter = 0;
            _arpStep = 0;
            _chordIndex = 0;
            _fadeTween?.Kill();
            VolumeDb = -32f;
            _fadeTween = CreateTween();
            _fadeTween.TweenProperty(this, "volume_db", 0f, Mathf.Max(0.05f, fadeInSeconds))
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
        }

        /// <summary>Smoothly fades the music down before a scene change.</summary>
        public void FadeOut(float fadeOutSeconds = 0.35f)
        {
            _fadeTween?.Kill();
            _fadeTween = CreateTween();
            _fadeTween.TweenProperty(this, "volume_db", -36f, Mathf.Max(0.05f, fadeOutSeconds))
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.In);
        }

        public void TriggerMainThemeQuote()
        {
            _stingerSemitones = new[]
            {
                MainThemeLead[_motifShift % MainThemeLead.Length] < 0 ? 0 : MainThemeLead[_motifShift % MainThemeLead.Length],
                3, 5, 6, 10
            };
            _stingerIdx = 0;
            _stingerStepTimer = 0f;
            PlayNextStingerNote();
        }

        public void TriggerReactionStinger(ReactionSignature sig)
        {
            _stingerSemitones = sig switch
            {
                ReactionSignature.SolarLunarEclipse => new[] { 0, 6, 12, 19 },
                ReactionSignature.AstralVoidRift => new[] { 12, 7, 1, 0 },
                ReactionSignature.IgnisAquaSteam => new[] { 0, 5, 11, 17 },
                ReactionSignature.VentusTerraQuake => new[] { -12, -5, 0, 7 },
                _ => new[] { 0, 7, 12, 16 }
            };
            _stingerIdx = 0;
            _stingerStepTimer = 0f;
            PlayNextStingerNote();
        }

        private void PlayNextStingerNote()
        {
            if (_stingerIdx >= _stingerSemitones.Length) return;
            _freqs[3] = SemitoneToHz(_baseRootHz * 2.0f, _stingerSemitones[_stingerIdx++]);
            _chimeDecay = 1.0f;
            _phases[3] = 0f;
        }

        private void BuildAetherTagWavetables(string tags)
        {
            for (int i = 0; i < TableSize; i++)
            {
                float t = (float)i / TableSize;
                float carrier;

                if (ContainsAny(tags, "ASTRAL", "LUNAR"))
                    carrier = MathF.Sin(t * MathF.Tau) * 0.65f + MathF.Sin(t * MathF.Tau * 3f) * 0.25f + MathF.Cos(t * MathF.Tau * 5f) * 0.15f;
                else if (ContainsAny(tags, "IGNIS", "SOLAR"))
                    carrier = (1.0f - 2.0f * t) * 0.55f + MathF.Sin(t * MathF.Tau) * 0.45f;
                else if (ContainsAny(tags, "VENTUS"))
                    carrier = MathF.Sin(t * MathF.Tau) * 0.8f + MathF.Sin(t * MathF.Tau * 3f) * 0.2f;
                else if (ContainsAny(tags, "AQUA"))
                    carrier = MathF.Sin(t * MathF.Tau) * 0.7f + MathF.Sin(t * MathF.Tau * 2f) * 0.3f;
                else if (ContainsAny(tags, "TERRA"))
                    carrier = MathF.Sin(t * MathF.Tau) * 0.6f + MathF.Sin(t * MathF.Tau * 1.5f) * 0.3f + MathF.Sin(t * MathF.Tau * 2f) * 0.2f;
                else if (ContainsAny(tags, "VOID", "ABYSSAL"))
                    carrier = (i < 10 ? 0.85f : -0.65f) + 0.25f * MathF.Sin(t * MathF.Tau * 3f);
                else
                    carrier = MathF.Sin(t * MathF.Tau) + 0.35f * MathF.Sin(t * MathF.Tau * 2f);

                _waveRam[0][i] = (byte)Math.Clamp((int)((carrier * 0.48f + 0.5f) * 31f), 0, 31);
                _waveRam[1][i] = (byte)(i < 16 ? i * 2 : (31 - i) * 2);

                if (!_inCombat)
                    _waveRam[2][i] = (byte)Math.Clamp((int)((MathF.Sin(t * MathF.Tau) * 0.5f + 0.5f) * 31f), 0, 31);

                float bell = MathF.Sin(t * MathF.Tau) * 0.7f + MathF.Cos(t * MathF.Tau * 4f) * 0.3f;
                _waveRam[3][i] = (byte)Math.Clamp((int)((bell * 0.5f + 0.5f) * 31f), 0, 31);

                // Ch4 Drum Body Wavetable (punchy 25% pulse for kicks & snare body)
                _waveRam[4][i] = (byte)(i < 8 ? 31 : 1);
            }

            _phases[0] = 0f;
            _phases[2] = 0f;
        }

        private void GenerateRhythmPattern(int seed, bool inCombat, bool isBoss)
        {
            var rng = new Random(seed ^ (isBoss ? 0xBEEF : (inCombat ? 0x55AA : 0x1122)));
            for (int step = 0; step < 16; step++)
            {
                if (isBoss)
                {
                    // Relentless HuC6280 Boss Drum Kit: Double-kick syncopation, sharp snares, open hats
                    if (step == 0 || step == 3 || step == 8 || step == 10 || (step == 14 && rng.NextDouble() > 0.3))
                        _rhythmPattern[step] = 3; // Kick
                    else if (step == 4 || step == 12)
                        _rhythmPattern[step] = 2; // Snare
                    else if (step == 6 || step == 14)
                        _rhythmPattern[step] = 4; // Open Hi-Hat
                    else
                        _rhythmPattern[step] = 1; // Closed 16th Hi-Hat
                }
                else if (inCombat)
                {
                    if (step == 0 || step == 8 || (step == 14 && rng.NextDouble() > 0.35))
                        _rhythmPattern[step] = 3;
                    else if (step == 4 || step == 12)
                        _rhythmPattern[step] = 2;
                    else
                        _rhythmPattern[step] = (byte)(rng.NextDouble() > 0.35 ? 1 : 0);
                }
                else
                {
                    if (step == 0 || (step == 10 && rng.NextDouble() > 0.4))
                        _rhythmPattern[step] = 3;
                    else if (step == 6 || step == 14 || (step % 4 == 2 && rng.NextDouble() > 0.5))
                        _rhythmPattern[step] = 2;
                    else if (rng.NextDouble() > 0.62)
                        _rhythmPattern[step] = 1;
                    else
                        _rhythmPattern[step] = 0;
                }
            }
        }

        private void ApplyCurrentChord()
        {
            int[] chord = _activeProgression[_chordIndex % _activeProgression.Length];
            _freqs[0] = SemitoneToHz(_baseRootHz, chord[0]);
            if (!_inCombat)
                _freqs[2] = SemitoneToHz(_baseRootHz * 0.5f, chord[0]);
        }

        public override void _Process(double delta)
        {
            if (_playback == null) return;

            float dt = (float)delta;
            float driftMult = _skybox != null ? Math.Max(0.2f, _skybox.DriftDegreesPerSecond / 0.25f) : 1.0f;
            _breathTime += dt * driftMult;

            float chordDuration = _inCombat ? (StarBreathCycleSeconds * 0.25f) : (StarBreathCycleSeconds * 0.5f);
            _chordTimer += dt;
            if (_chordTimer >= chordDuration)
            {
                _chordTimer -= chordDuration;
                _chordIndex = (_chordIndex + 1) % _activeProgression.Length;
                ApplyCurrentChord();
            }

            // Advance Reaction Stinger Arpeggio on Ch3
            if (_stingerIdx > 0 && _stingerIdx < _stingerSemitones.Length)
            {
                _stingerStepTimer += dt;
                if (_stingerStepTimer >= 0.065f)
                {
                    _stingerStepTimer -= 0.065f;
                    PlayNextStingerNote();
                }
            }

            // Advance 16-Step Generative Rhythm / Boss Drum Sequencer with bebop swing feel
            float baseStepTime = _isBossEncounter
                ? Mathf.Lerp(0.150f, 0.125f, _combatTension)
                : (_inCombat ? Mathf.Lerp(0.165f, 0.140f, _combatTension) : 0.175f);
            float swingOffset = ((_rhythmStepIndex & 1) == 1) ? (1f + SwingAmount) : (1f - SwingAmount * 0.65f);
            float stepTime = MathF.Max(0.095f, baseStepTime * swingOffset);

            _rhythmStepTimer += dt;
            if (_rhythmStepTimer >= stepTime)
            {
                _rhythmStepTimer -= stepTime;
                int curStep = _rhythmStepIndex;
                byte hit = _rhythmPattern[curStep];
                _rhythmStepIndex = (curStep + 1) & 15;
                if (_rhythmStepIndex == 0) _motifBarCounter++;

                // Drive walking bebop bass + syncopated main theme quotes across zones/actions.
                if (EnableMainThemeMotif)
                {
                    // Walk the blues-bebop bassline every 2 steps (Ch0).
                    if ((curStep & 1) == 0)
                    {
                        int bassSemi = MainThemeBass[((curStep >> 1) + _motifShift) % MainThemeBass.Length];
                        if (_motifInvert && _inCombat) bassSemi = (bassSemi + 5) % 12;
                        _freqs[0] = SemitoneToHz(_baseRootHz * 0.5f, bassSemi);
                    }

                    // Quote the catchy lead riff in combat, boss fights, or every other overworld bar.
                    bool playLeadQuote = _inCombat || _isBossEncounter || ((_motifBarCounter & 1) == 0);
                    if (playLeadQuote)
                    {
                        int leadIdx = (curStep + _motifShift) % MainThemeLead.Length;
                        int leadSemi = MainThemeLead[leadIdx];
                        if (leadSemi >= 0)
                        {
                            if (_motifInvert) leadSemi = (12 - leadSemi) % 12;
                            float octave = _isBossEncounter ? 2.0f : (_inCombat ? 1.5f : 1.0f);
                            _freqs[2] = SemitoneToHz(_baseRootHz * octave, leadSemi);
                        }
                    }
                }

                if (hit > 0)
                {
                    _rhythmHitType = hit;
                    _rhythmEnv = 1.0f;
                    _phases[4] = 0f;

                    int[] chord = _activeProgression[_chordIndex % _activeProgression.Length];
                    _freqs[4] = hit switch
                    {
                        3 => _inCombat ? 155.0f : (_baseRootHz * 0.5f), // Boss Kick starts at 155Hz and sweeps down
                        2 => _inCombat ? 190.0f : SemitoneToHz(_baseRootHz * 2.0f, chord[_rhythmStepIndex % chord.Length]),
                        _ => _baseRootHz * 4.0f
                    };
                }
            }

            // Advance Combat Arpeggiator on Ch2
            if (_inCombat)
            {
                float arpInterval = Mathf.Lerp(0.20f, 0.14f, _combatTension);
                _arpTimer += dt;
                if (_arpTimer >= arpInterval)
                {
                    _arpTimer -= arpInterval;
                    int[] chord = _activeProgression[_chordIndex % _activeProgression.Length];
                    int tone = chord[_arpStep % chord.Length] + (_arpStep >= chord.Length ? 12 : 0);
                    _freqs[2] = SemitoneToHz(_baseRootHz, tone);
                    _arpStep = (_arpStep + 1) % (chord.Length * 2);
                }
            }

            int available = _playback.GetFramesAvailable();
            while (available > 0)
            {
                int count = Math.Min(available, _frameBuffer.Length);
                FillBuffer(count);
                for (int i = 0; i < count; i++)
                    _playback.PushFrame(_frameBuffer[i]);
                available -= count;
            }
        }

        private void FillBuffer(int count)
        {
            float breath = 0.5f + 0.5f * MathF.Sin((float)(_breathTime * MathF.Tau / StarBreathCycleSeconds));
            float lfoRate = _inCombat ? (2.5f + _combatTension * 4.0f) : (0.18f + breath * 0.22f);
            float lfoInc = (lfoRate * TableSize) / SampleRate;

            for (int i = 0; i < count; i++)
            {
                int idx1 = (int)_phases[1] & 31;
                float lfoVal = (_waveRam[1][idx1] - 16) / 16.0f;
                _phases[1] = (_phases[1] + lfoInc) % TableSize;

                float fmDepth = _inCombat ? (4.0f + _combatTension * 8.0f) : (2.5f + breath * 5.0f);
                float s0 = SampleChannel(0, _freqs[0] + lfoVal * fmDepth) * (_vols[0] * (0.65f + 0.35f * breath));
                float s2 = SampleChannel(2, _freqs[2]) * (_inCombat ? 0.30f : _vols[2]);

                float s3 = 0f;
                if (_chimeDecay > 0.001f)
                {
                    s3 = SampleChannel(3, _freqs[3]) * (_chimeDecay * 0.44f);
                    _chimeDecay *= 0.99985f;
                }

                // Channel 4: HuC6280 Drum Kit & Groove
                float s4 = 0f;
                if (_rhythmEnv > 0.002f)
                {
                    // Pitch drop for Kick (hit 3) and Snare body (hit 2 in combat)
                    float freq4 = _rhythmHitType switch
                    {
                        3 => 42.0f + (_freqs[4] - 42.0f) * MathF.Pow(_rhythmEnv, 2.5f),
                        2 when _inCombat => 95.0f + (_freqs[4] - 95.0f) * _rhythmEnv,
                        _ => _freqs[4]
                    };

                    float pulse = SampleChannel(4, freq4);

                    // Sample-and-hold quantized 5-bit LFSR-style noise for crisp hats/snares
                    int holdSamples = _rhythmHitType == 2 ? 3 : 1;
                    if (--_noiseDivCounter <= 0)
                    {
                        _noiseDivCounter = holdSamples;
                        _noiseRng ^= _noiseRng << 13;
                        _noiseRng ^= _noiseRng >> 17;
                        _noiseRng ^= _noiseRng << 5;
                        int q5 = (int)((_noiseRng >> 27) & 0x1F) - 16;
                        _heldNoiseSample = q5 / 16.0f;
                    }

                    float rawDrum = _rhythmHitType switch
                    {
                        3 => pulse * 0.92f + _heldNoiseSample * 0.08f,                                    // Kick
                        2 when _inCombat => pulse * 0.35f + _heldNoiseSample * 0.65f,                     // Snare
                        2 => pulse * 0.85f + _heldNoiseSample * 0.15f,                                    // Ambient Pluck
                        4 => _heldNoiseSample * 0.85f + pulse * 0.15f,                                    // Open Hat
                        _ => _heldNoiseSample * 0.75f + pulse * 0.25f                                     // Closed Hat / Tick
                    };

                    float envScale = RhythmGrooveVolume * (_isBossEncounter ? 1.35f : (_inCombat ? 1.15f : (0.55f + 0.45f * breath)));
                    s4 = rawDrum * _rhythmEnv * envScale;

                    float decayRate = _rhythmHitType switch
                    {
                        3 => 0.9984f, // Punchy kick decay
                        2 => 0.9989f, // Crisp snare / pluck decay
                        4 => 0.9993f, // Longer open hi-hat tail
                        _ => 0.9975f  // Tight closed hi-hat tick
                    };
                    _rhythmEnv *= decayRate;
                }

                float left = s0 * (0.5f + 0.4f * breath) + s2 * (_inCombat ? 0.8f : 0.6f) + s3 * 0.4f + s4 * 0.68f;
                float right = s0 * (0.9f - 0.4f * breath) + s2 * (_inCombat ? 0.4f : 0.6f) + s3 * 0.9f + s4 * 0.72f;

                _frameBuffer[i] = new Vector2(Math.Clamp(left * 0.5f, -0.95f, 0.95f), Math.Clamp(right * 0.5f, -0.95f, 0.95f));
            }
        }

        private float SampleChannel(int ch, float freq)
        {
            int idx = (int)_phases[ch] & 31;
            float sample = (_waveRam[ch][idx] - 16) / 16.0f;
            _phases[ch] += (Math.Max(20f, freq) * TableSize) / SampleRate;
            if (_phases[ch] >= TableSize) _phases[ch] -= TableSize;
            return sample;
        }

        private static float SemitoneToHz(float rootHz, int semitones) => rootHz * MathF.Pow(2.0f, semitones / 12.0f);

        private static bool ContainsAny(string text, params string[] words)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (var w in words)
                if (text.Contains(w, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
