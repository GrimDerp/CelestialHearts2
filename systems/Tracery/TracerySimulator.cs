using System;
using System.Collections.Generic;
using System.Text;

namespace CelestialHearts2.Systems.Tracery;

/// <summary>
/// Walks a Tracery story tree and resolves one path into an ordered list of text beats.
/// Deterministic for a given (root, seed) pair so runs are reproducible and unit-testable.
/// Pure C#: no Godot types (M2 isolation requirement).
/// </summary>
public sealed class TracerySimulator
{
	private const int MaxDepth = 512;

	public static List<string> Resolve(StoryNode root, int seed, IReadOnlyDictionary<string, string>? context = null)
	{
		var lines = new List<string>();
		if (root == null)
			return lines;

		var rng = new Random(seed);
		ResolveNode(root, rng, context, 0, lines);
		return lines;
	}

	private static void ResolveNode(StoryNode node, Random rng, IReadOnlyDictionary<string, string>? context, int depth, List<string> lines)
	{
		if (depth > MaxDepth)
			return;

		if (!string.IsNullOrEmpty(node.Text))
			lines.Add(Substitute(node.Text, context));

		if (node.Children.Count == 0)
			return;

		foreach (var child in PickBranches(node, rng))
			ResolveNode(child, rng, context, depth + 1, lines);
	}

	private static IEnumerable<StoryNode> PickBranches(StoryNode node, Random rng)
	{
		if (node.Children.Count == 1)
		{
			yield return node.Children[0];
			yield break;
		}

		float total = SumWeights(node);
		for (;;)
		{
			float roll = rng.NextSingle() * total;
			float running = 0f;
			int picked = node.Children.Count - 1;
			for (int i = 0; i < node.Children.Count; i++)
			{
				running += WeightFor(node, i);
				if (roll <= running)
				{
					picked = i;
					break;
				}
			}

			yield return node.Children[picked];
			yield break;
		}
	}

	private static float SumWeights(StoryNode node)
	{
		float total = 0f;
		for (int i = 0; i < node.Children.Count; i++)
			total += WeightFor(node, i);
		return total <= 0f ? node.Children.Count : total;
	}

	private static float WeightFor(StoryNode node, int index)
	{
		if (node.Weights == null || index >= node.Weights.Length)
			return 1f;
		float w = node.Weights[index];
		return w <= 0f ? 1f : w;
	}

	private static string Substitute(string text, IReadOnlyDictionary<string, string>? context)
	{
		if (context == null || !text.Contains('{'))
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
