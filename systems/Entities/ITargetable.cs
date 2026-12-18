using Godot;
using CelestialHearts2.Systems.Entities;

namespace CelestialHearts2.Systems.Entities;

/// <summary>
/// Interface for entities that can be targeted by the player.
/// Used for overworld target cycling and interaction systems.
/// </summary>
public interface ITargetable
{
    GameEntity Identity { get; }
    Node3D WorldNode { get; }
    bool IsFriendly { get; }
}
