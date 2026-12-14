using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Zones;

namespace CelestialHearts2.Systems.CharacterSheet;

/// <summary>
/// The sources that feed the stat pipeline. Each one owns its own rules:
/// modules say what gear does, zones say what the sky is doing, dialogue says
/// what you promised. Nobody else gets to touch the math directly.
/// </summary>

/// <summary>Paper doll as a modifier source: whatever is equipped is what counts.</summary>
public sealed class EquippedModuleSource : IModifierSource
{
    public string SourceId { get; } = "equip:paper_doll";

    private readonly List<CharItem> _modules = new();

    public void SetModules(IEnumerable<CharItem> modules)
    {
        _modules.Clear();
        if (modules != null)
            _modules.AddRange(modules);
    }

    public IEnumerable<string> GrantedTags
    {
        get
        {
            foreach (var module in _modules)
            {
                yield return module.Id;
                foreach (var tag in module.Tags)
                    yield return tag;
            }
        }
    }

    public IEnumerable<StatModifier> GetModifiers(TagContext context)
    {
        foreach (var module in _modules)
            foreach (var mod in module.BaseStatModifiers)
                yield return mod;
    }

    public IEnumerable<string> GetGrantedAbilityIds(TagContext context)
    {
        // Modules don't grant Flux abilities directly; synthesis rules handle combos.
        yield break;
    }
}

/// <summary>
/// The zone's weave as a modifier source: enter a new zone and the sheet
/// invalidates itself, because the sky changed its mind about you.
/// </summary>
public sealed class ZoneWeaveSource : IModifierSource
{
    private Zone _zone;

    public string SourceId => "weave:" + (_zone?.Id ?? "none");

    public void SetZone(Zone zone) => _zone = zone;

    public IEnumerable<string> GrantedTags
    {
        get
        {
            if (_zone?.PrimaryTag != null)
                yield return _zone.PrimaryTag.TagId;
        }
    }

    public IEnumerable<StatModifier> GetModifiers(TagContext context)
    {
        // The weave colors you but doesn't bend your stats on its own;
        // synthesis rules are where zone + story tags actually bite.
        yield break;
    }

    public IEnumerable<string> GetGrantedAbilityIds(TagContext context)
    {
        if (_zone?.PrimaryTag != null && _zone.PrimaryTag.IsActive)
            yield return _zone.PrimaryTag.FluxAbilityName ?? "";
    }
}

/// <summary>Story tags earned from dialogue choices. One per consequential branch.</summary>
public sealed class DialogueTagSource : IModifierSource
{
    public string SourceId { get; } = "dialogue:story_tags";

    private readonly List<string> _tags = new();

    public void AddTag(string tag)
    {
        if (!string.IsNullOrEmpty(tag) && !_tags.Contains(tag))
            _tags.Add(tag);
    }

    public IEnumerable<string> GrantedTags => _tags;

    public IEnumerable<StatModifier> GetModifiers(TagContext context)
    {
        // Dialogue grants tags, not raw stats; synthesis turns tags into power.
        yield break;
    }

    public IEnumerable<string> GetGrantedAbilityIds(TagContext context)
    {
        yield break;
    }
}

/// <summary>
/// WeaveSynthesis: the table where tag combos become emergent abilities.
/// This is AetherWeave finally doing its job instead of sitting in a stub registry.
/// </summary>
public static class WeaveSynthesis
{
    public readonly record struct Rule(IReadOnlyList<string> Requires, string GrantsAbility, StatModifier? StatMod);

    // The first rules. Each one is a story beat that becomes mechanical power.
    private static readonly Rule[] Rules =
    {
        // Oath of ash + volcanic leyline: the fire answers your promise.
        new Rule(new[] { "story:oath_of_ash", "weave:volcanic_leyline" }, "ability:cinder_step", new StatModifier("Reactor Output", ModOp.Flat, 10f)),

        // Attuned crystal + high aether zone: the lance finds its channel.
        new Rule(new[] { "story:attuned_crystal", "weave:high_aether" }, "ability:aether_lance", new StatModifier("Flux Reserve", ModOp.PercentAdd, 0.15f)),

        // Home tag + any other weave: the origin remembers you, and remembers hard.
        new Rule(new[] { "home_tag" }, "ability:origin_recall", null),
    };

    /// <summary>Which abilities does this tag context light up? Empty set = nothing answers.</summary>
    public static IEnumerable<string> ResolveAbilities(TagContext context)
    {
        foreach (var rule in Rules)
            if (context.HasTag(rule.Requires[0]) && AllTagsPresent(context, rule.Requires))
                yield return rule.GrantsAbility;
    }

    /// <summary>Stat modifiers from rules that fire. Null mod = ability only.</summary>
    public static IEnumerable<StatModifier> ResolveModifiers(TagContext context)
    {
        foreach (var rule in Rules)
            if (rule.StatMod != null && AllTagsPresent(context, rule.Requires))
                yield return rule.StatMod.Value;
    }

    private static bool AllTagsPresent(TagContext context, IReadOnlyList<string> requires)
    {
        foreach (var tag in requires)
            if (!context.HasTag(tag))
                return false;
        return true;
    }
}
