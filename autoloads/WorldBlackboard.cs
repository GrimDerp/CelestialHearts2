using Godot;
using System.Collections.Generic;

namespace CelestialHearts2.Autoloads;

/// <summary>
/// The shared story-flag store. Dialogue actions write here, Tracery branches
/// read from it to decide what's reachable, and {token} substitution pulls
/// values out of it for text. One dictionary is the whole world's memory of
/// what you've done so far, which keeps saves tiny and runs deterministic.
/// </summary>
public partial class WorldBlackboard : Node
{
	private static WorldBlackboard _instance;

	public static WorldBlackboard Instance =>
		_instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<WorldBlackboard>("WorldBlackboard");

	/// <summary>Story flags and token values. Keys are the contract: "oath_of_ash", "zone_visited:3".</summary>
	public Dictionary<string, string> Flags { get; } = new();

	public override void _Ready()
	{
		_instance = this;
		RegisterCapabilities();
	}

	private void RegisterCapabilities()
	{
		var bus = Constellation.Instance;
		if (bus == null) return;

		bus.RegisterHandler<string, string>(
			Constellation.TopicFlagGet,
			key => GetFlag(key),
			"Reads a story flag value from WorldBlackboard.",
			nameof(WorldBlackboard));

		bus.RegisterHandler<string, bool>(
			Constellation.TopicFlagHas,
			HasFlag,
			"Checks whether a story flag exists.",
			nameof(WorldBlackboard));

		bus.RegisterHandler<(string Key, string Value), bool>(
			Constellation.TopicFlagSet,
			req => { SetFlag(req.Key, req.Value); return true; },
			"Writes a story flag into WorldBlackboard.",
			nameof(WorldBlackboard));

		bus.RegisterHandler<Dictionary<string, string>>(
			Constellation.TopicFlagContext,
			AsContext,
			"Returns the full flag dictionary for Tracery context.",
			nameof(WorldBlackboard));
	}

	public void SetFlag(string key, string value)
	{
		Flags[key] = value;
	}

	public bool HasFlag(string key) => Flags.ContainsKey(key);

	public string GetFlag(string key, string fallback = "") =>
		Flags.TryGetValue(key, out var v) ? v : fallback;

	/// <summary>Feed the blackboard straight into Tracery as the token/flag context.</summary>
	public Dictionary<string, string> AsContext() => Flags;
}
