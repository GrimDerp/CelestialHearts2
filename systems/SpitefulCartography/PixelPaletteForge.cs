using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Seed-derived pixel palette system. Derives a per-zone seed from the world seed
/// via TracerySeedRegistry, maps it to a style profile (Zelda / SF2 anime), and
/// builds the 4x4 palette texture sampled by biome_triplanar.gdshader:
/// row 0 = grass caps, row 1 = rock/cliff trims, row 2 = accents, row 3 = dark dither variants.
/// </summary>
public static class PixelPaletteForge
{
    public enum StyleProfile { Zelda, SF2Anime }

    public struct PaletteData
    {
        public StyleProfile Profile;
        public int Seed;
        public string ThemeTag;              // e.g., "volcanic", "frost", "aether", "lush"
        public int Width;                    // 4 for legacy 4x4 LUT, 8 for extended 8x8 LUT
        public int Height;                   // 4 for legacy 4x4 LUT, 8 for extended 8x8 LUT
        public Color[] Colors;               // 16 colors (4x4) or 64 colors (8x8)
        public MaterialEntry[] Materials;    // 16 entries (4x4) or 64 entries (8x8) aligned 1:1 with Colors
        public ImageTexture Texture;         // RGBA8 LUT ready to hand to a shader
        public ImageTexture MaterialLutTexture; // Companion 4x4 or 8x8 RGBA8: R=rough, G=emissive, B=reflect, A=bump
    }

    // Keyed by (Seed, ThemeTag) to fix the previous 32-bit shift collision (int << 32).
    private static readonly System.Collections.Generic.Dictionary<(int Seed, string ThemeTag), PaletteData> _cache = new();
    private static readonly System.Collections.Generic.Dictionary<(int Seed, string ThemeTag), PaletteData> _cache8x8 = new();

    /// <summary>
    /// Primary entry point: derives the zone seed via TracerySeedRegistry and applies
    /// AetherWeave tags + Tracery descriptors to build the 4x4 palette.
    /// </summary>
    public static PaletteData ForZone(
        int worldSeed,
        string zoneId,
        IReadOnlyCollection<string> aetherTags = null,
        IReadOnlyCollection<string> traceryDescriptors = null)
    {
        int seed = TracerySeedRegistry.Derive(worldSeed, "palette:" + zoneId);
        var ctx = new ZoneVisualContext(
            seed,
            zoneId,
            aetherTags ?? Array.Empty<string>(),
            traceryDescriptors ?? Array.Empty<string>()
        );
        return ForContext(ctx);
    }

    public static PaletteData ForSeed(int seed) => ForContext(ZoneVisualContext.FromSeed(seed));

    public static PaletteData ForContext(ZoneVisualContext ctx)
    {
        string themeTag = ResolveDominantTheme(ctx.AetherTags, ctx.TraceryDescriptors);
        var key = (ctx.Seed, themeTag);
        if (_cache.TryGetValue(key, out var data))
            return data;

        // Odd/even split keeps both profiles reachable without a config file to babysit.
        var profile = (StyleProfile)((ctx.Seed % 2 + 2) % 2);
        var colors = BuildColors(profile, ctx.Seed, themeTag);
        var materials = PaletteMaterialTable.BuildForTheme(themeTag);
        var texture = BuildTexture(colors);
        var matLut = PixelTileRecipeForge.BuildMaterialLutTexture(materials);

        data = new PaletteData
        {
            Profile = profile,
            Seed = ctx.Seed,
            ThemeTag = themeTag,
            Width = 4,
            Height = 4,
            Colors = colors,
            Materials = materials,
            Texture = texture,
            MaterialLutTexture = matLut
        };
        _cache[key] = data;
        return data;
    }

