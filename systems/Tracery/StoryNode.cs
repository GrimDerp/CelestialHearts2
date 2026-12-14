using System.Collections.Generic;

namespace CelestialHearts2.Systems.Tracery;

/// <summary>
/// A single node in a Tracery branching storyline.
/// Pure C# by design: no Godot types, so the whole library is unit-testable in isolation (M2).
/// </summary>
public sealed class StoryNode
{
	/// <summary>Text this beat contributes when visited. Empty for pure junction nodes.</summary>
	public string Text { get; set; } = "";

	/// <summary>
	/// Child beats. Exactly one child means a linear continuation;
	/// two or more children are branches the simulator picks between (by weight, then seed).
	/// </summary>
	public List<StoryNode> Children { get; set; } = new();

	/// <summary>Optional relative pick-weight per child. Must match Children count when set.</summary>
	public float[] Weights { get; set; }

	/// <summary>
	/// Blackboard flags that must ALL be present for this node to be reachable.
	/// Empty = unconditional. This is how story choices gate later beats:
	/// a branch you didn't take leaves its flag unset, and the locked path stays locked.
	/// </summary>
	public List<string> RequiredFlags { get; set; } = new();

	/// <summary>Actions fired when this node is visited (set_flag, give_item, add_tag).</summary>
	public List<StoryAction> Actions { get; set; } = new();

	public static StoryNode FromText(string text) => new() { Text = text };

	public StoryNode AddChild(StoryNode child, float weight = 1f)
	{
		Children.Add(child);
		return this;
	}

	/// <summary>Mark a branch as requiring a story flag before it can be walked.</summary>
	public StoryNode Requires(string flag)
	{
		RequiredFlags.Add(flag);
		return this;
	}

	/// <summary>Attach an action that fires when this beat is visited.</summary>
	public StoryNode OnVisit(StoryAction action)
	{
		Actions.Add(action);
		return this;
	}
}

/// <summary>
/// A side-effect a story beat can fire. Kept as data (not a delegate) so node graphs
/// stay serializable and testable without dragging the game world in.
/// </summary>
public sealed record StoryAction(string Type, string Payload)
{
	public static StoryAction SetFlag(string key, string value) => new("set_flag", $"{key}={value}");
	public static StoryAction GiveItem(string itemId) => new("give_item", itemId);
	public static StoryAction AddTag(string tag) => new("add_tag", tag);
}
