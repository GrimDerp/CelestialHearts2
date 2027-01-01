using System;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.CharacterSheet;

/// <summary>
/// Stat math that never lies: final values are computed from base + sources,
/// never mutated in place. That is the only way zone buffs and equipped modules
/// can coexist without desyncing. Pure C#: no Godot types (save-file safe).
/// </summary>

public enum ModOp { Flat, PercentAdd, PercentMult, Override }

/// <summary>One stat swing. PercentMult stores a multiplier (1.25 = x1.25), not a fraction.</summary>
public readonly record struct StatModifier(string Stat, ModOp Operation, float Value, string RequiredTag = null);

/// <summary>One queryable tag set: character + zone + dialogue tags flattened into one place to ask questions of.</summary>
public sealed class TagContext
{
    private readonly HashSet<string> _activeTags = new(StringComparer.Ordinal);

    public void Clear() => _activeTags.Clear();

    public void Add(string tag)
    {
        if (!string.IsNullOrEmpty(tag))
            _activeTags.Add(tag);
    }

    public void AddRange(IEnumerable<string> tags)
    {
        if (tags == null) return;
        foreach (var t in tags)
            Add(t);
    }

    /// <summary>Null/empty requirement = unconditional, the way a lazy rule should be.</summary>
    public bool HasTag(string tag) => string.IsNullOrEmpty(tag) || _activeTags.Contains(tag);

    public IReadOnlyCollection<string> AllTags => _activeTags;
}

/// <summary>Anything that can grant tags or stat modifiers (modules, zones, dialogue, synthesis).</summary>
public interface IModifierSource
{
    string SourceId { get; }
    IEnumerable<string> GrantedTags { get; }
    IEnumerable<StatModifier> GetModifiers(TagContext context);
    IEnumerable<string> GetGrantedAbilityIds(TagContext context);
}

/// <summary>
/// The math pipeline: base → flat → percentAdd (summed once) → percentMult → override.
/// Summing PercentAdd into one bucket is what stops stacked buffs from going exponential.
/// </summary>
public static class SheetMath
{
    public static Dictionary<string, float> Evaluate(
        IReadOnlyDictionary<string, float> baseStats,
        IEnumerable<IModifierSource> sources,
        TagContext context)
    {
        var activeMods = new List<StatModifier>();
        foreach (var src in sources)
            foreach (var mod in src.GetModifiers(context))
                if (context.HasTag(mod.RequiredTag))
                    activeMods.Add(mod);

        return Evaluate(baseStats, activeMods);
    }

    public static Dictionary<string, float> Evaluate(
        IReadOnlyDictionary<string, float> baseStats,
        IEnumerable<StatModifier> modifiers)
    {
        var flat = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        var pctAdd = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        var pctMult = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, float> overrideVal = null;

        var canonicalKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var k in baseStats.Keys)
            canonicalKeys[k] = k;

        foreach (var mod in modifiers)
        {
            if (string.IsNullOrEmpty(mod.Stat) || !canonicalKeys.TryGetValue(mod.Stat, out var key))
                continue; // unknown stat: the void ignores it
            switch (mod.Operation)
            {
                case ModOp.Flat: flat[key] = flat.GetValueOrDefault(key) + mod.Value; break;
                case ModOp.PercentAdd: pctAdd[key] = pctAdd.GetValueOrDefault(key) + mod.Value; break;
                case ModOp.PercentMult: pctMult[key] = pctMult.GetValueOrDefault(key, 1f) * mod.Value; break;
                case ModOp.Override: overrideVal ??= new(StringComparer.OrdinalIgnoreCase); overrideVal[key] = mod.Value; break;
            }
        }

        var result = new Dictionary<string, float>(baseStats);
        foreach (var (stat, baseValue) in baseStats)
        {
            if (overrideVal != null && overrideVal.TryGetValue(stat, out var forced))
            {
                // Story curses and hard caps: no math gets to argue.
                result[stat] = MathF.Max(0f, forced);
                continue;
            }

            float value = (baseValue + flat.GetValueOrDefault(stat))
                         * (1f + pctAdd.GetValueOrDefault(stat))
                         * pctMult.GetValueOrDefault(stat, 1f);
            result[stat] = MathF.Max(0f, MathF.Round(value));
        }

        return result;
    }
}