    /// <summary>
    /// Extended 8x8 RGBA8 LUT entry point (64 colors):
    /// rows 0–3 (cols 0–3) match the legacy 4x4 terrain contract identically;
    /// rows 4–5 = architecture (temple/ruin/castle);
    /// row 6    = character / StarShipAI hull bands;
    /// row 7    = 8-frame palette-cycling ramp.
    /// </summary>
    public static PaletteData ForZone8x8(
        int worldSeed,
        string zoneId,
        IReadOnlyCollection<string> aetherTags = null,
        IReadOnlyCollection<string> traceryDescriptors = null)
    {
        int seed = TracerySeedRegistry.Derive(worldSeed, "palette:" + zoneId);
        var ctx = new ZoneVisualContext(
            seed,
            zoneId,
            aetherTags ?? Array.Empty<string>(),
            traceryDescriptors ?? Array.Empty<string>()
        );
        return ForContext8x8(ctx);
    }

    public static PaletteData ForSeed8x8(int seed) => ForContext8x8(ZoneVisualContext.FromSeed(seed));

    public static PaletteData ForContext8x8(ZoneVisualContext ctx)
    {
        string themeTag = ResolveDominantTheme(ctx.AetherTags, ctx.TraceryDescriptors);
        var key = (ctx.Seed, themeTag);
        if (_cache8x8.TryGetValue(key, out var cached))
            return cached;

        // Reuse the exact 4x4 base palette so rows 0–3 (cols 0–3) stay bit-for-bit identical.
        PaletteData base4 = ForContext(ctx);
        Color[] colors64 = BuildColors8x8(base4.Colors, base4.Profile, ctx.Seed, themeTag);
        MaterialEntry[] materials64 = PaletteMaterialTable.BuildForTheme8x8(themeTag);
        ImageTexture tex = BuildTexture8x8(colors64);
        ImageTexture matLut8 = PixelTileRecipeForge.BuildMaterialLutTexture8x8(materials64);

        var data = new PaletteData
        {
            Profile = base4.Profile,
            Seed = ctx.Seed,
            ThemeTag = themeTag,
            Width = 8,
            Height = 8,
            Colors = colors64,
            Materials = materials64,
            Texture = tex,
            MaterialLutTexture = matLut8
        };
        _cache8x8[key] = data;
        return data;
    }

    /// <summary>
    /// Quantize a color to the nearest palette entry in CIELAB space.
    /// Lab, not RGB: perceptual distance is why this looks like art and not math homework.
    /// </summary>
    public static Color Quantize(Color c, PaletteData data)
    {
        var target = ToLab(c);
        float bestDist = float.MaxValue;
        int bestIndex = 0;
        for (int i = 0; i < data.Colors.Length; i++)
        {
            var lab = ToLab(data.Colors[i]);
            float dr = target[0] - lab[0];
            float dg = target[1] - lab[1];
            float db = target[2] - lab[2];
            float dist = dr * dr + dg * dg + db * db;
            if (dist < bestDist)
            {
                bestDist = dist;
                bestIndex = i;
            }
        }
        return data.Colors[bestIndex];
    }

    private static Color[] BuildColors(StyleProfile profile, int seed)
    {
        var rng = new RandomNumberGenerator();
        rng.Seed = (uint)(seed & 0x7FFFFFFF);

        // Start with your Zelda or SF2Anime base palette
        return profile switch
        {
            StyleProfile.Zelda => ZeldaPalette(rng),
            _ => SF2AnimePalette(rng),
        };
    }

    private static Color[] ApplyTheme(Color[] c, string themeTag, StyleProfile profile)
    {
        return themeTag switch
        {
            "volcanic" => ApplyVolcanicTheme(c, profile),
            "frost"    => ApplyFrostTheme(c, profile),
            "arid"     => ApplyAridTheme(c, profile),
            "aether"    => ApplyAetherTheme(c, profile),
            "ruin"      => ApplyRuinTheme(c, profile),
            "defender"  => ApplyDefenderTheme(c, profile),
            "lunar"     => ApplyLunarTheme(c),
            "solar"     => ApplySolarTheme(c),
            "fungal"    => ApplyFungalTheme(c),
            "corrupted" => ApplyCorruptedTheme(c),
            "oceanic"   => ApplyOceanicTheme(c),
            "copper"    => ApplyCopperTheme(c),
            "terra"     => ApplyTerraTheme(c),
            "astral"    => ApplyAstralTheme(c),
            "void"      => ApplyVoidTheme(c),
            _           => c
        };
    }

