// systems/Ships/ShipYard.cs
using System;
using System.Collections.Generic;
using System.Linq;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Systems.CreativeSeed;
using CelestialHearts2.Systems.Entities;
using CelestialHearts2.Systems.Tracery;

public enum ShipPartSlot { Core, Wings, Prow, Utility, Pylon }

public sealed record ShipPartRef(ShipPartSlot Slot, string ItemId, string MeshStyle, float Scale = 1f);

public sealed record ShipConfig(
    string ShipId,
    string Callsign,
    int Seed,
    string FluxTag,
    string BaseShape, // "cube" or "capsule"
    float HullScale,
    VisualFidelityTier FidelityTier,
    Dictionary<ShipPartSlot, ShipPartRef> EquippedParts,
    IReadOnlyList<string> NarrativeTagIds,
    IReadOnlyDictionary<string, string> Traits);

public static class ShipYard
{
    private static readonly string[] KnownFlux =
        { "LunarFlux", "SolarFlux", "AstralFlux", "TerraNova", "VoidFlux" };

    /// <summary>Bridge any FrioFusionSeed straight into your canonical CreativeSeedDescriptor.</summary>
    public static CreativeSeedDescriptor ToDescriptor(this FrioFusionSeed seed, EntityKind kind = EntityKind.Player) =>
        new(
            SeedId: seed.SeedId,
            DeterministicSeed: seed.Ingwaz.FinalSeed,
            Kind: kind,
            DisplayName: seed.Gebo.PrimaryId,
            InitialTier: VisualFidelityTier.Primitive,
            NarrativeTagIds: seed.Ingwaz.NarrativeTagIds,
            Traits: new Dictionary<string, string>
            {
                ["flux"]       = seed.Gebo.FluxAffinity,
                ["shape"]      = seed.Gebo.Reciprocity >= 0.5f ? "capsule" : "cube",
                ["kenazStyle"] = seed.Kenaz.Style.ToString(),
                ["ghostRunes"] = seed.Ingwaz.GhostRunes.ToString(),
                ["spark"]      = seed.Kenaz.SparkIntensity.ToString("F2")
            },
            BaseStats: seed.Ingwaz.BaseStats);

    /// <summary>Builds a ShipConfig from ANY CreativeSeedDescriptor (FrioFusion, Tracery, GM, or custom prompt).</summary>
    public static ShipConfig BuildFromDescriptor(CreativeSeedDescriptor desc, int? worldSeedOverride = null)
    {
        int derived = worldSeedOverride.HasValue
            ? TracerySeedRegistry.Derive(worldSeedOverride.Value, $"ship:{desc.SeedId}")
            : desc.DeterministicSeed;

        var rng = new Random(derived);
        string flux = desc.Traits.TryGetValue("flux", out var f) && !string.IsNullOrEmpty(f)
            ? f
            : desc.NarrativeTagIds.FirstOrDefault(t => KnownFlux.Contains(t)) ?? "LunarFlux";

        string shape = desc.Traits.TryGetValue("shape", out var sh) && (sh == "cube" || sh == "capsule")
            ? sh
            : (rng.Next(2) == 0 ? "capsule" : "cube");

        float spark = desc.Traits.TryGetValue("spark", out var sp) && float.TryParse(sp, out var parsed)
            ? parsed : (float)rng.NextDouble();

        var parts = new Dictionary<ShipPartSlot, ShipPartRef>
        {
            [ShipPartSlot.Core]  = new(ShipPartSlot.Core,  "core_stock",  shape, 1.0f),
            [ShipPartSlot.Wings] = new(ShipPartSlot.Wings, "wings_stock", rng.Next(2) == 0 ? "delta" : "slab", 1.0f)
        };

        return new ShipConfig(
            desc.SeedId, desc.DisplayName, derived, flux, shape,
            HullScale: 2.6f + spark * 1.8f,
            desc.InitialTier, parts, desc.NarrativeTagIds, desc.Traits);
    }

    public static ShipConfig InstallPart(ShipConfig ship, ShipPartSlot slot, CharItem partItem, string meshStyle = "upgraded")
    {
        if (partItem.Kind != CharItem.ItemKind.Module) return ship;
        var next = new Dictionary<ShipPartSlot, ShipPartRef>(ship.EquippedParts)
        {
            [slot] = new(slot, partItem.Id, meshStyle, 1.15f)
        };
        return ship with { EquippedParts = next };
    }
}
