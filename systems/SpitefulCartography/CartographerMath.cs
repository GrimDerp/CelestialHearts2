using Godot;
using System.Collections.Concurrent;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Vector helpers for terrain streaming math. Godot's C# API has no Unity-style
/// statics (Vector2.Distance, .XZ), so the cartography systems keep them here.
/// </summary>
public static class CartographerMath
{
    /// <summary>
    /// Project a 3D position onto the ground plane as a 2D vector. hopefully there's already a groud plane I suppose...
    /// </summary>
    public static Vector2 XZ(this Vector3 v) => new(v.X, v.Z);

    /// <summary>
    /// Deterministic 64-bit SplitMix64 mixer (stable across process restarts).
    /// Replaces non-deterministic HashCode.Combine / GetHashCode calls in procedural gen.
    /// </summary>
    public static ulong SplitMix64(ulong seed)
    {
        unchecked
        {
            ulong z = seed + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    /// <summary>
    /// Deterministic 64-bit FNV-1a string hash for stable zoneId / key hashing across restarts.
    /// </summary>
    public static ulong Fnv1a64(string value)
    {
        const ulong offsetBasis = 14695981039346656037UL;
        const ulong prime = 1099511628211UL;

        unchecked
        {
            ulong hash = offsetBasis;
            if (value != null)
            {
                for (int i = 0; i < value.Length; i++)
                {
                    hash ^= value[i];
                    hash *= prime;
                }
            }
            return hash;
        }
    }

    /// <summary>
    /// Deterministically combines a 64-bit base seed with a zoneId string via FNV-1a + SplitMix64.
    /// </summary>
    public static ulong CombineSeed64(ulong seed, string zoneId) =>
        SplitMix64(seed ^ SplitMix64(Fnv1a64(zoneId)));

    /// <summary>
    /// Deterministically combines an int seed with a zoneId string into a positive 31-bit int seed.
    /// </summary>
    public static int CombineSeedInt(int seed, string zoneId) =>
        (int)(CombineSeed64((ulong)(uint)seed, zoneId) & 0x7FFFFFFFUL);

    private sealed class NoiseRig
    {
        public readonly FastNoiseLite BaseNoise;
        public readonly FastNoiseLite PlateauMask;
        public readonly FastNoiseLite TerraceMod;
        public readonly FastNoiseLite ContinentRidge;

        public NoiseRig(int seed)
        {
            BaseNoise = new FastNoiseLite
            {
                Seed = seed,
                NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth,
                FractalType = FastNoiseLite.FractalTypeEnum.Fbm,
                FractalOctaves = 5,
                FractalLacunarity = 2.0f,
                FractalGain = 0.5f,
                Frequency = 0.5f
            };

            // Low-frequency mask selects rolling hills vs Zelda-style flat plateaus & cliffs.
            PlateauMask = new FastNoiseLite
            {
                Seed = CombineSeedInt(seed, "plateau_mask"),
                NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth,
                FractalType = FastNoiseLite.FractalTypeEnum.None,
                Frequency = 0.16f
            };

            // Cellular modulation varies terrace step crispness across regions.
            TerraceMod = new FastNoiseLite
            {
                Seed = CombineSeedInt(seed, "terrace_mod"),
                NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular,
                FractalType = FastNoiseLite.FractalTypeEnum.None,
                CellularReturnType = FastNoiseLite.CellularReturnTypeEnum.Distance2Div,
                Frequency = 0.35f
            };

            // Low-frequency continental/ridge mask separates gentle flatlands from towering mountains/cliffs.
            ContinentRidge = new FastNoiseLite
            {
                Seed = CombineSeedInt(seed, "continent_ridge"),
                NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth,
                FractalType = FastNoiseLite.FractalTypeEnum.Ridged,
                FractalOctaves = 3,
                Frequency = 0.08f
            };
        }
    }

    private static readonly ConcurrentDictionary<int, NoiseRig> NoiseCache = new();

    private static NoiseRig GetOrCreateNoiseRig(int seed) =>
        NoiseCache.GetOrAdd(seed, s => new NoiseRig(s));

    /// <summary>
    /// Clears cached FastNoiseLite rigs (e.g. during teardown or memory resets).
    /// </summary>
    public static void ClearNoiseCache() => NoiseCache.Clear();

    /// <summary>
    /// Allocation-free 2D FBM height sampler backed by cached FastNoiseLite rigs
    /// with a low-frequency plateau mask that blends smooth rolling terrain into
    /// biome-modulated stepped terracing (Zelda-style cliffs and flatlands).
    /// Output remains in approximately [-1, 1] to preserve existing height scales.
    /// </summary>
    public static float Fbm2D(float x, float z, int seed)
    {
        NoiseRig rig = GetOrCreateNoiseRig(seed);

        float baseVal = rig.BaseNoise.GetNoise2D(x, z);          // [-1, 1]
        float h01 = Mathf.Clamp((baseVal + 1f) * 0.5f, 0f, 1f);  // [0, 1]

        // Low-frequency plateau mask: 0 = smooth rolling hills, 1 = terraced plateaus/cliffs.
        float maskRaw = (rig.PlateauMask.GetNoise2D(x, z) + 1f) * 0.5f;
        float plateauBlend = Mathf.SmoothStep(0.32f, 0.72f, maskRaw);

        // Mild cellular modulation shifts step density/strength per region so cliffs feel organic.
        float modRaw = Mathf.Clamp((rig.TerraceMod.GetNoise2D(x, z) + 1f) * 0.5f, 0f, 1f);
        float steps = Mathf.Lerp(5.0f, 9.0f, modRaw);
        float terraced01 = Mathf.Floor(h01 * steps) / steps;

        float blended01 = Mathf.Lerp(h01, terraced01, plateauBlend * 0.75f);
        return blended01 * 2f - 1f;
    }

    /// <summary>
    /// Low-frequency continental/ridge mask in [0, 1].
    /// 0 = gentle flatlands, 1 = mountain/cliff regions (55m–85m relief).
    /// </summary>
    public static float SampleContinentalMask(float x, float z, int seed)
    {
        NoiseRig rig = GetOrCreateNoiseRig(seed);
        float raw = Mathf.Clamp((rig.ContinentRidge.GetNoise2D(x, z) + 1f) * 0.5f, 0f, 1f);
        return Mathf.SmoothStep(0.35f, 0.85f, raw);
    }
}