    private static Color[] BuildColors(StyleProfile profile, int seed, string themeTag)
    {
        var rng = new RandomNumberGenerator();
        rng.Seed = (uint)(seed & 0x7FFFFFFF);

        // Start with your Zelda or SF2Anime base palette
        var baseColors = profile switch
        {
            StyleProfile.Zelda => ZeldaPalette(rng),
            _ => SF2AnimePalette(rng),
        };

        // Apply biome/elemental overrides from AetherWeave & Tracery while keeping
        // the 4-row contract: [0]=cap, [1]=cliff, [2]=accent, [3]=dark dither.
        return ApplyTheme(baseColors, themeTag, profile);
    }

    private static Color[] ApplyVolcanicTheme(Color[] c, StyleProfile profile)
    {
        bool anime = profile == StyleProfile.SF2Anime;
        // Row 0: cooled ash / charcoal crust
        c[0] = anime ? new Color(0.24f, 0.20f, 0.28f) : new Color(0.22f, 0.20f, 0.20f);
        c[1] = new Color(0.17f, 0.15f, 0.17f);
        c[2] = new Color(0.32f, 0.27f, 0.30f);
        c[3] = new Color(0.12f, 0.10f, 0.12f);
        // Row 2: molten lava / ember accents
        c[8]  = new Color(0.98f, 0.42f, 0.14f);
        c[9]  = new Color(0.98f, 0.78f, 0.22f);
        c[10] = new Color(0.86f, 0.20f, 0.18f);
        c[11] = new Color(0.55f, 0.22f, 0.20f);
        // Row 3: deep crimson-charcoal dither shadows
        c[12] = new Color(0.26f, 0.10f, 0.12f);
        c[15] = new Color(0.10f, 0.06f, 0.08f);
        return c;
    }

    private static Color[] ApplyFrostTheme(Color[] c, StyleProfile profile)
    {
        bool anime = profile == StyleProfile.SF2Anime;
        // Row 0: crisp snow / glacial cyan
        c[0] = anime ? new Color(0.76f, 0.88f, 0.96f) : new Color(0.82f, 0.88f, 0.92f);
        c[1] = new Color(0.64f, 0.78f, 0.90f);
        c[2] = new Color(0.90f, 0.95f, 0.99f);
        c[3] = new Color(0.50f, 0.66f, 0.82f);
        // Row 2: ice crystal / aurora accents
        c[8]  = new Color(0.35f, 0.92f, 0.95f);
        c[9]  = new Color(0.78f, 0.56f, 0.96f);
        c[10] = new Color(0.96f, 0.98f, 1.00f);
        c[11] = new Color(0.45f, 0.65f, 0.85f);
        // Row 3: deep slate-blue dither shadows
        c[12] = new Color(0.25f, 0.36f, 0.54f);
        c[15] = new Color(0.14f, 0.22f, 0.38f);
        return c;
    }

    private static Color[] ApplyAridTheme(Color[] c, StyleProfile profile)
    {
        // Row 0: golden sand / dry steppe
        c[0] = new Color(0.82f, 0.68f, 0.42f);
        c[1] = new Color(0.74f, 0.58f, 0.34f);
        c[2] = new Color(0.90f, 0.78f, 0.50f);
        c[3] = new Color(0.62f, 0.48f, 0.28f);
        // Row 1: warm terracotta mesa rock
        c[4] = new Color(0.68f, 0.38f, 0.26f);
        c[5] = new Color(0.56f, 0.30f, 0.20f);
        c[6] = new Color(0.78f, 0.46f, 0.32f);
        c[7] = new Color(0.44f, 0.22f, 0.16f);
        return c;
    }

    private static Color[] ApplyAetherTheme(Color[] c, StyleProfile profile)
    {
        // Shift ground toward twilight teal/indigo and supercharge Row 2 accents
        c[0] = new Color(0.24f, 0.36f, 0.52f);
        c[1] = new Color(0.18f, 0.28f, 0.44f);
        c[2] = new Color(0.32f, 0.46f, 0.64f);
        c[3] = new Color(0.14f, 0.20f, 0.34f);
        // Row 2: glowing Aether cyan, magenta, and starlight gold
        c[8]  = new Color(0.28f, 0.95f, 0.92f);
        c[9]  = new Color(0.88f, 0.42f, 0.96f);
        c[10] = new Color(0.98f, 0.88f, 0.44f);
        c[11] = new Color(0.46f, 0.64f, 0.98f);
        return c;
    }

