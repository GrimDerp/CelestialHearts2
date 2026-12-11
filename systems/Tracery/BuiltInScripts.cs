namespace CelestialHearts2.Systems.Tracery;

/// <summary>
/// Built-in Tracery scripts, shaped like the adventure-text.md grammar:
/// each "production" is a slot of weighted alternatives, and a run picks one
/// alternative per slot in order. Slots are compiled into a grid of beats so
/// the plain tree walker can resolve them.
/// </summary>
public static class BuiltInScripts
{
	/// <summary>Loading-screen intro lines (star/constellation/pigeon-post register).</summary>
	public static StoryNode LoadingIntro()
	{
		var pools = new[]
		{
			new[] { "Warming up the stars...", "Spooling the constellations.", "Greasing the pigeon post.", "Charting the drift of comets." },
			new[] { "Polishing the night sky.", "Tuning the aurora strings.", "Lacing the meteor silk.", "Counting the quiet orbits." },
			new[] { "Almost there, traveler.", "Hold fast to the light.", "The horizon is listening." }
		};

		return BuildGrid(pools);
	}

	private static StoryNode BuildGrid(string[][] pools, int level = 0)
	{
		var junction = new StoryNode();
		if (level >= pools.Length)
			return junction;

		foreach (var line in pools[level])
		{
			var beat = new StoryNode { Text = line };
			beat.Children.Add(BuildGrid(pools, level + 1));
			junction.AddChild(beat);
		}

		return junction;
	}
}
