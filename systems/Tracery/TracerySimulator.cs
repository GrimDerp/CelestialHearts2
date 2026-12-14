using System;
using System.Collections.Generic;
using System.Text;

namespace CelestialHearts2.Systems.Tracery;

/// <summary>
/// Walks a Tracery story tree and resolves one path into an ordered list of text beats.
/// Deterministic for a given (root, seed) pair so runs are reproducible and unit-testable.
/// Pure C#: no Godot types (M2 isolation requirement).
/// The blackboard doubles as the {token} context: flags set by actions mid-walk
/// unlock later branches in the same run, which is how choices have consequences.
/// </summary>
public sealed class TracerySimulator
{
	private const int MaxDepth = 512;

	/// <param name="blackboard">Story flags + token values. Mutated as actions fire.</param>
	/// <param name="onAction">Side-effect hook (give item, add tag). Null = pure text resolution.</param>
	public static List<string> Resolve(StoryNode root, int seed, Dictionary<string, string>? blackboard = null, Action<StoryAction>? onAction = null)
	{
		var lines = new List<string>();
		if (root == null)
			return lines;

		blackboard ??= new Dictionary<string, string>();
		var rng = new Random(seed);
		ResolveNode(root, rng, blackboard, onAction, 0, lines);
		return lines;
	}

	private static void ResolveNode(StoryNode node, Random rng, Dictionary<string, string> blackboard, Action<StoryAction>? onAction, int depth, List<string> lines)
	{
		if (depth > MaxDepth)
			return;

		// Locked beats are skipped entirely: no text, no actions, no descent.
		if (!FlagsSatisfied(node.RequiredFlags, blackboard))
			return;

		if (!string.IsNullOrEmpty(node.Text))
			lines.Add(Substitute(node.Text, blackboard));

		foreach (var action in node.Actions)
			onAction?.Invoke(action);

		if (node.Children.Count == 0)
			return;

		foreach (var child in PickBranches(node, rng, blackboard))
			ResolveNode(child, rng, blackboard, onAction, depth + 1, lines);
	}

	private static bool FlagsSatisfied(List<string> required, Dictionary<string, string> blackboard)
	{
		foreach (var flag in required)
			if (!blackboard.ContainsKey(flag))
				return false;
		return true;
	}

	private static IEnumerable<StoryNode> PickBranches(StoryNode node, Random rng, Dictionary<string, string> blackboard)
	{
		// Filter to only the branches this run is allowed to take.
		var open = new List<StoryNode>();
		foreach (var child in node.Children)
			if (FlagsSatisfied(child.RequiredFlags, blackboard))
				open.Add(child);

		if (open.Count == 0)
			yield break; // every path locked: the story ends here for this run
		if (open.Count == 1)
		{
			yield return open[0];
			yield break;
		}

		float total = SumWeights(node, open);
		for (;;)
		{
			float roll = rng.NextSingle() * total;
			float running = 0f;
			int picked = open.Count - 1;
			for (int i = 0; i < open.Count; i++)
			{
				running += WeightFor(node, open[i]);
				if (roll <= running)
				{
					picked = i;
					break;
				}
			}

			yield return open[picked];
			yield break;
		}
	}

	private static float SumWeights(StoryNode parent, List<StoryNode> open)
	{
		float total = 0f;
		foreach (var child in open)
			total += WeightFor(parent, child);
		return total <= 0f ? open.Count : total;
	}

	private static float WeightFor(StoryNode parent, StoryNode child)
	{
		int index = parent.Children.IndexOf(child);
		if (parent.Weights == null || index < 0 || index >= parent.Weights.Length)
			return 1f;
		float w = parent.Weights[index];
		return w <= 0f ? 1f : w;
	}

	private static string Substitute(string text, IReadOnlyDictionary<string, string> context)
	{
		if (!text.Contains('{'))
			return text;

		var result = new StringBuilder(text.Length);
		int i = 0;
		while (i < text.Length)
		{
			char c = text[i];
			if (c != '{')
			{
				result.Append(c);
				i++;
				continue;
			}

			int end = text.IndexOf('}', i + 1);
			if (end < 0)
			{
				result.Append(text, i, text.Length - i);
				break;
			}

			string key = text.Substring(i + 1, end - i - 1);
			if (context.TryGetValue(key, out string? value))
				result.Append(value);
			else
				result.Append(text, i, end - i + 1);

			i = end + 1;
		}

		return result.ToString();
	}
}
