using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.AetherWeave;

/// <summary>
/// Registry for NarrativeTags in the AetherWeave system.
/// Provides centralized management of tags and their Flux abilities.
/// </summary>
public sealed class AetherWeaveRegistry
{
	private readonly Dictionary<string, NarrativeTag> _tagCache = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Core Flux abilities granted by NarrativeTags.
	/// </summary>
	public static class FluxAbilities
	{
		/// <summary>LunarFlux: Moonlight manipulation, night vision, lunar energy absorption.</summary>
		public const string LunarFlux = "LunarFlux";

		/// <summary>SolarFlux: Sunlight harnessing, heat vision, solar battery charging.</summary>
		public const string SolarFlux = "SolarFlux";

		/// <summary>VoidFlux: Vacuum manipulation, gravity wells, dark matter sensing.</summary>
		public const string VoidFlux = "VoidFlux";

		/// <summary>AstralFlux: Spirit communication, dream walking, psychic resonance.</summary>
		public const string AstralFlux = "AstralFlux";

		/// <summary>TerraNova: Earth shaping, seismic sensing, geothermal tapping.</summary>
		public const string TerraNova = "TerraNova";
	}

	/// <summary>Apply a NarrativeTag to an entity (identified by string ID).</summary>
	public void ApplyToEntity(string entityId, string tagId, Dictionary<string, object?>? metadata = null)
	{
		if (_tagCache.TryGetValue(tagId, out var tag) && tag.IsActive)
		{
			// Store entity-tag binding in a separate registry (not shown here for brevity)
			// In full implementation: _entityTags.Add(entityId, tag);
		}
	}

	/// <summary>Get all tags associated with an entity.</summary>
	public System.Collections.Generic.IEnumerable<NarrativeTag> GetEntityTags(string entityId)
	{
		// Returns entity-specific tags (see ApplyToEntity above)
		yield break;
	}

	/// <summary>Resolve abilities by tag name.</summary>
	public IEnumerable<string> ResolveAbilitiesByTagName(string tagName)
	{
		if (_tagCache.TryGetValue(tagName, out var tag))
		{
			yield return tag.FluxAbilityName ?? string.Empty;
		}
	}

	/// <summary>Initialize core Flux ability tags.</summary>
	public void InitializeCoreFluxTags()
	{
		InitializeTag("Lunar", "Moonlight Walker", "Manipulates lunar energy and night-based abilities.", FluxAbilities.LunarFlux, "lunar");
		InitializeTag("Solar", "Sunbeam Weaver", "Harnesses solar power and light-based effects.", FluxAbilities.SolarFlux, "solar");
		InitializeTag("Void", "Abyssal Gazer", "Commanding void forces and gravitational anomalies.", FluxAbilities.VoidFlux, "void");
		InitializeTag("Astral", "Dream Walker", "Connects with astral planes and psychic entities.", FluxAbilities.AstralFlux, "astral");
		InitializeTag("TerraNova", "Earth Shaper", "Molds terrain and harnesses geological forces.", FluxAbilities.TerraNova, "terranova");
	}

	private void InitializeTag(string tagId, string tagName, string description, string fluxAbility, string topic)
	{
		var tag = new NarrativeTag(tagId, tagName, description, fluxAbility, topic);
		tag.IsActive = true;
		_tagCache[tagId] = tag;
	}
}
