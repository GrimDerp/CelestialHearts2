using System;
using Godot;
using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Tracery;
using SpitefulCartography;

namespace CelestialHearts2.Systems.Zones;

public sealed record ZoneExitSpec(
	string ExitId,
	string Label,
	string BiomeKind,
	float AngleRad,
	float DistanceM,
	string? TargetZoneId = null,
	bool IsReturn = false);

/// <summary>
/// Represents a distinct spatial and narrative region in the game world.
/// Zones are treated as entities, meaning they can hold NarrativeTags.
/// </summary>
public sealed class Zone
{
    /// <summary>Unique identifier for this zone instance.</summary>
	public string Id { get; set; } = string.Empty;

	/// <summary>Deterministic forward exits leading out of this zone.</summary>
	public List<ZoneExitSpec> Exits { get; set; } = new();

	/// <summary>The primary name of the zone (e.g., "Lunar Highlands").</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>The Tracery-derived topic or description for this zone.</summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>The seed used to deterministically generate this zone's geometry/biomes.</summary>
	public int Seed { get; set; }

	/// <summary>The parent zone (for nested regions like "Inner Sanctum" within "Celestial Palace").</summary>
	public string? ParentId { get; set; }

	/// <summary>The current position of the zone in the world (initial value).</summary>
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }

	/// <summary>Reference to the AetherWeave tag associated with this zone.</summary>
	public NarrativeTag PrimaryTag { get; set; }

	/// <summary>Distance from the center/origin of the zone.</summary>
	public float Radius { get; set; }

	/// <summary>Processing priority for overlapping zones (higher = more important).</summary>
	public int Priority { get; set; } = 0;

	/// <summary>Narrative and biome tags that affect this zone's behavior.</summary>
	public List<string> Tags { get; set; } = new();

	/// <summary>Bounding box in world space for collision and spatial queries.</summary>
	public Aabb Bounds => new(new Vector3(X - Radius, Y - Radius, Z - Radius), new Vector3(2 * Radius, 2 * Radius, 2 * Radius));

	/// <summary>Derived seed for palette generation (defaults to Seed when set).</summary>
	public int DerivedPaletteSeed { get; set; }

	/// <summary>Derived seed for terrain generation (defaults to Seed + 1 when set).</summary>
	public int DerivedTerrainSeed { get; set; }

	/// <summary>2D bounding rectangle for legacy compatibility.</summary>
	public Rect2 BoundingRect => new(new Vector2(X - Radius, Z - Radius), new Vector2(2 * Radius, 2 * Radius));

	/// <summary>List of sites/features contained within this zone.</summary>
	public List<WorldFeatureSite> Sites { get; set; } = new();

	/// <summary>
	/// Create a new Zone.
	/// </summary>
	public Zone(string id, string name, int seed, float x = 0, float y = 0, float z = 0)
	{
		Id = id;
		Name = name;
		Seed = seed;
		DerivedPaletteSeed = seed;
		DerivedTerrainSeed = seed + 1;
		X = x;
		Y = y;
		Z = z;
	}

	/// <summary>
	/// Determines if this zone is the "starting" zone.
	/// </summary>
	public bool IsStartingZone => Id == "origin_planet";

	/// <summary>Determines if a world position is inside this zone with hysteresis for entry/exit transitions.</summary>
	/// <param name="worldPos">The world position to check.</param>
	/// <param name="wasActive">Whether the player was previously inside this zone. Use false for entry checks, true for exit checks.</param>
	/// <returns>True if the position is considered inside the zone with hysteresis margins.</returns>
	public bool ContainsWithHysteresis(Vector3 worldPos, bool wasActive)
	{
		var effectiveBounds = Bounds;

		// Apply hysteresis: entry (wasActive=false) gets tighter bounds, exit (wasActive=true) gets looser bounds.
		if (wasActive == false)
		{
			effectiveBounds.Grow(-2.5f);
		}
		else
		{
			effectiveBounds.Grow(2.5f);
		}

		// Guard against inversion: if any axis of effectiveBounds.Size is <= 0, fall back to Bounds.HasPoint.
		if (effectiveBounds.Size.X <= 0f || effectiveBounds.Size.Y <= 0f || effectiveBounds.Size.Z <= 0f)
		{
			return Bounds.HasPoint(worldPos);
		}

		return effectiveBounds.HasPoint(worldPos);
	}
}
