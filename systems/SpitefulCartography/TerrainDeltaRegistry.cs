using Godot;
using System.Collections.Generic;
using CelestialHearts2.Systems.Audio;
using CelestialHearts2.Systems.SpitefulCartography;

namespace SpitefulCartography;

public enum EditOp { Carve, Fill, Flatten }

public sealed record TerrainEditStamp(
    Vector3 WorldCenter,
    float Radius,
    float Strength, // Positive = carve air, Negative = add stone
    EditOp Operation
);

public sealed class TerrainDeltaRegistry
{
    private readonly Dictionary<Vector2I, List<TerrainEditStamp>> _chunkStamps = new();
    private readonly Dictionary<Vector2I, Rect2I> _dirtyRects = new();

    /// <summary>Authoritative anchor-protection, tool-tier, and hazard-telegraph guardrails.</summary>
    public TerrainGuardrailCore Guardrails { get; } = new();

    /// <summary>Monotonically incremented on every edit stamp for off-thread snapshot validation.</summary>
    public long Version { get; private set; }

    public IReadOnlyCollection<Vector2I> DirtyChunks => _dirtyRects.Keys;

    public bool HasDirtyRect(Vector2I cell) => _dirtyRects.ContainsKey(cell);

    public bool TryConsumeDirtyRect(Vector2I cell, out Rect2I localRect)
    {
        if (!_dirtyRects.TryGetValue(cell, out localRect))
            return false;

        _dirtyRects.Remove(cell);
        return true;
    }

    public void ClearDirty(Vector2I cell) => _dirtyRects.Remove(cell);

    public void MarkDirty(Vector2I cell, Rect2I localRect) => _dirtyRects[cell] = localRect;

    public IEnumerable<Vector2I> ApplyStamp(TerrainEditStamp stamp, float chunkWorldSize)
    {
        Version++;
        int maxIdx = Mathf.Max(1, Mathf.CeilToInt(chunkWorldSize));

        // Find every chunk whose XZ bounds overlap the stamp's sphere
        int minX = Mathf.FloorToInt((stamp.WorldCenter.X - stamp.Radius) / chunkWorldSize);
        int maxX = Mathf.FloorToInt((stamp.WorldCenter.X + stamp.Radius) / chunkWorldSize);
        int minZ = Mathf.FloorToInt((stamp.WorldCenter.Z - stamp.Radius) / chunkWorldSize);
        int maxZ = Mathf.FloorToInt((stamp.WorldCenter.Z + stamp.Radius) / chunkWorldSize);

        for (int cx = minX; cx <= maxX; cx++)
        {
            for (int cz = minZ; cz <= maxZ; cz++)
            {
                var cell = new Vector2I(cx, cz);
                if (!_chunkStamps.TryGetValue(cell, out var list))
                {
                    list = new List<TerrainEditStamp>();
                    _chunkStamps[cell] = list;
                }
                list.Add(stamp);

                // Record clamped chunk-local dirty Rect2I so dormant chunks are skipped.
                float originX = cx * chunkWorldSize;
                float originZ = cz * chunkWorldSize;
                int lx0 = Mathf.Clamp(Mathf.FloorToInt(stamp.WorldCenter.X - stamp.Radius - originX), 0, maxIdx);
                int lz0 = Mathf.Clamp(Mathf.FloorToInt(stamp.WorldCenter.Z - stamp.Radius - originZ), 0, maxIdx);
                int lx1 = Mathf.Clamp(Mathf.CeilToInt(stamp.WorldCenter.X + stamp.Radius - originX), 0, maxIdx);
                int lz1 = Mathf.Clamp(Mathf.CeilToInt(stamp.WorldCenter.Z + stamp.Radius - originZ), 0, maxIdx);
                var stampRect = new Rect2I(lx0, lz0, Mathf.Max(1, lx1 - lx0), Mathf.Max(1, lz1 - lz0));

                if (_dirtyRects.TryGetValue(cell, out var existing))
                    _dirtyRects[cell] = existing.Merge(stampRect);
                else
                    _dirtyRects[cell] = stampRect;

                yield return cell; // Tell SpitefulCartographer to remesh this chunk
            }
        }
    }

    public IReadOnlyList<TerrainEditStamp> GetStampsForChunk(Vector2I cell) =>
        _chunkStamps.TryGetValue(cell, out var list) ? list : System.Array.Empty<TerrainEditStamp>();

