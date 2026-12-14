using Godot;
using System.Collections.Generic;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.CharacterSheet;

/// <summary>
/// Owns the pilot-and-ship sheet. One entity, two faces: on foot you are the pilot,
/// in ship mode you are the hull. Same stats, same cargo, different verbs.
/// Autoload so any scene (loading screen, menus, zones) can peek at the sheet.
/// </summary>
public partial class CharacterSheetManager : Node
{
    private static CharacterSheetManager _instance;

    public static CharacterSheetManager Instance =>
        _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<CharacterSheetManager>("CharacterSheetManager");

    public CharacterSheetData Sheet { get; private set; } = new();

    /// <summary>Fired after any mutation so open panels can repaint.</summary>
    public System.Action Changed;

    public override void _Ready()
    {
        _instance = this;
        SeedSheet();
    }

    private void SeedSheet()
    {
        // One entity seed from Tracery: the ship's "personality" is as deterministic
        // as a zone's palette. Same world, same ship, every run.
        int seed = TracerySeedRegistry.ForEntity(ZoneManager.Instance.WorldSeed, "player_ship");
        var rng = new RandomNumberGenerator { Seed = (uint)(seed & 0x7FFFFFFF) };

        Sheet.OwnerId = "player_ship";
        Sheet.Stats["Hull Integrity"] = rng.RandfRange(85f, 100f);
        Sheet.Stats["Flux Reserve"] = rng.RandfRange(60f, 95f);
        Sheet.Stats["Reactor Output"] = rng.RandfRange(70f, 100f);

        Sheet.Inventory.Add(new CharItem("cell_flux", "Flux Cell", CharItem.ItemKind.Consumable, "A bottled chunk of the Aether. Tastes like static."));
        Sheet.Inventory.Add(new CharItem("map_shard", "Cartography Shard", CharItem.ItemKind.Aetheric, "Hums when pointed at an unmapped zone."));

        Sheet.PaperDoll[0] = new CharItem("core_reactor", "Pulsar Core", CharItem.ItemKind.Module, "The ship's heart. Do not ask it questions.");
        Sheet.PaperDoll[1] = new CharItem("nav_array", "Starweave Nav", CharItem.ItemKind.Module, "Reads the sky like a gossip reads a letter.");

        var weave = ZoneManager.AetherWeave;
        if (ZoneManager.Instance.CurrentZone != null)
            Sheet.Tags.Add(ZoneManager.Instance.CurrentZone.PrimaryTag);
    }

    public float GetStat(string name) => Sheet.Stats.TryGetValue(name, out var v) ? v : 0f;

    public void AddItem(CharItem item)
    {
        Sheet.Inventory.Add(item);
        Changed?.Invoke();
    }

    public bool RemoveItem(string id)
    {
        for (int i = 0; i < Sheet.Inventory.Count; i++)
        {
            if (Sheet.Inventory[i].Id == id)
            {
                Sheet.Inventory.RemoveAt(i);
                Changed?.Invoke();
                return true;
            }
        }
        return false;
    }

    public void EquipToSlot(int slot, CharItem item)
    {
        if ((uint)slot >= (uint)Sheet.PaperDoll.Length)
            return;
        // If this item was in the hold, it leaves the hold.
        RemoveItem(item.Id);
        Sheet.PaperDoll[slot] = item;
        Changed?.Invoke();
    }

    public void UnequipFromSlot(int slot)
    {
        if ((uint)slot >= (uint)Sheet.PaperDoll.Length || Sheet.PaperDoll[slot] == null)
            return;
        Sheet.Inventory.Add(Sheet.PaperDoll[slot]);
        Sheet.PaperDoll[slot] = null;
        Changed?.Invoke();
    }
}
