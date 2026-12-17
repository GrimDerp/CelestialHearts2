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
