using Godot;
using System;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.SpitefulCartography;

public readonly record struct RydiaBiomePrompt(
    int Seed,
    IReadOnlyCollection<string> AetherTags,
    IReadOnlyCollection<string> TraceryTokens
);

/// <summary>
/// GPU/shader material layer. Applies the triplanar biome shader to a chunk mesh
/// and drives per-instance palette parameters from the zone seed.
/// </summary>
public static class PainterAdeptRydia
{
    private const string ShaderPath = "res://shaders/biome_triplanar.gdshader";
    private const string SurfaceShaderPath = "res://shaders/rydia_surface.gdshader";

    private static Shader _biomeShader;
    private static Shader _surfaceShader;
    private static readonly Dictionary<string, ShaderMaterial> _surfaceMaterialCache = new();

    private static string BuildSurfaceCacheKey(ZoneVisualContext ctx)
    {
        var parts = new List<string>();
        if (ctx.AetherTags != null)
            foreach (var t in ctx.AetherTags)
                if (!string.IsNullOrWhiteSpace(t)) parts.Add(t.Trim().ToLowerInvariant());
        if (ctx.TraceryDescriptors != null)
            foreach (var d in ctx.TraceryDescriptors)
                if (!string.IsNullOrWhiteSpace(d)) parts.Add(d.Trim().ToLowerInvariant());
        parts.Sort(StringComparer.Ordinal);
        return $"{ctx.Seed}|{ctx.ZoneId}|{string.Join(",", parts)}";
    }

    private static Shader GetBiomeShader()
    {
        // Loaded once and kept: shaders are expensive, Rydia is not.
        if (_biomeShader == null)
        {
            _biomeShader = GD.Load<Shader>(ShaderPath);
        }
        return _biomeShader;
    }

    /// <summary>
    /// Build a fresh triplanar ShaderMaterial for a chunk mesh, bound to the zone's palette.
    /// </summary>
    public static ShaderMaterial CreateBiomeMaterial(int seed)
    {
        return CreateBiomeMaterial(new RydiaBiomePrompt(seed, Array.Empty<string>(), Array.Empty<string>()));
    }

    /// <summary>
    /// Build a fresh triplanar ShaderMaterial for a chunk mesh, bound to the zone's palette.
    /// Add this to PainterAdeptRydia so Starlight/Constellation bus events can repaint live zones in-place:
    /// </summary>
    public static ShaderMaterial CreateBiomeMaterial(ZoneVisualContext ctx)
    {
        var material = new ShaderMaterial();
        material.Shader = GetBiomeShader();
        UpdateBiomeMaterial(material, ctx);
        return material;
    }

    public static void UpdateBiomeMaterial(ShaderMaterial material, ZoneVisualContext ctx)
    {
        var palette = PixelPaletteForge.ForContext(ctx);
        material.SetShaderParameter("palette_tex", palette.Texture);
        if (palette.MaterialLutTexture != null)
            material.SetShaderParameter("material_lut", palette.MaterialLutTexture);

        var rng = new RandomNumberGenerator();
        rng.Seed = (uint)(ctx.Seed & 0x7FFFFFFF);

        int patternStyle = palette.ThemeTag switch
        {
            "ruin"     => 2, // 16x8 flagstones + Row-3 mortar
            "volcanic" => 1, // Cracked earth / magma fissures
            "arid"     => 3, // Wind-swept sand ripples
            "frost"    => 3, // Snow drifts
            _          => rng.RandiRange(0, 1) // Organic tufts or cracked clearings
        };

        int cliffStyle = palette.ThemeTag switch
        {
            "volcanic" => 2, // Basalt columns
            "aether"   => 2, // Crystalline spires
            "arid"     => 0, // Sedimentary mesa strata
            _          => rng.RandiRange(0, 1)
        };

        bool glows = palette.ThemeTag is "aether" or "volcanic";

        material.SetShaderParameter("pattern_style", patternStyle);
        material.SetShaderParameter("cliff_style", cliffStyle);
        material.SetShaderParameter("macro_scale", rng.RandfRange(0.05f, 0.14f));
        material.SetShaderParameter("accent_density", glows ? 0.84f : rng.RandfRange(0.87f, 0.94f));
        material.SetShaderParameter("emissive_boost", glows ? 0.24f : 0.18f);
        material.SetShaderParameter("accent_glows", glows);
        material.SetShaderParameter("seed_offset", new Vector2(rng.RandfRange(-512f, 512f), rng.RandfRange(-512f, 512f)));
    }

