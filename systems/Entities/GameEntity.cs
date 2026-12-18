using Godot;
using System.Collections.Generic;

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
/// Entity stats: vitals, core attributes, soul stats, and modifiers for Jobs/AetherWeave.
/// </summary>
public sealed class EntityStats
{
    // Vitals & Defense
    public int CurrentHp { get; set; } = 100;
    public int MaxHp { get; set; } = 100;
    public int Ac { get; set; } = 10;

    // Core Attributes (Vitality, Mind, Charisma)
    public int Str { get; set; } = 10;   // Strength
    public int Dex { get; set; } = 10;   // Dexterity
    public int Con { get; set; } = 10;   // Constitution (Vitality)

    public int Int { get; set; } = 10;   // Intelligence (Mind)
    public int Wis { get; set; } = 10;   // Wisdom (Mind)
    public int Cha { get; set; } = 10;   // Charisma

    /// <summary>Get attribute modifier: floor((score - 10) / 2)</summary>
    public static int GetModifier(int score) => Mathf.FloorToInt((score - 10) / 2f);

    // Extended & Soul Stats
    public int Presence { get; set; } = 50;   // GM/authority aura
    public int Luck { get; set; } = 5;       // Fortune dice roll bonus
    public int Bravery { get; set; } = 25;    // Fear resistance, combat focus
    public int Faith { get; set; } = 30;     // AetherWeave resonance

    // Combat derived
    public int Hit { get; set; } = 80;       // Hit chance %
    public int Crit { get; set; } = 15;      // Crit chance %

    /// <summary>Base values plus non-destructive bonus/modifier hooks.</summary>
    public Dictionary<string, float> Modifiers { get; set; } = new();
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

    public EntityStats Stats { get; set; } = new();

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
