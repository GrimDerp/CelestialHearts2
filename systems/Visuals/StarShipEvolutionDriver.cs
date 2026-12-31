//StartShipEvolutionDriver.cs
using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.SpitefulCartography;
using CelestialHearts2.Systems.Tracery;

// Event payload published on StarLight when an agent crosses an evolution threshold.
public sealed record EntityEvolvedEvent(string EntityId, int Stage, string DominantFluxTag, int PaletteSeed);

// Swappable 3-stage asset bundle keyed by CreativeSeed / entity id.
public sealed record EvolutionAssetSet(
    string EntityId,
    int PaletteSeed,
    Texture2D PrimitiveTex,
    Texture2D Pixel16Tex,
    Texture2D HdTex,
    Texture2D DissolveNoiseTex);

/// <summary>
/// Drives the 3-stage StarShipAI evolution shader (Primitive -> 16-bit -> HD anime),
/// reads Tracery + AetherWeave tags, syncs accent colors with SpitefulCartography,
/// and caches ShaderMaterials by seed to avoid per-frame allocations (§14 perf rule).
/// </summary>
public partial class StarShipEvolutionDriver : Node
{
    [Export] public string ShaderPath { get; set; } = "res://shaders/starship_evolution.gdshader";
    [Export] public TextureRect? TargetRect { get; set; }
    [Export] public float StageDurationSeconds { get; set; } = 3.5f;

    // Static material cache mirroring PainterAdeptRydia §14 optimization.
    private static readonly Dictionary<int, ShaderMaterial> MaterialCache = new();
    private static readonly Dictionary<(int Seed, int Stage), ImageTexture> BakedCache = new();
    private static Shader? _cachedShader;

    private ShaderMaterial? _activeMaterial;
    private Tween? _activeTween;
    private int _lastStagePublished = -1;
    private EvolutionAssetSet? _currentSet;
    private string _dominantFlux = "AstralFlux";

    public float EvolutionT { get; private set; }
    public int UnlockedTier { get; private set; } // 0=Primitive, 1=Nes8, 2=Snes16, 3=Bit32
    public int DamagePenaltySteps { get; private set; }
    public int EffectiveTier => Math.Clamp(UnlockedTier - DamagePenaltySteps, 0, 3);

    /// <summary>Fired whenever EffectiveTier changes: (prevTier, nextTier, isDamageRevert).</summary>
    public event Action<int, int, bool>? EffectiveTierChanged;

    public static float GridResForTier(int tier) => Math.Clamp(tier, 0, 3) switch
    {
        0 => 4.0f,
        1 => 6.0f,
        2 => 12.0f,
        _ => 24.0f
    };

    public void SetUnlockedTier(int tier, StarLight? starLight = null)
    {
        int prevEffective = EffectiveTier;
        UnlockedTier = Math.Clamp(tier, 0, 3);
        int nextEffective = EffectiveTier;

        if (_activeMaterial != null)
            _activeMaterial.SetShaderParameter("evolution_t", (float)nextEffective);
        EvolutionT = nextEffective;

        if (nextEffective != prevEffective)
            EffectiveTierChanged?.Invoke(prevEffective, nextEffective, false);

        (starLight ?? GetNodeOrNull<StarLight>("/root/StarLight"))?.EmitAction(
            "fidelity_tier_changed",
            nameof(StarShipEvolutionDriver),
            new Dictionary<string, string>
            {
                ["unlocked_tier"] = UnlockedTier.ToString(),
                ["effective_tier"] = nextEffective.ToString()
            });
    }

    public void UpdateHealthRatio(float hpRatio, StarLight? starLight = null)
    {
        int prevEffective = EffectiveTier;
        DamagePenaltySteps = hpRatio >= 0.50f ? 0 : (hpRatio >= 0.20f ? 1 : 2);
        int nextEffective = EffectiveTier;

        if (nextEffective == prevEffective)
            return;

        bool isRevert = nextEffective < prevEffective;
        float duration = isRevert ? 0.35f : 0.65f;
        if (_activeMaterial != null)
        {
            _activeTween?.Kill();
            _activeTween = CreateTween();
            _activeTween.TweenMethod(
                Callable.From<float>(v =>
                {
                    EvolutionT = v;
                    _activeMaterial?.SetShaderParameter("evolution_t", v);
                }),
                (float)prevEffective,
                (float)nextEffective,
                duration);
        }
        else
        {
            EvolutionT = nextEffective;
        }

        EffectiveTierChanged?.Invoke(prevEffective, nextEffective, isRevert);

        (starLight ?? GetNodeOrNull<StarLight>("/root/StarLight"))?.EmitAction(
            isRevert ? "fidelity_reverted" : "fidelity_restored",
            nameof(StarShipEvolutionDriver),
            new Dictionary<string, string>
            {
                ["prev_tier"] = prevEffective.ToString(),
                ["next_tier"] = nextEffective.ToString(),
                ["hp_ratio"] = hpRatio.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
            });
    }

    public static Color ResolveFluxAccent(string? fluxTag) => fluxTag switch
    {
        "SolarFlux"  => new Color("#FFD84D"), // Sunlit Solar Gold-Yellow
        "LunarFlux"  => new Color("#4FD1E8"), // Electric Cyan
        "VoidFlux"   => new Color("#D13438"), // Crimson Eye Accent
        "AstralFlux" => new Color("#F09CA5"), // Sparkler Rose
        "TerraNova"  => new Color("#6EE7B7"), // Soft Emerald
        _            => new Color("#4FD1E8")
    };

