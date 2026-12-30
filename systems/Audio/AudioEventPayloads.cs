using Godot;
using System.Collections.Generic;
using CelestialHearts2.Systems.SpitefulCartography;

namespace CelestialHearts2.Systems.Audio
{
    public readonly record struct TerrainCarveEvent(Vector3 WorldPos, PhysicalMaterialType Material, float Radius);
    public readonly record struct CombatTensionEvent(bool InCombat, float Tension, bool IsBoss = false);
    public readonly record struct ZoneNarrativeEvent(int DerivedSeed, IReadOnlyList<string> Tags, string TracerySummary);
    public readonly record struct PlayerLandedEvent(Vector3 WorldPos, float ImpactSpeed, PhysicalMaterialType Material = PhysicalMaterialType.Stone);
    public readonly record struct PlayerGroundMotionEvent(
        Vector3 WorldPos,
        float HorizontalSpeed,
        bool IsOnFloor,
        bool IsSliding,
        PhysicalMaterialType Material = PhysicalMaterialType.Stone);
    public readonly record struct ElementalReactionEvent(Vector3 WorldPos, ReactionSignature Signature);
}
