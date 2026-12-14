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
