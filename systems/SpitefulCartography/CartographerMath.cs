using Godot;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Vector helpers for terrain streaming math. Godot's C# API has no Unity-style
/// statics (Vector2.Distance, .XZ), so the cartography systems keep them here.
/// </summary>
public static class CartographerMath
{
    /// <summary>
    /// Project a 3D position onto the ground plane as a 2D vector.
    /// </summary>
    public static Vector2 XZ(this Vector3 v) => new(v.X, v.Z);
}