    /// <summary>
    /// Material-aware edit gate: checks Hardness / Destructibility from the zone's PaletteData.Materials
    /// before recording a Carve/Fill stamp. Per-voxel storage stays a single compact index.
    /// </summary>
    public bool TryApplyStampWithMaterial(
        TerrainEditStamp stamp,
        float chunkWorldSize,
        IReadOnlyList<MaterialEntry> materials,
        int targetPaletteIndex,
        out float effectiveStrength)
    {
        var entry = PaletteMaterialTable.GetSafe(materials, targetPaletteIndex);
        if (stamp.Operation == EditOp.Carve && !PaletteMaterialTable.CanBreak(entry, stamp.Strength, out effectiveStrength))
            return false;

        effectiveStrength = stamp.Operation == EditOp.Carve
            ? stamp.Strength / System.MathF.Max(0.25f, entry.Hardness)
            : stamp.Strength;

        var scaled = stamp with { Strength = effectiveStrength };
        foreach (var _ in ApplyStamp(scaled, chunkWorldSize))
        {
            // Materialize iterator so stamps register immediately.
        }
        return true;
    }

    /// <summary>
    /// Authoritative guardrail entry point: validates protected anchors, Indestructible tiers,
    /// and toolTier BEFORE committing any stamp, and publishes StarLight telegraph/breach events.
    /// </summary>
    public TerrainEditOutcome TryApplyDelta(
        TerrainEditStamp stamp,
        float chunkWorldSize,
        IReadOnlyList<MaterialEntry> materials,
        int targetPaletteIndex,
        int toolTier = 0,
        string siteId = "")
    {
        var entry = PaletteMaterialTable.GetSafe(materials, targetPaletteIndex);
        bool isCarve = stamp.Operation == EditOp.Carve;
        var outcome = Guardrails.EvaluateEdit(
            stamp.WorldCenter.X,
            stamp.WorldCenter.Y,
            stamp.WorldCenter.Z,
            stamp.Radius,
            stamp.Strength,
            toolTier,
            entry,
            isCarve);

        if (outcome.Result != DeltaResult.Applied)
        {
            var blockedEvt = new TerrainTelegraphEvent(
                stamp.WorldCenter.X,
                stamp.WorldCenter.Y,
                stamp.WorldCenter.Z,
                outcome.Result.ToString(),
                TerrainStatusFlags.None,
                1.0f,
                outcome.BlockedById);
            StarLight.Instance?.Publish(StarLight.TopicTerrainTelegraph, blockedEvt);
            Guardrails.NotifyTelegraph(blockedEvt);
            StarLight.Instance?.EmitAction(
                $"terrain.telegraph.{blockedEvt.Kind}",
                nameof(TerrainGuardrailCore),
                TerrainGuardrailCore.BuildTelegraphActionContext(blockedEvt));
            return outcome;
        }

        var scaled = stamp with { Strength = outcome.EffectiveStrength };
        foreach (var _ in ApplyStamp(scaled, chunkWorldSize))
        {
            // Materialize iterator so stamps & dirty rects commit immediately.
        }

        if (outcome.TriggeredHazard != TerrainStatusFlags.None)
        {
            var hazardEvt = new TerrainTelegraphEvent(
                stamp.WorldCenter.X,
                stamp.WorldCenter.Y,
                stamp.WorldCenter.Z,
                "hazard_exposed",
                outcome.TriggeredHazard,
                1.0f,
                siteId);
            StarLight.Instance?.Publish(StarLight.TopicTerrainTelegraph, hazardEvt);
            Guardrails.NotifyTelegraph(hazardEvt);
            StarLight.Instance?.EmitAction(
                $"terrain.telegraph.{hazardEvt.Kind}",
                nameof(TerrainGuardrailCore),
                TerrainGuardrailCore.BuildTelegraphActionContext(hazardEvt));
        }

        if (isCarve)
        {
            var bus = (Engine.GetMainLoop() as SceneTree)?.Root?.GetNodeOrNull<StarLight>("StarLight");
            bus?.Publish(
                "terrain.carved",
                new TerrainCarveEvent(stamp.WorldCenter, entry.PhysicalType, stamp.Radius));
            bus?.Publish(
                StarLight.TopicTerrainBreach,
                new TerrainTelegraphEvent(
                    stamp.WorldCenter.X,
                    stamp.WorldCenter.Y,
                    stamp.WorldCenter.Z,
                    "wall_breached",
                    TerrainStatusFlags.Exposed,
                    0.8f,
                    siteId));
        }

        return outcome;
    }

    /// <summary>
    /// Flushes temporary stamps and dirty rects for the given cells (e.g. timed trial retry or Anchor Recall).
    /// </summary>
    public void ResetDeltasForCells(IEnumerable<Vector2I> cells)
    {
        if (cells == null) return;
        Version++;
        foreach (var cell in cells)
        {
            _chunkStamps.Remove(cell);
            _dirtyRects.Remove(cell);
        }
    }

    /// <summary>Safe material metadata lookup for surface friction, footstep VFX, and debris inheritance.</summary>
    public static MaterialEntry QueryMaterial(IReadOnlyList<MaterialEntry> materials, int paletteIndex) =>
        PaletteMaterialTable.GetSafe(materials, paletteIndex);
}
