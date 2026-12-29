using Godot;
using System.Collections.Generic;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.SpitefulCartography;

public partial class SkylineScatter : Node3D
{
    private class ScatterSlot
    {
        public int Index;
        public MeshInstance3D Box;
        public OmniLight3D Beacon;
        public bool InUse;
    }

    [Export] public int PoolSize { get; set; } = 64;
    [Export] public float SpawnRadius { get; set; } = 128f;
    [Export] public float RecycleRadius { get; set; } = 256f;
    [Export] public float ScatterCellSize { get; set; } = 64f;
    [Export(PropertyHint.Range, "0.05,1.0,0.05")] public float SpawnChance { get; set; } = 0.69f;

    /// <summary>Optional terrain height lookup (x, z) -> y so structures sit flush on hills.</summary>
    public System.Func<float, float, float> SampleTerrainHeight { get; set; }

    /// <summary>Node whose position drives the skyline (ship during intro, pilot after).</summary>
    public Node3D Target { get; set; }

    private readonly List<ScatterSlot> _pool = new();
    private readonly Dictionary<Vector2I, ScatterSlot> _active = new();
    private readonly List<(Vector2I cell, float distSq)> _candidates = new();
    private int _worldSeed;
    private string _zoneId;

    public override void _Ready()
    {
        var zone = ZoneManager.Instance.CurrentZone;
        if (zone == null)
        {
            GD.PushWarning("SkylineScatter: no current zone, skipping skyline.");
            return;
        }

        _worldSeed = ZoneManager.Instance.WorldSeed;
        _zoneId = zone.Id;

        var palette = PixelPaletteForge.ForZone(_worldSeed, _zoneId);

        for (int i = 0; i < PoolSize; i++)
        {
            var box = new MeshInstance3D();
            box.Mesh = new BoxMesh();
            box.MaterialOverride = CreateBeaconMaterial(palette.Colors[8 + (i % 4)]);
            AddChild(box);

            var beacon = new OmniLight3D
            {
                LightColor = palette.Colors[8 + (i % 4)],
                LightEnergy = 8f,
                LightSize = 3f,
                ShadowEnabled = false,
                DistanceFadeEnabled = true,
            };
            box.AddChild(beacon);

            box.Visible = false;
            _pool.Add(new ScatterSlot { Index = i, Box = box, Beacon = beacon, InUse = false });
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Target == null || !Target.IsInsideTree())
            return;

        Vector3 pos = Target.GlobalPosition;
        Vector2 posXZ = pos.XZ();
        int targetCellX = Mathf.FloorToInt(pos.X / ScatterCellSize);
        int targetCellY = Mathf.FloorToInt(pos.Z / ScatterCellSize);

        // 1. Recycle far cells first so slots free up immediately as you move
        var toRelease = new List<Vector2I>();
        foreach (var kvp in _active)
        {
            Vector2 cellCenter = new Vector2((kvp.Key.X + 0.5f) * ScatterCellSize, (kvp.Key.Y + 0.5f) * ScatterCellSize);
            if (posXZ.DistanceTo(cellCenter) > RecycleRadius)
                toRelease.Add(kvp.Key);
        }
        foreach (var cell in toRelease)
            ReleaseScatter(cell);

        // 2. Gather candidate cells within SpawnRadius and sort closest-first (prevents NW corner bias)
        _candidates.Clear();
        int windowRadius = Mathf.CeilToInt(SpawnRadius / ScatterCellSize) + 1;
        float spawnRadiusSq = SpawnRadius * SpawnRadius;

        for (int dx = -windowRadius; dx <= windowRadius; dx++)
        {
            for (int dy = -windowRadius; dy <= windowRadius; dy++)
            {
                var cell = new Vector2I(targetCellX + dx, targetCellY + dy);
                if (_active.ContainsKey(cell))
                    continue;

                Vector2 cellCenter = new Vector2((cell.X + 0.5f) * ScatterCellSize, (cell.Y + 0.5f) * ScatterCellSize);
                float distSq = posXZ.DistanceSquaredTo(cellCenter);
                if (distSq <= spawnRadiusSq)
                    _candidates.Add((cell, distSq));
            }
        }

        _candidates.Sort((a, b) => a.distSq.CompareTo(b.distSq));

        foreach (var (cell, _) in _candidates)
        {
            if (!HasFreeSlot())
                break;
            EnsureScatter(cell);
        }
    }