    private static Color[] ApplyRuinTheme(Color[] c, StyleProfile profile)
    {
        // Row 0: weathered flagstone / mossy slate
        c[0] = new Color(0.44f, 0.48f, 0.46f);
        c[1] = new Color(0.36f, 0.40f, 0.39f);
        c[2] = new Color(0.54f, 0.58f, 0.55f);
        c[3] = new Color(0.28f, 0.32f, 0.31f);
        return c;
    }

    private static Color[] ApplyDefenderTheme(Color[] c, StyleProfile profile)
    {
        // Disciplined 4-color palette: Obsidian, dark glass, and restrained cyan/slate accents.
        var obsidian = new Color("#0B0E17");
        var glass = new Color("#22364C");
        var glassLight = new Color("#2F4966");
        var accent = new Color("#3B7A8C");

        c[0] = obsidian; c[1] = obsidian; c[2] = glass; c[3] = glassLight;
        c[4] = obsidian; c[5] = glass; c[6] = glass; c[7] = glassLight;
        c[8] = accent; c[9] = glassLight; c[10] = accent; c[11] = glass;
        c[12] = obsidian; c[13] = obsidian; c[14] = glass; c[15] = accent.Darkened(0.35f);
        return c;
    }

    private static Color[] ApplyLunarTheme(Color[] c)
    {
        c[0] = new Color("#5A6275"); c[1] = new Color("#6E778C"); c[2] = new Color("#848FA6"); c[3] = new Color("#A2ACC2");
        c[4] = new Color("#2A3040"); c[5] = new Color("#384054"); c[6] = new Color("#475069"); c[7] = new Color("#586380");
        c[8] = new Color("#9EC5E6"); c[9] = new Color("#C8D8E8"); c[10] = new Color("#6B88A8"); c[11] = new Color("#E2ECFA");
        c[12] = new Color("#141824"); c[13] = new Color("#1C2233"); c[14] = new Color("#252C40"); c[15] = new Color("#303850");
        return c;
    }

    private static Color[] ApplySolarTheme(Color[] c)
    {
        c[0] = new Color("#8A6238"); c[1] = new Color("#A67844"); c[2] = new Color("#C29256"); c[3] = new Color("#D9B273");
        c[4] = new Color("#4D2E1E"); c[5] = new Color("#663D26"); c[6] = new Color("#824E30"); c[7] = new Color("#9E643C");
        c[8] = new Color("#E6A832"); c[9] = new Color("#D9712B"); c[10] = new Color("#F2CB6B"); c[11] = new Color("#B85028");
        c[12] = new Color("#26150E"); c[13] = new Color("#331C12"); c[14] = new Color("#452618"); c[15] = new Color("#593320");
        return c;
    }

    private static Color[] ApplyFungalTheme(Color[] c)
    {
        c[0] = new Color("#3E3252"); c[1] = new Color("#4F3F69"); c[2] = new Color("#644F80"); c[3] = new Color("#7D669C");
        c[4] = new Color("#221C30"); c[5] = new Color("#2E2640"); c[6] = new Color("#3D3252"); c[7] = new Color("#4D4066");
        c[8] = new Color("#3DA89B"); c[9] = new Color("#9E5490"); c[10] = new Color("#64B888"); c[11] = new Color("#C97FB8");
        c[12] = new Color("#120E1A"); c[13] = new Color("#1A1526"); c[14] = new Color("#241D33"); c[15] = new Color("#302742");
        return c;
    }

