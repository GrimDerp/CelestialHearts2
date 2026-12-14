using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;

namespace CelestialHearts2.Systems.CharacterSheet;

/// <summary>
/// The pilot and the ship are one entity, so this sheet is for both.
/// Stats are a flat dictionary on purpose: adding a stat is a data change, not a refactor.
/// </summary>
public sealed class CharacterSheetData
{
    public string OwnerId { get; set; } = "player_ship";

    /// <summary>Numeric stats (Hull Integrity, Flux Reserve, ...).</summary>
    public Dictionary<string, float> Stats { get; set; } = new();

    /// <summary>Cargo hold. Order is display order.</summary>
    public List<CharItem> Inventory { get; set; } = new();

    /// <summary>Paper doll: fixed slots, null = empty.</summary>
    public CharItem[] PaperDoll { get; set; } = new CharItem[6];

    public static readonly string[] PaperDollSlotNames = { "CORE", "NAV", "SHIELD", "WEAPON", "AUX-1", "AUX-2" };

    /// <summary>AetherWeave tags this entity currently carries (same tags that color the zone).</summary>
    public List<NarrativeTag> Tags { get; set; } = new();
}
