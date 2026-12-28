// systems/Saves/SaveSlotMetadata.cs
using System;

namespace CelestialHearts2.Systems.Saves;

/// <summary>
/// Lightweight header read from user://saves/&lt;slot_id&gt;.json without parsing
/// full world state, used to populate SaveSlotItem.tscn in MainMenu and Pause.
/// </summary>
public sealed class SaveSlotMetadata
{
    public required string SlotId { get; init; }          // e.g., "autosave", "slot_01"
    public required string DisplayTitle { get; init; }    // e.g., "KEEL-0 // Home World"
    public required string ShipCodename { get; init; }    // Resolved via ShipAiFactory
    public required string ZoneId { get; init; }          // e.g., "origin_planet"
    public required string ZoneName { get; init; }        // e.g., "Home World"
    public required int WorldSeed { get; init; }
    public required int SchemaVersion { get; init; }
    public required DateTime SavedAtUtc { get; init; }
    public required TimeSpan PlayTime { get; init; }
    public string? ThumbnailPath { get; init; }           // e.g., "user://saves/slot_01.png"
    public bool IsAutoSave { get; init; }
    public bool UsedBackupRecovery { get; init; }         // True if loaded from .bak
}