    private static Color[] ApplyCorruptedTheme(Color[] c)
    {
        c[0] = new Color("#241D2E"); c[1] = new Color("#30253D"); c[2] = new Color("#3D2E4D"); c[3] = new Color("#4F3B61");
        c[4] = new Color("#15111C"); c[5] = new Color("#1E1829"); c[6] = new Color("#292038"); c[7] = new Color("#362B47");
        c[8] = new Color("#A83268"); c[9] = new Color("#6E38A8"); c[10] = new Color("#C23A4A"); c[11] = new Color("#8A4DC2");
        c[12] = new Color("#0A080E"); c[13] = new Color("#120D1A"); c[14] = new Color("#1A1324"); c[15] = new Color("#241A33");
        return c;
    }

    private static Color[] ApplyOceanicTheme(Color[] c)
    {
        c[0] = new Color("#23505E"); c[1] = new Color("#2D6675"); c[2] = new Color("#3A7D8C"); c[3] = new Color("#4C96A6");
        c[4] = new Color("#132C36"); c[5] = new Color("#1B3C47"); c[6] = new Color("#244E5C"); c[7] = new Color("#2F6270");
        c[8] = new Color("#5CC2B8"); c[9] = new Color("#4099A8"); c[10] = new Color("#8AD6CC"); c[11] = new Color("#2D738A");
        c[12] = new Color("#0A181F"); c[13] = new Color("#0F232C"); c[14] = new Color("#16303B"); c[15] = new Color("#1E3E4C");
        return c;
    }

    private static Color[] ApplyCopperTheme(Color[] c)
    {
        c[0] = new Color("#3E6960"); c[1] = new Color("#4F8075"); c[2] = new Color("#64968B"); c[3] = new Color("#7DAD9F");
        c[4] = new Color("#523629"); c[5] = new Color("#694534"); c[6] = new Color("#805540"); c[7] = new Color("#99684E");
        c[8] = new Color("#B87E49"); c[9] = new Color("#D49E5A"); c[10] = new Color("#4D9E8E"); c[11] = new Color("#8C5636");
        c[12] = new Color("#1F1510"); c[13] = new Color("#2B1D16"); c[14] = new Color("#38261D"); c[15] = new Color("#473125");
        return c;
    }

    private static Color[] ApplyTerraTheme(Color[] c)
    {
        // Rich verdant basin: mossy greens, limestone cliffs, warm ochre trails, deep pine shadows.
        c[0] = new Color("#3B7A4A"); c[1] = new Color("#4E9158"); c[2] = new Color("#6BA865"); c[3] = new Color("#2B5C3A");
        c[4] = new Color("#6E6557"); c[5] = new Color("#857A69"); c[6] = new Color("#9E927E"); c[7] = new Color("#524B41");
        c[8] = new Color("#D4A95A"); c[9] = new Color("#E07E4A"); c[10] = new Color("#5CE1B8"); c[11] = new Color("#94C973");
        c[12] = new Color("#1B3624"); c[13] = new Color("#23422E"); c[14] = new Color("#2E523A"); c[15] = new Color("#122418");
        return c;
    }

    private static Color[] ApplyAstralTheme(Color[] c)
    {
        // Starlit indigo & pale teal plateaus, slate-silver spires, rose-gold & cyan celestial accents.
        c[0] = new Color("#2E3A66"); c[1] = new Color("#3D4E80"); c[2] = new Color("#51669E"); c[3] = new Color("#232C4F");
        c[4] = new Color("#58617A"); c[5] = new Color("#6F7A96"); c[6] = new Color("#8A96B5"); c[7] = new Color("#3F465C");
        c[8] = new Color("#F09CA5"); c[9] = new Color("#7EE8FA"); c[10] = new Color("#F5D78E"); c[11] = new Color("#B497FF");
        c[12] = new Color("#141933"); c[13] = new Color("#1C2345"); c[14] = new Color("#263059"); c[15] = new Color("#0D1024");
        return c;
    }

    private static Color[] ApplyVoidTheme(Color[] c)
    {
        // Deep violet-slate expanse (NOT flat red!): plum stone, cool indigo shadows, orchid/cyan accents.
        c[0] = new Color("#2D2542"); c[1] = new Color("#3B3154"); c[2] = new Color("#4D406B"); c[3] = new Color("#211B33");
        c[4] = new Color("#3A354D"); c[5] = new Color("#4A4461"); c[6] = new Color("#5F587A"); c[7] = new Color("#2B273A");
        c[8] = new Color("#9F7AEA"); c[9] = new Color("#4FD1E8"); c[10] = new Color("#E879F9"); c[11] = new Color("#6366F1");
        c[12] = new Color("#141021"); c[13] = new Color("#1C162E"); c[14] = new Color("#251D3D"); c[15] = new Color("#0C0917");
        return c;
    }

