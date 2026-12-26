using Godot;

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
    /// Simple 2D value noise / fbm approximation for terrain generation.
    /// Uses superposition of octaves with frequency doubling and amplitude halving.
    /// </summary>
    public static float Fbm2D(float x, float z, int seed)
    {
        var rng = new System.Random(seed);

        float value = 0f;
        float amplitude = 0.5f;
        float frequency = 1f;
        const int octaves = 6;

        for (int i = 0; i < octaves; i++)
        {
            // Simple hash-like function using sine superposition
            float noise = (float)(Mathf.Sin(x * frequency + rng.NextDouble() * Mathf.Pi * 2) *
                          Mathf.Cos(z * frequency + rng.NextDouble() * Mathf.Pi * 2));

            value += (float)(amplitude * noise);
            amplitude *= 0.5f;
            frequency *= 2f;
        }

        return value;
    }
}