    public static ShaderMaterial CreateBiomeMaterial(RydiaBiomePrompt prompt)
    {
        var material = new ShaderMaterial();
        material.Shader = GetBiomeShader();

        var palette = PixelPaletteForge.ForContext(new ZoneVisualContext(prompt.Seed, "", prompt.AetherTags, prompt.TraceryTokens));
        material.SetShaderParameter("palette_tex", palette.Texture);
        if (palette.MaterialLutTexture != null)
            material.SetShaderParameter("material_lut", palette.MaterialLutTexture);

        var rng = new RandomNumberGenerator();
        rng.Seed = (ulong)prompt.Seed;

        // Baseline deterministic rolls from seed
        int patternStyle = rng.RandiRange(0, 3);
        int cliffStyle = rng.RandiRange(0, 2);
        float macroScale = rng.RandfRange(0.05f, 0.14f);
        float accentDensity = rng.RandfRange(0.86f, 0.94f);
        float emissiveBoost = 0.18f;
        bool accentGlows = false;

        // Let AetherWeave tags & Tracery words steer the brushwork
        void ApplyToken(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            string t = raw.ToLowerInvariant();

            // Surface motif
            if (t.Contains("ruin") || t.Contains("temple") || t.Contains("citadel") || t.Contains("cobble"))
                patternStyle = 2; // 16x8 flagstones with Row-3 mortar
            else if (t.Contains("cracked") || t.Contains("scorched") || t.Contains("wasteland") || t.Contains("arid"))
                patternStyle = 1; // Cracked dry earth
            else if (t.Contains("dune") || t.Contains("frost") || t.Contains("tide") || t.Contains("wind"))
                patternStyle = 3; // Wind-swept ripples
            else if (t.Contains("meadow") || t.Contains("grove") || t.Contains("moss") || t.Contains("overgrown"))
                patternStyle = 0; // Grass tufts

            // Cliff motif
            if (t.Contains("basalt") || t.Contains("crystal") || t.Contains("spire"))
                cliffStyle = 2; // Columnar ribs
            else if (t.Contains("crag") || t.Contains("jagged") || t.Contains("abyss"))
                cliffStyle = 1; // Diagonal facets
            else if (t.Contains("strata") || t.Contains("canyon") || t.Contains("cliff"))
                cliffStyle = 0; // Horizontal strata

            // Scatter density & magic glow
            if (t.Contains("bloom") || t.Contains("lush") || t.Contains("infested"))
                accentDensity = 0.78f; // Rich Row-2 flower/crystal scatter
            if (t.Contains("aether") || t.Contains("ignis") || t.Contains("rune") || t.Contains("magma") || t.Contains("leyline"))
            {
                accentGlows = true;
                emissiveBoost = 0.24f;
            }
        }

        foreach (var tag in prompt.AetherTags) ApplyToken(tag);
        foreach (var token in prompt.TraceryTokens) ApplyToken(token);

        material.SetShaderParameter("pattern_style", patternStyle);
        material.SetShaderParameter("cliff_style", cliffStyle);
        material.SetShaderParameter("macro_scale", macroScale);
        material.SetShaderParameter("accent_density", accentDensity);
        material.SetShaderParameter("emissive_boost", emissiveBoost);
        material.SetShaderParameter("accent_glows", accentGlows);
        material.SetShaderParameter("seed_offset", new Vector2(rng.RandfRange(-512f, 512f), rng.RandfRange(-512f, 512f)));

        return material;
    }

    /// <summary>
    /// Set the per-instance palette column shift on a mesh instance.
    /// Same table, different starting column — variety without a second texture upload.
    /// </summary>
    public static void ApplyBiomeColor(GeometryInstance3D geometry, int seed)
    {
        float shift = (float)(((seed % 4) + 4) % 4);
        geometry.SetInstanceShaderParameter("palette_shift", shift);
    }

    /// <summary>
    /// Returns a cached shared ShaderMaterial backed by shaders/rydia_surface.gdshader
    /// and the extended 8x8 RGBA8 LUT for models, characters, and skyline ruins.
    /// Use ApplySurfacePaletteShift(...) to vary instances without duplicating materials.
    /// </summary>
    public static ShaderMaterial GetOrCreateSurfaceMaterial(
        ZoneVisualContext ctx,
        Texture2D indexFlipbook = null,
        int flipbookFrames = 1,
        float gridRes = 32.0f,
        float cycleFps = 6.0f)
    {
        _surfaceShader ??= GD.Load<Shader>(SurfaceShaderPath);

        string cacheKey = BuildSurfaceCacheKey(ctx);
        if (!_surfaceMaterialCache.TryGetValue(cacheKey, out var material) || !GodotObject.IsInstanceValid(material))
        {
            material = new ShaderMaterial { Shader = _surfaceShader };
            _surfaceMaterialCache[cacheKey] = material;
        }

        var palette8 = PixelPaletteForge.ForContext8x8(ctx);
        material.SetShaderParameter("palette_tex", palette8.Texture);
        if (indexFlipbook != null)
            material.SetShaderParameter("index_tex", indexFlipbook);
        material.SetShaderParameter("flipbook_frames", Mathf.Max(1, flipbookFrames));
        material.SetShaderParameter("grid_res", Mathf.Max(1.0f, gridRes));
        material.SetShaderParameter("flipbook_fps", cycleFps);
        return material;
    }

