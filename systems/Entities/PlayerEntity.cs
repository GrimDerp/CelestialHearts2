using Godot;
using CelestialHearts2.Systems.CharacterSheet;

namespace CelestialHearts2.Systems.Entities;

/// <summary>
/// The Player: the human at the keyboard, in-world. Owns the actor's identity and
/// bridges every subsystem to its source of truth:
///   - inventory  -> CharacterSheetManager (the sheet is the cargo hold)
///   - crafting   -> CraftingBench (recipes consume from the sheet)
///   - music      -> AudioManager (bus layout lives there)
///   - movement/jumping -> PlayerAvatar (physics body owns the verbs)
/// The entity is the "who"; the avatar is the "how you move". Keeping them apart
/// means a net player or GM can reuse the same body with a different identity.
/// </summary>
public partial class PlayerEntity : Node
{
    public GameEntity Identity { get; private set; }

    /// <summary>The physics body that owns movement and jumping. Set from the scene at boot.</summary>
    public CharacterBody3D Body { get; set; }

    /// <summary>Crafting recipes. Register once at boot, craft any time.</summary>
    public CraftingBench Bench { get; } = new();

    /// <summary>Fired when a craft succeeds (UI toast, SFX, etc.).</summary>
    public System.Action<CharItem> Crafted;

    private CharacterSheetManager _sheet;

    public override void _Ready()
    {
        _sheet = CharacterSheetManager.Instance;

        Identity = new GameEntity("player", "Pilot", EntityKind.Player);
        // The sheet already owns the ship/pilot identity ("player_ship"); we mirror
        // its display name so the entity and the cargo hold agree on who they are.
        if (!string.IsNullOrEmpty(_sheet.Sheet.OwnerId))
            Identity.DisplayName = _sheet.Sheet.OwnerId;
    }

    // ---- Inventory: the sheet is the source of truth, this is just a friendlier door.

    public int CountItem(string id)
    {
        int count = 0;
        foreach (var item in _sheet.Sheet.Inventory)
        {
            if (item.Id == id)
                count++;
        }
        return count;
    }

    public void ConsumeItem(string id) => _sheet.RemoveItem(id);

    public void GiveItem(CharItem item)
    {
        _sheet.AddItem(item);
        GD.Print($"[Player] +1 {item.Name}");
    }

    // ---- Crafting: recipes pay out of the sheet, mint a fresh output.

    public bool CanCraft(string recipeId) => Bench.CanCraft(recipeId, CountItem);

    public CharItem Craft(string recipeId)
    {
        var output = Bench.Craft(recipeId, CountItem, ConsumeItem);
        if (output == null)
            return null;

        GiveItem(output);
        Crafted?.Invoke(output);
        return output;
    }

    // ---- Music: thin bridge to AudioManager so callers don't reach into the bus.

    public void PlayMusic(string streamPath)
    {
        if (FileAccess.FileExists(streamPath))
        {
            var player = AudioManager.Instance.GetNode<AudioStreamPlayer>("MusicPlayer");
            player.Stream = GD.Load<AudioStream>(streamPath);
            player.Play();
        }
        else
        {
            GD.PushWarning($"[Player] Music asset missing: {streamPath}");
        }
    }

    // ---- Movement/jumping: the avatar owns the verbs; we just forward intent.

    public void Move(Vector3 wish) => Body?.SetVelocity(new Vector3(wish.X, Body.Velocity.Y, wish.Z));

    public void Jump()
    {
        if (Body != null && Body.IsOnFloor())
            Body.SetVelocity(new Vector3(Body.Velocity.X, 5.5f, Body.Velocity.Z));
    }
}
