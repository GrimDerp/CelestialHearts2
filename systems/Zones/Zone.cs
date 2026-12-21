using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Tracery;

using Godot;
using SpitefulCartography;
using CelestialHearts2.Systems.SpitefulCartography;

namespace CelestialHearts2.Systems.Zones;

/// <summary>
/// Represents a distinct spatial and narrative region in the game world.
/// Zones are treated as entities, meaning they can hold NarrativeTags.
/// </summary>
public sealed class Zone
{
	/// <summary>Unique identifier for this zone instance.</summary>
	public string Id { get; set; } = string.Empty;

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

	/// <summary>Bounding rectangle in world space for collision and spatial queries.</summary>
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
		X = x;
		Y = y;
		Z = z;
	}

	/// <summary>
	/// Determines if this zone is the "starting" zone.
	/// </summary>
	public bool IsStartingZone => Id == "origin_planet";
}
