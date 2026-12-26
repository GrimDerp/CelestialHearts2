using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.Tracery;
using Godot;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Data packet populated by Tracery, AetherWeave, or Starlight/Constellation bus events.
/// Keeps SpitefulCartography decoupled from narrative and combat assemblies.
/// </summary>
public readonly record struct ZoneVisualContext(
    int Seed,
    string ZoneId,
    IReadOnlyCollection<string> AetherTags,
    IReadOnlyCollection<string> TraceryDescriptors
)
{
    public static ZoneVisualContext FromSeed(int seed, string zoneId = "") =>
        new(seed, zoneId, Array.Empty<string>(), Array.Empty<string>());

    /// <summary>
    /// Create a context from an existing ZoneDefinition.
    /// Extracts AetherTags and TraceryDescriptor for palette/terrain generation.
    /// </summary>
    public static ZoneVisualContext FromZone(ZoneDefinition zone) =>
        new(zone.Seed, zone.ZoneId, zone.AetherTags, new[] { zone.TraceryDescriptor });

    /// <summary>
    /// Derive a deterministic seed for palette generation using TracerySeedRegistry.
    /// </summary>
    public int PaletteSeed => TracerySeedRegistry.Derive(Seed, "palette:" + ZoneId);

    /// <summary>
    /// Derive a deterministic seed for terrain noise generation.
    /// </summary>
    public int TerrainSeed => TracerySeedRegistry.Derive(Seed, "terrain:" + ZoneId);
}