    private void EnsureScatter(Vector2I cell)
    {
        if (_active.ContainsKey(cell))
            return;

        int cellSeed = TracerySeedRegistry.Derive(_worldSeed, "scatter:" + _zoneId + ":" + cell.X + ":" + cell.Y);
        var rng = new RandomNumberGenerator();
        rng.Seed = (uint)(cellSeed & 0x7FFFFFFF);

        // Roll density BEFORE claiming a pool slot so skipped cells never leak slots!
        if (rng.Randf() > SpawnChance)
            return;

        var slot = ClaimFreeSlot();
        if (slot == null)
            return;

        float halfCell = ScatterCellSize * 0.5f;

        // Map cell hash to FeatureKind distribution: ambient 20%, ruins/shrines 40%, dungeons/fortresses 40%
        int featureKind = rng.RandiRange(0, 9); // Simulate FeatureKind distribution
        float baseScale;
        switch (featureKind)
        {
            case 0 or 1: baseScale = rng.RandfRange(2.0f, 7.0f); break;   // AmbientRock/Pillar (small)
            case 2 or 3 or 4: baseScale = rng.RandfRange(8.0f, 18.0f); break; // Ruins/Temple/Citadel (medium)
            case 5 or 6: baseScale = rng.RandfRange(12.0f, 24.0f); break; // Shrine/Monument (large)
            case 7 or 8: baseScale = rng.RandfRange(16.0f, 30.0f); break; // Dungeon/Fortress (huge)
            default: baseScale = rng.RandfRange(5.0f, 15.0f); break;
        }

        float width = baseScale * rng.RandfRange(0.8f, 1.2f);
        float depth = baseScale * rng.RandfRange(0.8f, 1.2f);
        float height = baseScale * rng.RandfRange(1.2f, 1.6f);
		float sink = Mathf.Max(0.8f, Mathf.Min(width, depth) * 0.25f);

        float worldX = (cell.X + 0.5f) * ScatterCellSize + rng.RandfRange(-halfCell + width * 0.5f, halfCell - width * 0.5f);
        float worldZ = (cell.Y + 0.5f) * ScatterCellSize + rng.RandfRange(-halfCell + depth * 0.5f, halfCell - depth * 0.5f);
        float groundY = SampleTerrainHeight?.Invoke(worldX, worldZ) ?? 4.0f;

		slot.Box.Scale = new Vector3(width, height, depth);
		slot.Box.Position = new Vector3(worldX, groundY + height * 0.5f - sink, worldZ);
		slot.Box.Rotation = new Vector3(0f, rng.RandfRange(0f, Mathf.Tau), 0f);
		// Beacon is a child of the scaled Box, so local Y=0.5 is the top face.
		slot.Beacon.Position = new Vector3(0f, 0.5f + (1f / Mathf.Max(height, 0.1f)), 0f);

        slot.Box.Visible = true;
        _active[cell] = slot;

        // Read-only herringbone Wang tile log (no layout mutation yet).
        HerringboneTileInfo hb = HerringboneTileSelector.GetTileForCell(_worldSeed, _zoneId, cell);
        GD.Print($"[Herringbone] cell={cell} origin={hb.Origin} orient={hb.Orientation} half={hb.HalfIndex} edges(N:{hb.NorthEdgeA}/{hb.NorthEdgeB} S:{hb.SouthEdgeA}/{hb.SouthEdgeB} W:{hb.WestEdgeA}/{hb.WestEdgeB} E:{hb.EastEdgeA}/{hb.EastEdgeB})");
    }

    private void ReleaseScatter(Vector2I cell)
    {
        if (!_active.TryGetValue(cell, out var slot))
            return;

        _active.Remove(cell);
        slot.Box.Visible = false;
        slot.InUse = false;
    }

    private bool HasFreeSlot()
    {
        for (int i = 0; i < _pool.Count; i++)
            if (!_pool[i].InUse) return true;
        return false;
    }

    private ScatterSlot ClaimFreeSlot()
    {
        for (int i = 0; i < _pool.Count; i++)
        {
            if (!_pool[i].InUse)
            {
                _pool[i].InUse = true;
                return _pool[i];
            }
        }
        return null;
    }

    private static StandardMaterial3D CreateBeaconMaterial(Color accent)
    {
        return new StandardMaterial3D
        {
            AlbedoColor = new Color(0.1f, 0.1f, 0.12f),
            EmissionEnabled = true,
            Emission = accent * 0.6f,
            EmissionEnergyMultiplier = 1.5f,
        };
}
}

