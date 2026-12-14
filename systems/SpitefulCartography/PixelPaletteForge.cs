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
        public Color[] Colors; // 16 colors
        public ImageTexture Texture;   // 4x4 RGBA8, ready to hand to a shader
    }

    private static readonly System.Collections.Generic.Dictionary<int, PaletteData> _cache = new();

    /// <summary>
    /// Get (or build) the palette for a zone, derived from the world seed via Tracery.
    /// </summary>
    public static PaletteData ForZone(int worldSeed, string zoneId)
    {
        int seed = TracerySeedRegistry.Derive(worldSeed, "palette:" + zoneId);
        return ForSeed(seed);
    }

    /// <summary>
    /// Get (or build) the palette for an already-derived seed.
    /// The cache is forever: a seed's palette never changes, so why re-roll?
    /// </summary>
    public static PaletteData ForSeed(int seed)
    {
        if (_cache.TryGetValue(seed, out var data))
            return data;

        // Odd/even split keeps both profiles reachable without a config file to babysit.
        var profile = (StyleProfile)((seed % 2 + 2) % 2);
        var colors = BuildColors(profile, seed);
        var texture = BuildTexture(colors);

        data = new PaletteData { Profile = profile, Seed = seed, Colors = colors, Texture = texture };
        _cache[seed] = data;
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

        return profile switch
        {
            StyleProfile.Zelda => ZeldaPalette(rng),
            _ => SF2AnimePalette(rng),
        };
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
