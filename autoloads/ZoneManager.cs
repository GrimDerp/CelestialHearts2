using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Tracery;
using CelestialHearts2.Systems.Audio;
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

	/// <summary>Current active zone.</summary>
	public Zone CurrentZone { get; private set; }

	/// <summary>Semantic signals for external systems.</summary>
	[Signal] public delegate void ActiveZoneChangedEventHandler(
		string zoneId,
		string traceryDescriptor,
		Godot.Collections.Array<string> effectiveTags,
		int seed
	);

	[Export] public NodePath StarlightBusPath { get; set; } = "/root/StarLight";
	[Export] public NodePath DungeonRoomManagerPath { get; set; } = "/root/Main/DungeonRoomManager";

	/// <summary>The collection of all realized zones in the current journey.</summary>
	public IReadOnlyList<Zone> AllZones => _allZones;

	/// <summary>The master seed for the entire world's generation.</summary>
	public int WorldSeed { get; set; } = 12345;

	/// <summary>Reference to the AetherWeave Registry.</summary>
	public static AetherWeaveRegistry AetherWeave { get; set; }

	/// <summary>Active zones that overlap with player position.</summary>
	private readonly HashSet<Zone> _activeOverlaps = new();

	/// <summary>Manages the generation and navigation of game zones.
	/// Handles the deterministic creation of the world via Tracery storyGrowth patterns.
	/// </summary>
	public override void _Ready()
	{
		_instance = this;
		AetherWeave = new AetherWeaveRegistry();
		AetherWeave.InitializeCoreFluxTags();

		// Define the starting planet zone
		CurrentZone = GetStartingPlanetZone();
		_allZones.Add(CurrentZone);
		_activeOverlaps.Add(CurrentZone);

		RegisterCapabilities();
		CallDeferred(nameof(ValidateBusWiringAndBroadcastInitial));
	}

	private void ValidateBusWiringAndBroadcastInitial()
	{
		var bus = GetNodeOrNull(StarlightBusPath) ?? StarLight.Instance;
		if (bus == null)
		{
			GD.PushWarning($"ZoneManager: StarLight bus not found at '{StarlightBusPath}' — zone.changed events will not broadcast.");
		}
		else if (!bus.HasMethod(nameof(StarLight.PublishZoneChanged)))
		{
			GD.PushWarning($"ZoneManager: Bus at '{bus.GetPath()}' is missing method '{nameof(StarLight.PublishZoneChanged)}'.");
		}

		var dungeonManager = GetNodeOrNull(DungeonRoomManagerPath);
		if (dungeonManager == null)
		{
			GD.PushWarning($"ZoneManager: DungeonRoomManager not found at '{DungeonRoomManagerPath}' (expected until dungeon scene loads).");
		}
		else
		{
			if (!dungeonManager.HasMethod("ActivateDungeonZone"))
				GD.PushWarning($"ZoneManager: DungeonRoomManager at '{dungeonManager.GetPath()}' is missing method 'ActivateDungeonZone'.");
			if (!dungeonManager.HasMethod("DeactivateDungeonZone"))
				GD.PushWarning($"ZoneManager: DungeonRoomManager at '{dungeonManager.GetPath()}' is missing method 'DeactivateDungeonZone'.");
		}

		// Force initial broadcast so subscribers (e.g. PainterAdeptRydia / ZoneVisualRegistry) initialize immediately.
		if (CurrentZone != null)
			OnActiveZoneChanged(CurrentZone);
	}

	private void RegisterCapabilities()
	{
		var bus = Constellation.Instance;
		if (bus == null) return;

		bus.RegisterHandler<Zone>(
			Constellation.TopicZoneCurrent,
			() => CurrentZone,
			"Returns the currently active Zone.",
			nameof(ZoneManager));

		bus.RegisterHandler<string, Zone>(
			Constellation.TopicZoneFind,
			id => _allZones.FirstOrDefault(z => z.Id == id),
			"Finds a realized Zone by id.",
			nameof(ZoneManager));

		bus.RegisterHandler<IReadOnlyList<Zone>>(
			Constellation.TopicZoneList,
			() => _allZones,
			"Returns all realized Zones.",
			nameof(ZoneManager));
	}

	/// <summary>Updates player position and recalculates active zone overlaps.</summary>
	public void UpdatePlayerPosition(Vector3 worldPos)
	{
		bool overlapsChanged = false;

		foreach (var zone in _allZones)
		{
			bool wasActive = _activeOverlaps.Contains(zone);
			bool isNowActive = zone.ContainsWithHysteresis(worldPos, wasActive);

			if (isNowActive && !wasActive)
			{
				_activeOverlaps.Add(zone);
			}
			else if (!isNowActive && wasActive)
			{
				_activeOverlaps.Remove(zone);
			}

			if (isNowActive != wasActive)
			{
				overlapsChanged = true;
			}
		}

		if (overlapsChanged)
		{
			Zone? nextPrimary = _activeOverlaps.OrderByDescending(z => z.Priority).FirstOrDefault();
			if (nextPrimary != null && nextPrimary != CurrentZone)
			{
				CurrentZone = nextPrimary;
				OnActiveZoneChanged(CurrentZone);
			}
		}
	}

	/// <summary>Resolves and emits the active zone change with merged tags.</summary>
	public void OnActiveZoneChanged(Zone? newZone)
	{
		if (newZone == null) return;

		// Merge tags from all active zones (always include newZone itself).
		var mergedTags = new HashSet<string>();
		foreach (var zone in _activeOverlaps)
		{
			foreach (var tag in zone.Tags)
				mergedTags.Add(tag);
			if (zone.PrimaryTag != null)
				mergedTags.Add(zone.PrimaryTag.TagId);
		}
		foreach (var tag in newZone.Tags)
			mergedTags.Add(tag);
		if (newZone.PrimaryTag != null)
			mergedTags.Add(newZone.PrimaryTag.TagId);
		var tagArray = new Godot.Collections.Array<string>();
		foreach (var tag in mergedTags)
		{
			tagArray.Add(tag);
		}

		// 1. Emit Godot [Signal] for direct node subscribers
		EmitSignal(
			SignalName.ActiveZoneChanged,
			newZone.Id,
			newZone.Description,
			tagArray,
			newZone.Seed
		);

		// 2. Publish to Starlight/Constellation Bus (updates ZoneVisualRegistry, PainterAdeptRydia & CelestialMusicConductor)
		var bus = GetNodeOrNull<StarLight>(StarlightBusPath);
		if (bus != null)
		{
			if (bus.HasMethod("PublishZoneChanged"))
				bus.Call("PublishZoneChanged", newZone.Id, tagArray, newZone.Description, newZone.Seed);
			bus.Publish(
				"zone.narrative_updated",
				new ZoneNarrativeEvent(newZone.DerivedPaletteSeed, mergedTags.ToList(), newZone.Description ?? string.Empty));
		}

		// 3. Notify DungeonRoomManager when entering or leaving a "dungeon" tagged zone
		var dungeonManager = GetNodeOrNull(DungeonRoomManagerPath);
		if (dungeonManager != null)
		{
			bool isDungeon = tagArray.Contains("dungeon");
			if (isDungeon && dungeonManager.HasMethod("ActivateDungeonZone"))
			{
				dungeonManager.Call("ActivateDungeonZone", newZone.Id, tagArray, newZone.Seed);
			}
			else if (!isDungeon && dungeonManager.HasMethod("DeactivateDungeonZone"))
			{
				dungeonManager.Call("DeactivateDungeonZone");
			}
		}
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
			Radius = 250f,
			PrimaryTag = new NarrativeTag(
				"home_tag", "The Origin", "The cradle of existence.", "TerraNova", "terranova")
		};
	}

	private static readonly string[] BiomeKinds = { "lunar", "solar", "void", "terra", "astral" };

	/// <summary>
	/// Deterministically populates 3–6 well-spaced forward exits on a zone from its DerivedTerrainSeed.
	/// </summary>
	public void EnsureZoneExits(Zone zone)
	{
		if (zone == null || zone.Exits.Count > 0)
			return;

		int s = Math.Abs(zone.DerivedTerrainSeed ^ (zone.Seed * 17));
		int count = 3 + (Math.Abs(zone.Seed) % 4); // 3..6 forward exits (min 1 guaranteed)
		float baseAngle = (s % 360) * Mathf.Pi / 180.0f;
		float stepAngle = Mathf.Tau / count;

		for (int i = 0; i < count; i++)
		{
			int h = Math.Abs(TracerySeedRegistry.Derive(zone.DerivedTerrainSeed, $"exit:{zone.Id}:{i}"));
			float jitter = ((h % 100) / 100f - 0.5f) * (stepAngle * 0.35f);
			float angle = baseAngle + i * stepAngle + jitter;
			float dist = 95f + (h % 41); // 95m..135m
			string biome = BiomeKinds[(h >> 4) % BiomeKinds.Length];
			string label = $"{char.ToUpperInvariant(biome[0])}{biome.Substring(1)} Gate {i + 1}";
			zone.Exits.Add(new ZoneExitSpec(
				ExitId: $"{zone.Id}_exit_{i}",
				Label: label,
				BiomeKind: biome,
				AngleRad: angle,
				DistanceM: dist));
		}
	}

	/// <summary>
	/// Resolves an existing linked target Zone for an exit or creates and links a new one.
	/// Guarantees revisiting the same exit returns to the same destination Zone.
	/// </summary>
	public Zone ResolveOrCreateExitTarget(Zone fromZone, ZoneExitSpec exit, List<string>? derivedTags = null)
	{
		if (!string.IsNullOrEmpty(exit.TargetZoneId))
		{
			var existing = _allZones.FirstOrDefault(z => z.Id == exit.TargetZoneId);
			if (existing != null)
			{
				CurrentZone = existing;
				return existing;
			}
		}

		float dx = Mathf.Cos(exit.AngleRad) * exit.DistanceM;
		float dz = Mathf.Sin(exit.AngleRad) * exit.DistanceM;
		string kind = string.IsNullOrWhiteSpace(exit.BiomeKind) ? "astral" : exit.BiomeKind;
		var nextZone = GenerateNextZone(kind, dx, 0f, dz);
		if (derivedTags != null && derivedTags.Count > 0)
		{
			nextZone.Description = $"{nextZone.Description} [{string.Join(", ", derivedTags)}]";
			foreach (var t in derivedTags)
				if (!nextZone.Tags.Contains(t))
					nextZone.Tags.Add(t);
		}
		EnsureZoneExits(nextZone);

		int idx = fromZone.Exits.FindIndex(e => e.ExitId == exit.ExitId);
		if (idx >= 0)
			fromZone.Exits[idx] = exit with { TargetZoneId = nextZone.Id };

		return nextZone;
	}

	/// <summary>
	/// Generates a new zone based on the current position and Tracery-driven growth.
	/// </summary>
	public Zone GenerateNextZone(string kind, float directionX, float directionY, float directionZ)
	{
		int newSeed = TracerySeedRegistry.Derive(WorldSeed, "zone:" + _allZones.Count);
		string normKind = string.IsNullOrWhiteSpace(kind) ? "astral" : kind.Trim().ToLowerInvariant();
		string prettyKind = $"{char.ToUpperInvariant(normKind[0])}{normKind.Substring(1)}";
		var newZone = new Zone(
			$"zone_{_allZones.Count}",
			$"{prettyKind} Sector {_allZones.Count}",
			newSeed,
			CurrentZone.X + directionX,
			CurrentZone.Y + directionY,
			CurrentZone.Z + directionZ
		);

		switch (normKind)
		{
			case "lunar":
				newZone.PrimaryTag = new NarrativeTag("moon_tag", "Lunar Reach", "A moon-lit expanse.", "LunarFlux", "lunar");
				break;
			case "solar":
				newZone.PrimaryTag = new NarrativeTag("sun_tag", "Solar Crest", "Bathed in eternal light.", "SolarFlux", "solar");
				break;
			case "terra":
				newZone.PrimaryTag = new NarrativeTag("terra_tag", "Verdant Basin", "Wild stone and deep root networks.", "TerraFlux", "terra");
				break;
			case "astral":
				newZone.PrimaryTag = new NarrativeTag("astral_tag", "Astral Spire", "Starlit currents drift between monoliths.", "AstralFlux", "astral");
				break;
			default:
				newZone.PrimaryTag = new NarrativeTag("void_tag", "Void Reach", "The great expanse.", "VoidFlux", "void");
				break;
		}

		EnsureZoneExits(newZone);
		_allZones.Add(newZone);
		CurrentZone = newZone;
		return newZone;
	}
}
