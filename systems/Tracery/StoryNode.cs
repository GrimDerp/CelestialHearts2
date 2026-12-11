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

	public static StoryNode FromText(string text) => new() { Text = text };

	public StoryNode AddChild(StoryNode child, float weight = 1f)
	{
		Children.Add(child);
		return this;
	}
}