    /// <summary>
    /// Refreshes an existing surface ShaderMaterial's palette_tex and tag-driven grid_res
    /// when zone tags mutate or a zone transition occurs.
    /// </summary>
    /// <summary>
    /// Computes normalized (Tracery, AetherWeave, GM/WorldBlackboard) weights and a deterministic
    /// motif seed from a ZoneVisualContext so marching-squares terrain shaders evolve creatively
    /// as zone tags change.
    /// </summary>
    public static Vector3 ComputeTagWeights(ZoneVisualContext ctx, out int motifSeed)
    {
        float traceryW = 0.2f;
        float aetherW = 0.2f;
        float gmW = 0.2f;
        int hash = ctx.Seed;

        void MixTag(string raw, bool isTracery)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            string t = raw.Trim().ToLowerInvariant();
            unchecked
            {
                foreach (char c in t)
                    hash = (hash * 31) + c;
            }

            if (isTracery)
            {
                traceryW += 1.0f;
                return;
            }

            if (t.StartsWith("gm.tag.") || t.StartsWith("perk:") || t.StartsWith("quest:") ||
                t.Contains("volatile") || t.Contains("hunter") || t.Contains("anomaly"))
            {
                gmW += 1.0f;
            }
            else if (t.Contains("aether") || t.Contains("flux") || t.Contains("awakened") ||
                     t.Contains("chromatic") || t.Contains("lunar") || t.Contains("solar") ||
                     t.Contains("void") || t.Contains("rune") || t.StartsWith("zone."))
            {
                aetherW += 1.0f;
            }
            else
            {
                traceryW += 0.65f;
            }
        }

        if (ctx.AetherTags != null)
            foreach (var tag in ctx.AetherTags) MixTag(tag, isTracery: false);
        if (ctx.TraceryDescriptors != null)
            foreach (var desc in ctx.TraceryDescriptors) MixTag(desc, isTracery: true);

