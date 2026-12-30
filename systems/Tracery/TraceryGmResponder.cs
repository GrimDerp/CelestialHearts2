using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.Tracery;
using SkeletonGreen.Core.Commands;

namespace CelestialHearts2.Systems.Tracery;

/// <summary>
/// Default offline GM response source powered by TracerySimulator + TracerySeedRegistry.
/// Produces bounded IGmCommand arrays so GmBrain executes structured allowlisted actions
/// identical to what a future LLM agent will submit via IResonanceBridge.
/// Pure C#: zero Godot types, zero network calls.
/// </summary>
public static class TraceryGmResponder
{
	private static readonly Dictionary<string, StoryNode> BarkTrees = BuildTrees();

	public static IReadOnlyList<IGmCommand> Respond(
		int worldSeed,
		long tick,
		string eventKey,
		string fallbackLine,
		Dictionary<string, string>? blackboard = null,
		float patienceDelta = 0f,
		double tagCooldownSeconds = 8.0,
		bool ignoreCooldown = false)
	{
		string safeKey = string.IsNullOrWhiteSpace(eventKey) ? "general" : eventKey;
		int seed = TracerySeedRegistry.Derive(worldSeed, $"gm:{safeKey}:{tick}");
		string line = ResolveLine(safeKey, seed, blackboard, fallbackLine);
		string cmdPrefix = $"tracery:{safeKey}:{tick}";

		var cmds = new List<IGmCommand>(3)
		{
			new AnnounceBarkCommand(
				CommandId: $"{cmdPrefix}:bark",
				IdempotencyKey: $"{cmdPrefix}:bark",
				IssuedAtTick: tick,
				Rationale: $"Offline Tracery response for '{safeKey}'",
				Tag: safeKey,
				Line: line,
				TagCooldownSeconds: tagCooldownSeconds,
				IgnoreCooldown: ignoreCooldown)
		};

		if (MathF.Abs(patienceDelta) > 0.0001f)
		{
			cmds.Add(new ShiftMoodCommand(
				CommandId: $"{cmdPrefix}:mood",
				IdempotencyKey: $"{cmdPrefix}:mood",
				IssuedAtTick: tick,
				Rationale: $"Mood shift for '{safeKey}'",
				PatienceDelta: patienceDelta));

			cmds.Add(new TriggerMoodCueCommand(
				CommandId: $"{cmdPrefix}:cue",
				IdempotencyKey: $"{cmdPrefix}:cue",
				IssuedAtTick: tick,
				Rationale: $"Subtle cue for '{safeKey}'",
				CueId: patienceDelta < 0f ? "pulse_amber" : "pulse_calm",
				Intensity: Math.Clamp(MathF.Abs(patienceDelta) * 2.5f, 0.15f, 0.85f)));
		}

		return cmds;
	}

	private static string ResolveLine(
		string eventKey,
		int seed,
		Dictionary<string, string>? blackboard,
		string fallbackLine)
	{
		StoryNode? root = null;
		if (eventKey.Contains("Blocked", StringComparison.OrdinalIgnoreCase))
			root = BarkTrees["terrain_blocked"];
		else if (eventKey.StartsWith("terrain.telegraph.", StringComparison.OrdinalIgnoreCase))
			root = BarkTrees["terrain_hazard"];
		else if (eventKey.StartsWith("zone.", StringComparison.OrdinalIgnoreCase))
			root = BarkTrees["zone_entered"];
		else if (eventKey == "gm_interact")
			root = BarkTrees["interact"];
		else if (eventKey == "ship_swapped")
			root = BarkTrees["ship_swapped"];

		if (root == null)
			return fallbackLine;

		var copy = blackboard != null ? new Dictionary<string, string>(blackboard) : new Dictionary<string, string>();
		var lines = TracerySimulator.Resolve(root, seed, copy);
		return lines.Count > 0 && !string.IsNullOrWhiteSpace(lines[0]) ? lines[0] : fallbackLine;
	}

	private static Dictionary<string, StoryNode> BuildTrees()
	{
		var blocked = new StoryNode();
		blocked.AddChild(StoryNode.FromText("That anchor's warded—save your shot."));
		blocked.AddChild(StoryNode.FromText("No dent there. Some structures remember who built them."));
		blocked.AddChild(StoryNode.FromText("Protected bedrock. Try a softer angle."));

		var hazard = new StoryNode();
		hazard.AddChild(StoryNode.FromText("Watch your footing. That ground just shifted."));
		hazard.AddChild(StoryNode.FromText("Careful—the crust there is restless."));
		hazard.AddChild(StoryNode.FromText("Steady now. That seam is awake."));

		var zone = new StoryNode();
		zone.AddChild(StoryNode.FromText("Entering {zone_id}. Keep your bearings."));
		zone.AddChild(StoryNode.FromText("Horizon shift: {zone_id} logged."));

		var interact = new StoryNode();
		interact.AddChild(StoryNode.FromText("Still here. The ridge to the east has been asking about you."));
		interact.AddChild(StoryNode.FromText("Signal steady. Mind the loose ledges out there."));
		interact.AddChild(StoryNode.FromText("Everything on the board is quiet—for now."));

		var shipSwap = new StoryNode();
		shipSwap.AddChild(StoryNode.FromText("Bold paint choice, Admiral. That keel definitely wasn't rated for atmospheric vanity."));
		shipSwap.AddChild(StoryNode.FromText("Another chassis? The dockhands are going to start charging rent per bolt."));
		shipSwap.AddChild(StoryNode.FromText("Hull swap logged. Same pilot, shinier silhouette."));

		return new Dictionary<string, StoryNode>
		{
			["terrain_blocked"] = blocked,
			["terrain_hazard"] = hazard,
			["zone_entered"] = zone,
			["interact"] = interact,
			["ship_swapped"] = shipSwap
		};
	}
}
