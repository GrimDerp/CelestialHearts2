using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.AetherWeave;

/// <summary>
/// A NarrativeTag represents a descriptive property or ability granted by the AetherWeave system.
/// Tags apply uniformly to PlayerCharacters, NPCs, Monsters, Zones, and Environments.
/// </summary>
public sealed class NarrativeTag
{
	/// <summary>Unique identifier for this tag type.</summary>
	public string TagId { get; set; } = string.Empty;

	/// <summary>Human-readable name (e.g., "Lunar", "Solar", "Void").</summary>
	public string TagName { get; set; } = string.Empty;

	/// <summary>Descriptive flavor text for this tag.</summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>Associated Flux ability name (e.g., "LunarFlux", "SolarFlux").</summary>
	public string? FluxAbilityName { get; set; }

	/// <summary>Tracery topic this tag unlocks or influences.</summary>
	public string Topic { get; set; } = "";

	/// <summary>Whether this tag is active on the entity.</summary>
	public bool IsActive { get; set; }

	/// <summary>Metadata dictionary for extensibility (e.g., intensity, duration).</summary>
	public Dictionary<string, object?> Metadata { get; set; } = new();

	/// <summary>
	 /// Create a NarrativeTag with optional Flux ability.
	 /// </summary>
	public NarrativeTag(string tagId, string tagName, string description)
	{
		TagId = tagId;
		TagName = tagName;
		Description = description;
	}

	/// <summary>
	 /// Create a NarrativeTag with Flux ability.
	 /// </summary>
	public NarrativeTag(string tagId, string tagName, string description, string fluxAbilityName, string topic)
	{
		TagId = tagId;
		TagName = tagName;
		Description = description;
		FluxAbilityName = fluxAbilityName;
		Topic = topic;
	}

	/// <summary>
	 /// Clone this tag with new metadata values.
	 /// </summary>
	public NarrativeTag Clone() => new NarrativeTag(TagId, TagName, Description)
	{
		Metadata = new Dictionary<string, object?>(Metadata),
		IsActive = IsActive
	};

	/// <summary>
	 /// Check if metadata contains a key.
	 /// </summary>
	public bool HasMetadata(string key) => Metadata.ContainsKey(key);

	/// <summary>
	 /// Get or set metadata value safely.
	 /// </summary>
	public T? GetMetadata<T>(string key, T? defaultValue = default!) => Metadata.TryGetValue(key, out var value) ? (T?)value : defaultValue;

	public void SetMetadata<T>(string key, T value) => Metadata[key] = value;
}
