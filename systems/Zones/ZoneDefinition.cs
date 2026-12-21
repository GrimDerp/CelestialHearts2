using Godot;
using System.Collections.Generic;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.SpitefulCartography;

public enum ZoneSpaceMode
{
    SeamlessVolume,
    PocketScene
}

public enum ZoneScaleTier
{
    MicroLandmark, // 32x32x32
    StandardBiome, // 256x128x256
    MacroRegion    // 1024x256x1024
}

public sealed record ZoneDefinition(
    string ZoneId,
    ZoneSpaceMode SpaceMode,
    ZoneScaleTier ScaleTier,
    Aabb Bounds,
    string? ScenePath,
    int Priority,
    IReadOnlySet<string> AetherTags,
    string TraceryDescriptor,
    int Seed
)
{
    /// <summary>
    /// Derive a deterministic seed for palette/terrain generation using the zone's world seed and ID.
    /// This keeps terrain, dialogue, and quest seeds in lockstep even if local re-rolls occur.
    /// </summary>
    public int DerivedPaletteSeed => TracerySeedRegistry.Derive(Seed, "palette:" + ZoneId);

    /// <summary>
    /// Derive a deterministic seed for terrain noise generation.
    /// Hills and hues are born from one seed so the zone always looks like it sounds.
    /// </summary>
    public int DerivedTerrainSeed => TracerySeedRegistry.Derive(Seed, "terrain:" + ZoneId);

    // Shrink Aabb slightly when checking entry; expand slightly when checking exit
    public bool ContainsWithHysteresis(Vector3 point, bool isCurrentlyActive, float bufferMeters = 2.5f)
    {
        float delta = isCurrentlyActive ? bufferMeters : -bufferMeters;
        // Guard against negative sizes on tiny micro-landmarks
        Vector3 halfSize = Bounds.Size * 0.5f;
        Vector3 safeDelta = new(
            Mathf.Max(delta, -halfSize.X + 0.5f),
            Mathf.Max(delta, -halfSize.Y + 0.5f),
            Mathf.Max(delta, -halfSize.Z + 0.5f)
        );

        Aabb padded = Bounds.Grow(safeDelta.X); // Or build custom min/max if non-uniform
        Vector3 min = Bounds.Position - safeDelta;
        Vector3 max = Bounds.End + safeDelta;
        return point.X >= min.X && point.X <= max.X
            && point.Y >= min.Y && point.Y <= max.Y
            && point.Z >= min.Z && point.Z <= max.Z;
    }
}