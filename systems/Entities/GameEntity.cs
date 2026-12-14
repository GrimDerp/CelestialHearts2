namespace CelestialHearts2.Systems.Entities;

/// <summary>
/// What kind of actor an entity is. Player = the human at the keyboard,
/// NetPlayer = a remote human (id + name), GM = the in-world AI presence,
/// NPC = scripted world actor, Other = anything else that needs identity.
/// </summary>
public enum EntityKind
{
    Player,
    Npc,
    NetPlayer,
    Gm,
    Other,
}

/// <summary>
/// Identity for every actor in the game: human, net player, NPC, or the GM.
/// Pure data (no Godot types) so entities can live in saves, blackboards, and
/// registries without dragging scene nodes around. Node-based actors (NPCs,
/// the GM presence) wrap an instance of this; the ship/pilot sheet already
/// owns its own identity ("player_ship") and is bridged by PlayerEntity.
/// </summary>
public sealed class GameEntity
{
    public string Id { get; set; }
    public string DisplayName { get; set; }
    public EntityKind Kind { get; set; }

    /// <summary>For NetPlayer: the numeric seat id.</summary>
    public int? NetSeat { get; set; }

    /// <summary>Seed-derived flavor line, shown when met or addressed.</summary>
    public string Greeting { get; set; } = "";

    public GameEntity(string id, string displayName, EntityKind kind)
    {
        Id = id;
        DisplayName = displayName;
        Kind = kind;
    }

    /// <summary>Factory for remote humans: seat number + display name.</summary>
    public static GameEntity CreateNetPlayer(int seat, string name) =>
        new GameEntity("netplayer:" + seat, name, EntityKind.NetPlayer) { NetSeat = seat };
}
