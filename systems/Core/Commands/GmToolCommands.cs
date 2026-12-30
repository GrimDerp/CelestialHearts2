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

// ------------------------------------------------------------------
// Bounded Runtime GM Action Allowlist (invoked by GmBrain & future LLM bridge)
// ------------------------------------------------------------------

/// <summary>6. Announce a bounded bark through WorldBlackboard.Announce.</summary>
public sealed record AnnounceBarkCommand(
    string CommandId,
    string IdempotencyKey,
    long IssuedAtTick,
    string Rationale,
    string Tag,
    string Line,
    double TagCooldownSeconds = 8.0,
    bool IgnoreCooldown = false
) : IGmCommand;

/// <summary>7. Grant a gag, milestone, or achievement story tag.</summary>
public sealed record GrantTagCommand(
    string CommandId,
    string IdempotencyKey,
    long IssuedAtTick,
    string Rationale,
    string Tag,
    string Category = "gag"    // "gag", "achievement", "milestone"
) : IGmCommand;

/// <summary>8. Shift GmBrain patience/mood within bounded per-command limits.</summary>
public sealed record ShiftMoodCommand(
    string CommandId,
    string IdempotencyKey,
    long IssuedAtTick,
    string Rationale,
    float PatienceDelta        // Clamped to [-0.35, +0.35]
) : IGmCommand;

/// <summary>9. Emit a subtle visual/audio mood cue via StarLight (no direct scene node access).</summary>
public sealed record TriggerMoodCueCommand(
    string CommandId,
    string IdempotencyKey,
    long IssuedAtTick,
    string Rationale,
    string CueId,              // e.g., "pulse_calm", "pulse_amber", "chime_soft"
    float Intensity            // Clamped to [0.0, 1.0]
) : IGmCommand;

public readonly record struct GmCommandResult(bool Accepted, string CommandId, string Reason);

public interface IGmCommandSink
{
    GmCommandResult ExecuteCommand(IGmCommand command);
}

/// <summary>
/// Deterministic validator &amp; allowlist bounds for runtime GM commands.
/// </summary>
public static class GmCommandAllowlist
{
    public const float MaxMoodDelta = 0.35f;
    public const int MaxBarkLength = 240;
    public const int MaxTagLength = 64;

    public static bool IsAllowed(IGmCommand? command, out string reason)
    {
        if (command == null)
        {
            reason = "null_command";
            return false;
        }

        switch (command)
        {
            case AnnounceBarkCommand bark:
                if (string.IsNullOrWhiteSpace(bark.Line)) { reason = "empty_line"; return false; }
                reason = "ok";
                return true;

            case GrantTagCommand grant:
                if (string.IsNullOrWhiteSpace(grant.Tag) || grant.Tag.Length > MaxTagLength)
                {
                    reason = "invalid_tag";
                    return false;
                }
                reason = "ok";
                return true;

            case ShiftMoodCommand:
            case TriggerMoodCueCommand:
            case SeedExplorationHookCommand:
                reason = "ok";
                return true;

            default:
                reason = $"disallowed_command:{command.GetType().Name}";
                return false;
        }
    }

    public static float ClampMoodDelta(float delta) => Math.Clamp(delta, -MaxMoodDelta, MaxMoodDelta);
    public static float ClampCueIntensity(float intensity) => Math.Clamp(intensity, 0f, 1f);
    public static string TruncateBark(string line) =>
        line.Length <= MaxBarkLength ? line : line.Substring(0, MaxBarkLength);
}