    public static string ResolveThemeTag(ZoneVisualContext ctx)
        => ResolveDominantTheme(ctx.AetherTags ?? Array.Empty<string>(), ctx.TraceryDescriptors ?? Array.Empty<string>());

    private static string ResolveDominantTheme(
        IReadOnlyCollection<string> aetherTags,
        IReadOnlyCollection<string> traceryDescriptors)
    {
        // Pass 1: honor explicit biome / flux identities first so GM modifier tags (e.g. ruin_rich, volatile)
        // never override the zone's primary biome palette.
        foreach (var raw in aetherTags)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string t = raw.ToLowerInvariant();

            if (t.Contains("home_tag") || t.Contains("terranova"))
                return "lush";
            if (t.Contains("lunar") || t.Contains("moon_tag"))
                return "lunar";
            if (t.Contains("solar") || t.Contains("sun_tag"))
                return "solar";
            if (t.Contains("terra_tag") || t.Contains("terraflux") || t == "terra")
                return "terra";
            if (t.Contains("astral_tag") || t.Contains("astralflux") || t == "astral")
                return "astral";
            if (t.Contains("void_tag") || t.Contains("voidflux") || t == "void")
                return "void";
        }

        // Pass 2: secondary narrative / Tracery theme keywords.
        foreach (var raw in aetherTags.Concat(traceryDescriptors))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string t = raw.ToLowerInvariant();

