using System.Collections.Generic;
using CelestialHearts2.Systems.Entities;

public enum VisualFidelityTier
{
	Primitive = 0,
	Pixel8Bit = 1,
	Pixel16Bit = 2,
	Pixel32Bit = 3,
	HighRes = 4
}

public sealed record CreativeSeedDescriptor(
	string SeedId,
	int DeterministicSeed,
	EntityKind Kind,
	string DisplayName,
	VisualFidelityTier InitialTier,
	IReadOnlyList<string> NarrativeTagIds,
	IReadOnlyDictionary<string, string> Traits,
	EntityStats BaseStats);

public interface ICreativeSeedGenerator
{
	CreativeSeedDescriptor RollSeed(int worldSeed, string purpose, EntityKind kind);
	CreativeSeedDescriptor FromCustomPrompt(string seedId, string displayName, EntityKind kind, IReadOnlyList<string> tags);
}
