using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SkeletonGreen.Core.Commands;

public interface IGmCommand
{
    string CommandId { get; }
    string IdempotencyKey { get; }
    long IssuedAtTick { get; }
    string Rationale { get; } // Short LLM reasoning for telemetry/whitepaper logs
}

// 1. Encounters: Spawn, escalate, or resolve world events
public sealed record SpawnEncounterCommand(
    string CommandId,
    string IdempotencyKey,
    long IssuedAtTick,
    string Rationale,
    string SectorId,
    string EncounterType,      // e.g., "pirate_ambush", "distress_beacon", "anomaly_surge"
    int ThreatTier,            // Bounded 1..5
    string[] EntityTags,       // e.g., ["scavenger", "salvageable"]
    int DurationTicks
) : IGmCommand;

// 2. Economy: Apply bounded market shocks or trade shifts
public sealed record AdjustEconomyCommand(
    string CommandId,
    string IdempotencyKey,
    long IssuedAtTick,
    string Rationale,
    string MarketNodeId,
    string CommodityId,
    double PriceMultiplierDelta, // Clamped by deterministic validator, e.g., -0.25 to +0.25
    int SupplyDelta,
    string CatalystEventId
) : IGmCommand;

// 3. Mining: Modulate resource vein yields or depletion rates
public sealed record ModifyMiningNodeCommand(
    string CommandId,
    string IdempotencyKey,
    long IssuedAtTick,
    string Rationale,
    string NodeId,
    string ResourceType,
    double YieldMultiplier,    // Bounded, e.g., 0.5 to 2.0
    int ReservesDelta,
    bool TriggerHazard
) : IGmCommand;

// 4. Exploration: Inject points of interest or navigation hooks
public sealed record SeedExplorationHookCommand(
    string CommandId,
    string IdempotencyKey,
    long IssuedAtTick,
    string Rationale,
    string RegionId,
    string PoiArchetype,       // e.g., "derelict", "relay_station", "resource_pocket"
    string SignalSignature,    // Clues rendered to player scanner
    int DiscoveryDifficulty    // Bounded 1..10
) : IGmCommand;

// 5. Discovery: Unlock lore, blueprints, or faction knowledge
public sealed record RegisterDiscoveryCommand(
    string CommandId,
    string IdempotencyKey,
    long IssuedAtTick,
    string Rationale,
    string DiscoveryId,
    string Category,           // e.g., "blueprint", "lore_fragment", "faction_intel"
    string TargetEntityId,
    string PayloadSummary,     // Concise diegetic text for UI log
    double ReproducibilityWeight
) : IGmCommand;