            if (t.Contains("volcan") || t.Contains("ignis") || t.Contains("magma") || t.Contains("scorch"))
                return "volcanic";
            if (t.Contains("frost") || t.Contains("glac") || t.Contains("snow") || t.Contains("tundra"))
                return "frost";
            if (t.Contains("desert") || t.Contains("dune") || t.Contains("arid") || t.Contains("mesa"))
                return "arid";
            if (t.Contains("aether") || t.Contains("crystal") || t.Contains("arcane"))
                return "aether";
            if (t.Contains("void"))
                return "void";
            if (t.Contains("astral"))
                return "astral";
            if (t.Contains("terra"))
                return "terra";
            if (t.Contains("ruin") || t.Contains("dungeon") || t.Contains("temple") || t.Contains("crypt"))
                return "ruin";
            if (t.Contains("defender") || t.Contains("arcade") || t.Contains("phosphor"))
                return "defender";
            if (t.Contains("lunar") || t.Contains("moon"))
                return "lunar";
            if (t.Contains("solar") || t.Contains("sun"))
                return "solar";
            if (t.Contains("fung") || t.Contains("spore") || t.Contains("mycel"))
                return "fungal";
            if (t.Contains("corrupt") || t.Contains("blight") || t.Contains("miasma"))
                return "corrupted";
            if (t.Contains("ocean") || t.Contains("abyss") || t.Contains("reef") || t.Contains("sea"))
                return "oceanic";
            if (t.Contains("copper") || t.Contains("bronze") || t.Contains("verdigris") || t.Contains("brass"))
                return "copper";
        }
        return "lush";
    }

    private static ImageTexture BuildTexture(Color[] colors)
    {
        // 4x4 RGBA8: the whole "texture" is a palette table. Four pixels of dignity.
        // Wrap in an ImageTexture so shaders can actually sample it — a raw Image
        // is just data with delusions of grandeur.
        var image = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8);
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                image.SetPixel(col, row, colors[row * 4 + col]);
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static Color[] BuildColors8x8(Color[] base16, StyleProfile profile, int seed, string themeTag)
    {
        var c64 = new Color[64];

        // Rows 0–3: cols 0–3 are identical to the 4x4 terrain contract; cols 4–7 are extended tonal variants.
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
                c64[row * 8 + col] = base16[row * 4 + col];

            for (int col = 0; col < 4; col++)
            {
                Color src = base16[row * 4 + col];
                c64[row * 8 + (4 + col)] = col < 2 ? src.Lightened(0.10f) : src.Darkened(0.12f);
            }
        }

        var rng = new RandomNumberGenerator { Seed = CartographerMath.CombineSeed64((ulong)(uint)seed, "lut8x8:" + themeTag) };
        float hueShift = rng.RandfRange(-0.04f, 0.04f);

        // Rows 4–5: Architecture (temple / ruin / castle stone, mortar, carved trims, highlights).
        Color stoneBase = themeTag switch
        {
            "volcanic" => new Color(0.28f, 0.23f, 0.24f),
            "frost"    => new Color(0.58f, 0.64f, 0.72f),
            "arid"     => new Color(0.68f, 0.56f, 0.40f),
            "aether"   => new Color(0.36f, 0.34f, 0.52f),
            "lunar"    => new Color(0.46f, 0.50f, 0.60f),
            "solar"    => new Color(0.66f, 0.50f, 0.32f),
            "terra"    => new Color(0.44f, 0.48f, 0.40f),
            "astral"   => new Color(0.34f, 0.38f, 0.58f),
            "void"     => new Color(0.28f, 0.24f, 0.38f),
            _          => new Color(0.50f, 0.49f, 0.46f)
        };
        Color trimBase = base16[2 * 4 + 1]; // Anchor architectural trim to zone accent row

        for (int col = 0; col < 8; col++)
        {
            float t = col / 7f;
            // Row 4: masonry gradient (deep mortar -> sunlit dressed stone)
            c64[4 * 8 + col] = stoneBase.Darkened(0.38f * (1f - t)).Lightened(0.28f * t);
            // Row 5: carved trim, moss/weathering, gilded/accent inlays
            c64[5 * 8 + col] = col < 4
                ? trimBase.Darkened(0.25f - col * 0.08f)
                : stoneBase.Lerp(trimBase, 0.25f + (col - 4) * 0.18f);
        }

        // Row 6: Character / StarShipAI hull bands (shadow, hull base, armor, trim, visor, accent, highlight, specular).
        Color hullAccent = profile == StyleProfile.SF2Anime ? new Color("#4FD1E8") : base16[2 * 4 + 0];
        Color hullBase = new Color(0.16f + hueShift, 0.22f, 0.34f);
        c64[6 * 8 + 0] = hullBase.Darkened(0.45f);
        c64[6 * 8 + 1] = hullBase;
        c64[6 * 8 + 2] = hullBase.Lightened(0.18f);
        c64[6 * 8 + 3] = hullBase.Lightened(0.36f);
        c64[6 * 8 + 4] = new Color("#101622");              // cockpit / visor dark
        c64[6 * 8 + 5] = hullAccent.Darkened(0.20f);
        c64[6 * 8 + 6] = hullAccent;                        // primary emissive strip
        c64[6 * 8 + 7] = hullAccent.Lightened(0.40f);       // specular rim

        // Row 7: 8-frame palette-cycling ramp (seamless sinusoidal energy loop anchored to zone accent).
        if (themeTag == "defender")
        {
            var obsidian = new Color("#0B0E17");
            var glass = new Color("#22364C");
            var accent = new Color("#3B7A8C");
            Color[] ramp = { obsidian, glass, accent, glass, obsidian, glass, accent, glass };
            for (int col = 0; col < 8; col++)
                c64[7 * 8 + col] = ramp[col];
        }
        else
        {
            Color cycleA = base16[2 * 4 + 2];
            Color cycleB = hullAccent;
            for (int col = 0; col < 8; col++)
            {
                float phase = (col / 8f) * Mathf.Tau;
                float wave = 0.5f + 0.5f * Mathf.Sin(phase);
                c64[7 * 8 + col] = cycleA.Lerp(cycleB, wave).Lightened(0.15f * Mathf.Cos(phase));
            }
        }

        return c64;
    }

    private static ImageTexture BuildTexture8x8(Color[] colors64)
    {
        var image = Image.CreateEmpty(8, 8, false, Image.Format.Rgba8);
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                image.SetPixel(col, row, colors64[row * 8 + col]);
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    // Row layout: [0]=grass cap, [1]=rock trim, [2]=accent, [3]=dark variant.
    // The shader samples by row/col, so this order is a contract, not a suggestion.
    private static Color[] ZeldaPalette(RandomNumberGenerator rng)
    {
        float hueShift = (float)(rng.RandfRange(-0.04f, 0.06f));
        return new Color[]
        {
            // Grass caps: lush greens with a subtle seed-driven hue shift.
            new Color(0.30f + hueShift, 0.58f, 0.24f),
            new Color(0.24f + hueShift, 0.50f, 0.20f),
            new Color(0.36f + hueShift, 0.64f, 0.28f),
            new Color(0.18f + hueShift, 0.42f, 0.16f),

            // Rock trims: warm earth/stone.
            new Color(0.55f, 0.47f, 0.38f),
            new Color(0.46f, 0.39f, 0.31f),
            new Color(0.62f, 0.54f, 0.44f),
            new Color(0.38f, 0.31f, 0.25f),

            // Accents: flowers / water hints.
            new Color(0.90f, 0.78f, 0.35f),
            new Color(0.45f, 0.60f, 0.80f),
            new Color(0.85f, 0.45f, 0.50f),
            new Color(0.75f, 0.72f, 0.60f),

            // Dark dither variants: shadows for SNES-style gradients.
            new Color(0.16f + hueShift, 0.30f, 0.14f),
            new Color(0.28f, 0.24f, 0.19f),
            new Color(0.50f, 0.42f, 0.30f),
            new Color(0.12f + hueShift, 0.22f, 0.10f),
        };
    }

    private static Color[] SF2AnimePalette(RandomNumberGenerator rng)
    {
        float hueShift = (float)(rng.RandfRange(-0.05f, 0.05f));
        return new Color[]
        {
            // Grass caps: painterly teal-green with soft selout.
            new Color(0.22f + hueShift, 0.62f, 0.48f),
            new Color(0.16f + hueShift, 0.53f, 0.41f),
            new Color(0.30f + hueShift, 0.70f, 0.55f),
            new Color(0.10f + hueShift, 0.43f, 0.33f),

            // Rock trims: metallic lavender/steel with rim-light gradient.
            new Color(0.52f, 0.46f, 0.62f),
            new Color(0.41f, 0.36f, 0.52f),
            new Color(0.62f, 0.57f, 0.72f),
            new Color(0.29f, 0.25f, 0.38f),

            // Accents: anime-girl costume pops (sakura pink, sky blue, gold).
            new Color(0.92f, 0.62f, 0.72f),
            new Color(0.55f, 0.75f, 0.92f),
            new Color(0.94f, 0.85f, 0.48f),
            new Color(0.38f, 0.35f, 0.46f),

            // Dark dither variants: mid-tone contrast for background depth.
            new Color(0.13f + hueShift, 0.38f, 0.30f),
            new Color(0.27f, 0.24f, 0.35f),
            new Color(0.42f, 0.38f, 0.52f),
            new Color(0.08f + hueShift, 0.28f, 0.21f),
        };
    }

    private static float[] ToLab(Color c)
    {
        // sRGB -> linear -> XYZ (D65) -> CIELAB. The long way around is the honest way:
        // straight RGB distance makes every palette look like a bruise.
        float r = SrgbToLinear(c.R);
        float g = SrgbToLinear(c.G);
        float b = SrgbToLinear(c.B);

        float x = (0.4124f * r + 0.3576f * g + 0.1805f * b) / 0.95047f;
        float y = (0.2126f * r + 0.7152f * g + 0.0722f * b);
        float z = (0.0193f * r + 0.1192f * g + 0.9505f * b) / 1.08883f;

        return new float[] { LabF(x), LabF(y), LabF(z) };
    }

    private static float SrgbToLinear(float v)
    {
        return v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
    }

    private static float LabF(float v)
    {
        return v > 0.008856f ? Mathf.Pow(v, 1f / 3f) : (7.787f * v + 16f / 116f);
    }
}
