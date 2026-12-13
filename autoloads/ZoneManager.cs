using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Tracery;
using CelestialHearts2.Systems.Zones;

namespace CelestialHearts2.Autoloads;

/// <summary>
/// Manages the generation and navigation of game zones.
/// Handles the deterministic creation of the world via Tracery storyGrowth patterns.
/// </summary>
public partial class ZoneManager : Node3D
{
	private static ZoneManager _instance;

	public static ZoneManager Instance => _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<ZoneManager>("ZoneManager");

	private readonly List<Zone> _allZones = new();

	/// <summary>The current active zone.</summary>
	public Zone CurrentZone { get; set; }

	/// <summary>The collection of all realized zones in the current journey.</summary>
	public IReadOnlyList<Zone> AllZones => _allZones;

	/// <summary>The master seed for the entire world's generation.</summary>
	public int WorldSeed { get; set; } = 12345;

	/// <summary>Reference to the AetherWeave Registry.</summary>
	public static AetherWeaveRegistry AetherWeave { get; set; }

	/// <summary>
	/// Initializes the ZoneManager.
	/// </summary>
	public override void _Ready()
	{
		AetherWeave = new AetherWeaveRegistry();
		AetherWeave.InitializeCoreFluxTags();
		
		// Define the starting planet zone
		CurrentZone = GetStartingPlanetZone();
		_allZones.Add(CurrentZone);
	}

	/// <summary>
	/// Retrieves the primary starting zone of the game.
	/// </summary>
	public Zone GetStartingPlanetZone()
	{
		// Same Derive chain as GenerateNextZone — origin is just zone 0 with a better name.
		int seed = TracerySeedRegistry.Derive(WorldSeed, "zone:origin_planet");
		return new Zone("origin_planet", "Home World", seed, 0, 0, 0)
		{
			PrimaryTag = new NarrativeTag(
				"home_tag", "The Origin", "The cradle of existence.", "TerraNova", "terranova")
		};
	}

	/// <summary>
	/// Generates a new zone based on the current position and Tracery-driven growth.
	/// </summary>
	public Zone GenerateNextZone(string kind, float directionX, float directionY, float directionZ)
	{
		// Simplified logic: In full implementation, this would use Tracery storyGrowth 
		// to determine the next zone's name and unique properties.
		// Derive the next zone's seed from Tracery — stable and well-spread, no modulo roulette.
		int newSeed = TracerySeedRegistry.Derive(WorldSeed, "zone:" + _allZones.Count);
		var newZone = new Zone(
			$"zone_{_allZones.Count}", 
			$"New {kind} Region", 
			newSeed, 
			CurrentZone.X + directionX, 
			CurrentZone.Y + directionY, 
			CurrentZone.Z + directionZ
		);

		// Apply a specific Flux ability based on kind
		switch (kind.ToLower())
		{
			case "lunar": newZone.PrimaryTag = new NarrativeTag("moon_tag", "Lunar Reach", "A moon-lit expanse.", "LunarFlux", "lunar"); break;
			case "solar": newZone.PrimaryTag = new NarrativeTag("sun_tag", "Solar Crest", "Bathed in eternal light.", "SolarFlux", "solar"); break;
			default: newZone.PrimaryTag = new NarrativeTag("void_tag", "Void Reach", "The great expanse.", "VoidFlux", "void"); break;
		}

		_allZones.Add(newZone);
		CurrentZone = newZone;
		return newZone;
	}
}
