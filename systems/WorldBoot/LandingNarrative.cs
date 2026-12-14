using Godot;
using System.Collections.Generic;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.WorldBoot;

/// <summary>
/// Derives the run's storySeed from the world seed and resolves the
/// landing dialogue snippets that flavor the first zones.
/// </summary>
public static class LandingNarrative
{
	/// <summary>Deterministic per-run story seed. Goes through Tracery so the whole chain stays honest.</summary>
	public static int StorySeedFromWorld(int worldSeed) => TracerySeedRegistry.Derive(worldSeed, "story:landing");

	private static readonly string[][] SnippetPools = new[]
	{
		new[] { "The hull still hums from the fall.", "Dust settles in long silver lines.", "Something out there watched the impact." },
		new[] { "A ridge of basalt breaks the wind to the east.", "The ship's shadow pools cold on the rock.", "Faint aether traces shimmer in the scree." },
		new[] { "You can walk. The outcrop is yours, for now.", "The far nodes glow where the next zone waits.", "Board the ship when you are ready to leave." }
	};

	/// <summary>Resolve one line per slot from the story seed.</summary>
	public static List<string> ResolveLandingLines(int storySeed)
	{
		var pools = new StoryNode();
		foreach (var pool in SnippetPools)
		{
			var junction = new StoryNode();
			foreach (var line in pool)
			{
				var beat = new StoryNode { Text = line };
				junction.AddChild(beat);
			}
			pools.AddChild(junction);
		}

		return TracerySimulator.Resolve(pools, storySeed);
	}
}
