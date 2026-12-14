namespace CelestialHearts2.Systems.CharacterSheet;

/// <summary>
/// One piece of cargo or one paper-doll module. Pure data on purpose:
/// it has to survive a save file without dragging Godot types along for the ride.
/// </summary>
public sealed class CharItem
{
    public enum ItemKind { Consumable, Module, Aetheric }

    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public ItemKind Kind { get; set; }
    public string Description { get; set; } = "";

    public CharItem(string id, string name, ItemKind kind, string description)
    {
        Id = id;
        Name = name;
        Kind = kind;
        Description = description;
    }
}