    /// <summary>
    /// Binds a swappable asset set, derives deterministic noise seed via TracerySeedRegistry,
    /// pulls PixelPaletteForge LUT + AetherWeave tags, and assigns the cached ShaderMaterial.
    /// </summary>
    public void BindAssetSet(
        EvolutionAssetSet set,
        int worldSeed,
        ZoneVisualContext zoneCtx,
        AetherWeaveRegistry? weaveRegistry = null)
    {
        _currentSet = set;
        _cachedShader ??= GD.Load<Shader>(ShaderPath);

        if (!MaterialCache.TryGetValue(set.PaletteSeed, out var mat))
        {
            mat = new ShaderMaterial { Shader = _cachedShader };
            MaterialCache[set.PaletteSeed] = mat;
        }

        // Resolve dominant AetherWeave Flux tag if registry is wired
        if (weaveRegistry != null)
        {
            foreach (var tag in weaveRegistry.GetEntityTags(set.EntityId))
            {
                if (!string.IsNullOrEmpty(tag.FluxAbilityName))
                {
                    _dominantFlux = tag.FluxAbilityName;
                    break;
                }
            }
        }

        var palette = PixelPaletteForge.ForContext(zoneCtx);
        int noiseSeed = TracerySeedRegistry.Derive(worldSeed, $"evolve:{set.EntityId}");

        mat.SetShaderParameter("tex_primitive", set.PrimitiveTex);
        mat.SetShaderParameter("tex_pixel16", set.Pixel16Tex);
        mat.SetShaderParameter("tex_hd", set.HdTex);
        mat.SetShaderParameter("dissolve_noise", set.DissolveNoiseTex);
        mat.SetShaderParameter("palette_lut", palette.Texture);
        mat.SetShaderParameter("flux_accent", ResolveFluxAccent(_dominantFlux));
        mat.SetShaderParameter("dither_seed", (float)(noiseSeed % 997));
        mat.SetShaderParameter("evolution_t", 0.0f);

        _activeMaterial = mat;
        EvolutionT = 0.0f;
        _lastStagePublished = -1;

        if (TargetRect != null)
        {
            TargetRect.Texture = set.HdTex;
            TargetRect.Material = mat;
        }
    }

    /// <summary>
    /// Tweens smoothly to targetStage (0 = Primitive, 1 = 16-bit, 2 = HD) and
    /// publishes entity.evolved on StarLight when crossing integer thresholds.
    /// </summary>
    public void TweenToStage(float targetStage, float? durationOverride = null, StarLight? starLight = null)
    {

        if (_activeMaterial == null || _currentSet == null) return;

        float clamped = Mathf.Clamp(targetStage, 0.0f, 2.0f);
        float dur = durationOverride ?? StageDurationSeconds;

        _activeTween?.Kill();
        _activeTween = CreateTween();
        _activeTween.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        _activeTween.TweenMethod(Callable.From<float>(v =>
        {
            EvolutionT = v;
            _activeMaterial.SetShaderParameter("evolution_t", v);

            int stageInt = Mathf.FloorToInt(v + 0.001f);
            if (stageInt != _lastStagePublished && stageInt >= 1)
            {
                _lastStagePublished = stageInt;
                starLight?.Publish(StarLight.TopicEntityEvolved,
                    new EntityEvolvedEvent(_currentSet.EntityId, stageInt, _dominantFlux, _currentSet.PaletteSeed));
            }
        }), EvolutionT, clamped, dur);
    }

    /// <summary>
    /// Bakes the resolved shader output into a reusable ImageTexture for trading cards,
    /// promo exports, or HUD thumbnails without ongoing per-frame shader cost.
    /// </summary>
    public async Task<ImageTexture?> BakeFinalImageAsync(Vector2I size, int stage)
    {
        if (_activeMaterial == null || _currentSet == null) return null;

        var key = (_currentSet.PaletteSeed, stage);
        if (BakedCache.TryGetValue(key, out var cached))
            return cached;

        var vp = new SubViewport
        {
            Size = size,
            TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once
        };

        var quad = new TextureRect
        {
            Texture = _currentSet.HdTex,
            Material = _activeMaterial,
            Size = size,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize
        };
        _activeMaterial.SetShaderParameter("evolution_t", (float)stage);

        // Force object-space UVs on any rydia_surface material so SubViewport bakes stay position-independent.
        if (_activeMaterial.Shader?.ResourcePath?.Contains("rydia_surface") == true)
            _activeMaterial.SetShaderParameter("use_object_space", true);

        vp.AddChild(quad);
        AddChild(vp);

        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Image img = vp.GetTexture().GetImage();
        var tex = ImageTexture.CreateFromImage(img);
        BakedCache[key] = tex;

        vp.QueueFree();
        return tex;
    }

    /// <summary>
    /// Helper to mirror the active Flux accent onto a SpitefulCartography biome material
    /// so terrain chunks and crystal anomalies pulse in sync with character evolution.
    /// </summary>
    public void SyncSpitefulCartographyMaterial(ShaderMaterial biomeMaterial)
    {
        biomeMaterial.SetShaderParameter("flux_accent", ResolveFluxAccent(_dominantFlux));
        biomeMaterial.SetShaderParameter("evolution_t", EvolutionT);
        biomeMaterial.SetShaderParameter("grid_res", GridResForTier(EffectiveTier));
    }
}
