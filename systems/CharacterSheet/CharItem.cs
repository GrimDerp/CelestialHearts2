using System.Collections.Generic;

namespace CelestialHearts2.Systems.CharacterSheet;

/// <summary>
/// One piece of cargo or one paper-doll module. Pure data on purpose:
/// it has to survive a save file without dragging Godot types along for the ride.
/// Doubles as the template layer: BaseStatModifiers/Tags are the static definition,
/// and CharInstance carries per-copy variance (custom name, extra mods) on top of it.
/// </summary>
public sealed class CharItem
{
    public enum ItemKind { Consumable, Module, Aetheric }

    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public ItemKind Kind { get; set; }
    public string Description { get; set; } = "";

    /// <summary>Template modifiers: what this item class does, before any rolled variance.</summary>
    public List<StatModifier> BaseStatModifiers { get; set; } = new();

    /// <summary>Tags this item contributes to the TagContext (e.g. "module:nav").</summary>
    public List<string> Tags { get; set; } = new();

    public CharItem(string id, string name, ItemKind kind, string description)
    {
        Id = id;
        Name = name;
        Kind = kind;
        Description = description;
    }

    /// <summary>Clone the template with per-instance variance. The base stays untouched.</summary>
    public CharInstance AsInstance(string customName = null, List<StatModifier> extraMods = null) =>
        new(this, customName ?? Name, extraMods);
}

/// <summary>Runtime copy of a CharItem: what you actually hold, with rolled variance.</summary>
public sealed class CharInstance
{
    public string Guid { get; } = System.Guid.NewGuid().ToString("N");
    public CharItem Template { get; }
    public string CustomName { get; set; }
    public int Quantity { get; set; } = 1;

    /// <summary>Template modifiers + rolled extras, in save order.</summary>
    public List<StatModifier> Modifiers { get; }

    public CharInstance(CharItem template, string customName, List<StatModifier> extraMods)
    {
        Template = template;
        CustomName = customName;
        Modifiers = new List<StatModifier>(template.BaseStatModifiers);
        if (extraMods != null)
            Modifiers.AddRange(extraMods);
    }

    public string DisplayName => string.IsNullOrEmpty(CustomName) ? Template.Name : CustomName;
}