// Previous version (commented for reference):
/*
using Godot;
using System.Collections.Generic;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// SkylineManager-style scatter: a fixed pool of beacon structures (box mesh +
/// accent PointLight) placed on a seeded per-cell grid around the target. Cells
/// inside spawn radius get a structure; cells beyond recycle radius release it back
/// to the pool. Deterministic per cell, so the skyline is stable while you stand still.
/// </summary>
public partial class SkylineScatter : Node3D
{
private struct ScatterSlot
{
public MeshInstance3D Box;
public OmniLight3D Beacon;
public bool InUse;
}

[Export] public int PoolSize { get; set; } = 24;
[Export] public float SpawnRadius { get; set; } = 128f;
[Export] public float RecycleRadius { get; set; } = 256f;
[Export] public float ScatterCellSize { get; set; } = 32f;

/// <summary>Node whose position drives the skyline (ship during intro, pilot after).</summary>
public Node3D Target { get; set; }

private readonly List<ScatterSlot> _pool = new();
private readonly Dictionary<Vector2I, ScatterSlot> _active = new();
private int _worldSeed;
private string _zoneId;

public override void _Ready()
{
var zone = ZoneManager.Instance.CurrentZone;
if (zone == null)
{
GD.PushWarning("SkylineScatter: no current zone, skipping skyline.");
return;
}

_worldSeed = ZoneManager.Instance.WorldSeed;
_zoneId = zone.Id;

var palette = PixelPaletteForge.ForZone(_worldSeed, _zoneId);

for (int i = 0; i < PoolSize; i++)
{
var box = new MeshInstance3D();
box.Mesh = new BoxMesh();
box.MaterialOverride = CreateBeaconMaterial(palette.Colors[8 + (i % 4)]);
AddChild(box);

// Beacons are accent-only: no shadows, modest energy. PointLights are
// expensive in Godot 3D, so the pool stays small by design.
var beacon = new OmniLight3D
{
LightColor = palette.Colors[8 + (i % 4)],
LightEnergy = 8f,
LightSize = 3f,
ShadowEnabled = false,
DistanceFadeEnabled = true,
};
box.AddChild(beacon);

box.Visible = false;
_pool.Add(new ScatterSlot { Box = box, Beacon = beacon, InUse = false });
}
}

public override void _PhysicsProcess(double delta)
{
if (Target == null || !Target.IsInsideTree())
return;

Vector3 pos = Target.GlobalPosition;
int targetCellX = Mathf.FloorToInt(pos.X / ScatterCellSize);
int targetCellY = Mathf.FloorToInt(pos.Z / ScatterCellSize);

int windowRadius = Mathf.CeilToInt(RecycleRadius / ScatterCellSize) + 1;

for (int dx = -windowRadius; dx <= windowRadius; dx++)
{
for (int dy = -windowRadius; dy <= windowRadius; dy++)
{
var cell = new Vector2I(targetCellX + dx, targetCellY + dy);
float distToCenter = pos.XZ().DistanceTo(new Vector2(cell.X * ScatterCellSize, cell.Y * ScatterCellSize));

if (distToCenter < SpawnRadius)
EnsureScatter(cell);
else if (distToCenter > RecycleRadius && _active.ContainsKey(cell))
ReleaseScatter(cell);
}
}
}

private void EnsureScatter(Vector2I cell)
{
if (_active.ContainsKey(cell))
return;

int slotIndex = GetFreeSlot();
if (slotIndex < 0)
return; // Pool exhausted: skyline is best-effort, not a promise.

int cellSeed = TracerySeedRegistry.Derive(_worldSeed, "scatter:" + _zoneId + ":" + cell.X + ":" + cell.Y);
var rng = new RandomNumberGenerator();
rng.Seed = (uint)(cellSeed & 0x7FFFFFFF);

// Not every cell gets a structure: ~64% density keeps the skyline airy.
if (rng.Randf() > 0.64f)
return;

float halfCell = ScatterCellSize * 0.5f;
float width = rng.RandfRange(1f, 8f);
float depth = rng.RandfRange(1f, 8f);
float height = rng.RandfRange(2f, 12f);

var boxMesh = (BoxMesh)_pool[slotIndex].Box.Mesh;
boxMesh.Size = new Vector3(width, height, depth);

// Place within the cell, offset from center so beacons don't sit on grid lines.
float ox = rng.RandfRange(-halfCell + width * 0.5f, halfCell - width * 0.5f);
float oz = rng.RandfRange(-halfCell + depth * 0.5f, halfCell - depth * 0.5f);
_pool[slotIndex].Box.Position = new Vector3(
cell.X * ScatterCellSize + ox,
height * 0.5f,
cell.Y * ScatterCellSize + oz
);

// Beacon floats a touch above the box top: a light in the sky, not in the wall.
_pool[slotIndex].Beacon.Position = new Vector3(0, height * 0.5f + 1f, 0);

_pool[slotIndex].Box.Visible = true;
_active[cell] = _pool[slotIndex];
}

private void ReleaseScatter(Vector2I cell)
{
if (!_active.TryGetValue(cell, out var slot))
return;

_active.Remove(cell);
slot.Box.Visible = false;
}

private int GetFreeSlot()
{
for (int i = 0; i < _pool.Count; i++)
{
if (!_pool[i].InUse)
{
var slot = _pool[i];
slot.InUse = true;
_pool[i] = slot;
return i;
}
}
return -1;
}

private static StandardMaterial3D CreateBeaconMaterial(Color accent)
{
// Emission carries the beacon color through the dark; albedo stays dim so
// the box reads as silhouette with a glow, not as a lit cube.
var material = new StandardMaterial3D
{
AlbedoColor = new Color(0.1f, 0.1f, 0.12f),
EmissionEnabled = true,
Emission = accent * 0.6f,
EmissionEnergyMultiplier = 1.5f,
};
return material;
}
}
*/