        float total = Mathf.Max(traceryW + aetherW + gmW, 0.001f);
        motifSeed = hash & 0x7FFFFFFF;
        return new Vector3(traceryW / total, aetherW / total, gmW / total);
    }

    public static void RefreshZoneSurfaceMaterial(ShaderMaterial material, ZoneVisualContext ctx)
    {
        if (material == null || !GodotObject.IsInstanceValid(material))
            return;

        var allTags = new List<string>();
        if (ctx.AetherTags != null) allTags.AddRange(ctx.AetherTags);
        if (ctx.TraceryDescriptors != null) allTags.AddRange(ctx.TraceryDescriptors);

        var palette8 = PixelPaletteForge.ForContext8x8(ctx);
        material.SetShaderParameter("palette_tex", palette8.Texture);
        material.SetShaderParameter("grid_res", ResolveTagDrivenGridRes(allTags));
        Vector3 weights = ComputeTagWeights(ctx, out int motifSeed);
        material.SetShaderParameter("tag_weights", weights);
        material.SetShaderParameter("tag_motif_seed", motifSeed);
    }

    /// <summary>
    /// Creates (or retrieves cached) voxel surface ShaderMaterial using shaders/rydia_surface.gdshader
    /// bound to the extended 8x8 RGBA8 LUT. Maps AetherWeave/Tracery tokens to layout_mode,
    /// sdf_style, and flipbook_blend automatically.
    /// </summary>
    /// <summary>
    /// Chooses 4x4 retro vs 8x8 indexed voxel resolution dynamically from active
    /// Tracery, GM, and AetherWeave tags so zones visually evolve as tags accumulate.
    /// </summary>
    public static float ResolveTagDrivenGridRes(IReadOnlyCollection<string> tags)
    {
        if (tags == null || tags.Count == 0)
            return 4.0f;

        bool hasRichTag = false;
        foreach (var raw in tags)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string t = raw.ToLowerInvariant();
            if (t.Contains("boss") || t.Contains("gargant"))
                return 12.0f;
            if (t.Contains("awakened") || t.Contains("volatile") || t.Contains("chromatic") ||
                t.Contains("ruin") || t.Contains("temple") || t.Contains("flux_unstable") ||
                t.Contains("perk:") || t.Contains("gm.tag."))
            {
                hasRichTag = true;
            }
        }
        return hasRichTag || tags.Count >= 4 ? 8.0f : 4.0f;
    }

    public static ShaderMaterial CreateVoxelSurfaceMaterial(
        ZoneVisualContext ctx,
        bool useObjectSpace = true,
        float gridRes = 16.0f,
        float cycleFps = 6.0f,
        Texture2D indexFlipbook = null,
        int flipbookFrames = 1)
    {
        var mat = GetOrCreateSurfaceMaterial(
            ctx,
            indexFlipbook: indexFlipbook,
            flipbookFrames: flipbookFrames,
            gridRes: gridRes,
            cycleFps: cycleFps);

        int layoutMode = 0;
        int sdfStyle = 0;
        float flipbookBlend = 0.0f;
        bool animateRow7 = true;

        void ApplyVoxelToken(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            string t = raw.ToLowerInvariant();

            if (t.Contains("brick") || t.Contains("temple") || t.Contains("ruin") || t.Contains("citadel") || t.Contains("castle"))
            {
                layoutMode = 2;
                sdfStyle = 0;
            }
            else if (t.Contains("chevron"))
            {
                layoutMode = 2;
                sdfStyle = 1;
            }
            else if (t.Contains("strata") || t.Contains("cliff") || t.Contains("mesa") || t.Contains("ridge"))
            {
                layoutMode = 1;
            }
            else if (t.Contains("herringbone") || t.Contains("tile"))
            {
                layoutMode = 5;
            }
            else if (t.Contains("noise") || t.Contains("organic") || t.Contains("moss"))
            {
                layoutMode = 4;
            }

            if (t.Contains("rune") || t.Contains("diamond") || t.Contains("aether"))
            {
                if (layoutMode == 0)
                {
                    layoutMode = 2;
                    sdfStyle = 2;
                }
                animateRow7 = true;
                flipbookBlend = Mathf.Max(flipbookBlend, 0.35f);
            }

            if (t.Contains("awakened") || t.Contains("corrupted") || t.Contains("flux_unstable"))
            {
                if (indexFlipbook != null)
                    layoutMode = 3;
                animateRow7 = true;
                flipbookBlend = Mathf.Max(flipbookBlend, 0.25f);
            }
        }

        if (ctx.AetherTags != null)
            foreach (var tag in ctx.AetherTags) ApplyVoxelToken(tag);
        if (ctx.TraceryDescriptors != null)
            foreach (var token in ctx.TraceryDescriptors) ApplyVoxelToken(token);

        mat.SetShaderParameter("use_object_space", useObjectSpace);
        mat.SetShaderParameter("layout_mode", layoutMode);
        mat.SetShaderParameter("sdf_style", sdfStyle);
        mat.SetShaderParameter("flipbook_blend", flipbookBlend);
        mat.SetShaderParameter("animate_row7", animateRow7);
        return mat;
    }

    /// <summary>
    /// Pushes up to 8 world-space beacons (xyz = pos, w = radius) into rydia_surface.gdshader
    /// and updates the global rydia_beacon_count uniform.
    /// </summary>
    public static void PushBeacons(ShaderMaterial mat, IReadOnlyList<Vector4> beacons)
    {
        if (mat == null) return;

        int count = beacons == null ? 0 : Mathf.Min(beacons.Count, 8);
        var packed = new Godot.Collections.Array<Vector4>();
        for (int i = 0; i < 8; i++)
            packed.Add(i < count ? beacons[i] : Vector4.Zero);

        mat.SetShaderParameter("beacon_pos_radius", packed);
        RenderingServer.GlobalShaderParameterSet("rydia_beacon_count", count);
    }

    /// <summary>
    /// Applies a shared rydia_surface ShaderMaterial and per-instance palette_shift (seed % 8)
    /// without duplicating ShaderMaterial VRAM.
    /// </summary>
    public static void ApplyVoxelSurface(GeometryInstance3D target, ShaderMaterial sharedMat, int seed)
    {
        if (target == null || sharedMat == null)
            return;

        target.MaterialOverride = sharedMat;
        ApplySurfacePaletteShift(target, seed);
    }

    /// <summary>
    /// Sets the per-instance 0..7 palette_shift on a model/ruin using rydia_surface.gdshader.
    /// </summary>
    public static void ApplySurfacePaletteShift(GeometryInstance3D geometry, int shift)
    {
        float wrapped = (float)(((shift % 8) + 8) % 8);
        geometry.SetInstanceShaderParameter("palette_shift", wrapped);
    }
}
