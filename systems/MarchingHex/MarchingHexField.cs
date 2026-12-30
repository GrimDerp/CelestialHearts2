// Drop-in path: res://systems/MarchingHex/MarchingHexField.cs
// CelestialHearts2 — Godot 4.7.2 C# (.NET 8), zero extra NuGet packages.

using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.SpitefulCartography;

namespace CelestialHearts2.Systems.MarchingHex;

/// <summary>
/// Streaming marching-hex surface field modeled after SpitefulCartography.SpitefulCartographer.
/// Uses active/recycle hex radii, a per-frame cell build budget, and pooled MeshInstance3D slots
/// to generate deterministic marching-triangle hex meshes around CubeController.
/// Compatible with rydia_surface.gdshader / PainterAdeptRydia material assignment.
/// </summary>
[GlobalClass]
public partial class MarchingHexField : Node3D
{
    [ExportGroup("Streaming Window")]
    [Export] public NodePath TargetPath { get; set; } = new();
    [Export] public int ActiveRadiusHex { get; set; } = 4;
    [Export] public int RecycleRadiusHex { get; set; } = 6;
    [Export] public int MaxCellsBuiltPerFrame { get; set; } = 4;
    [Export] public float HexRadiusMeters { get; set; } = HexCoord.DefaultRadiusMeters;

    [ExportGroup("Surface Synthesis (Deterministic)")]
    [Export] public ulong WorldSeed { get; set; } = 133742UL;
    [Export] public float VerticalOffsetMeters { get; set; } = -100.0f; // Offset below existing non-hex terrain
    [Export] public float ElevationScaleMeters { get; set; } = 0.65f;
    [Export] public float SkirtDepthMeters { get; set; } = 1.6f;
    [Export] public float WaveAmplitudeMeters { get; set; } = 0.22f;
    [Export] public float WaveSpeed { get; set; } = 1.4f;
    [Export] public bool AnimateMarchingWave { get; set; } = true;
    [Export] public bool CreateCollisionShapes { get; set; } = true;

    [ExportGroup("Shader / Material Compatibility")]
    [Export] public Material? SurfaceMaterialOverride { get; set; }
    [Export] public string SurfaceShaderPath { get; set; } = "res://shaders/rydia_surface.gdshader";

    private sealed class HexCellSlot
    {
        public required MeshInstance3D MeshNode { get; init; }
        public StaticBody3D? ColliderBody { get; init; }
        public CollisionShape3D? ColliderShape { get; init; }
        public HexCoord? AssignedHex { get; set; }
    }

    private Node3D? _target;
    private Material? _sharedMaterial;
    private HexCoord _lastCenterHex = new(int.MinValue / 2, int.MinValue / 2);
    private float _elapsedTime;

    private readonly Dictionary<HexCoord, HexCellSlot> _activeCells = new();
    private readonly Queue<HexCellSlot> _freeSlots = new();
    private readonly Queue<HexCoord> _buildQueue = new();
    private readonly HashSet<HexCoord> _queuedSet = new();

    public int ActiveCellCount => _activeCells.Count;
    public int PooledSlotCount => _freeSlots.Count;

    public override void _Ready()
    {
        ClampTuning();
        if (!TargetPath.IsEmpty)
        {
            _target = GetNodeOrNull<Node3D>(TargetPath);
        }

        _sharedMaterial = ResolveSurfaceMaterial();
        RefreshStreamWindow(forceCenterUpdate: true);
    }

    public override void _Process(double delta)
    {
        _elapsedTime += (float)delta;

        RefreshStreamWindow(forceCenterUpdate: false);
        ProcessBuildBudget();

        if (AnimateMarchingWave)
        {
            UpdateMarchingWaveOffsets();
        }
    }

    private void RefreshStreamWindow(bool forceCenterUpdate)
    {
        Vector3 anchorPos = _target is not null && IsInstanceValid(_target) ? _target.GlobalPosition : GlobalPosition;
        HexCoord center = HexCoord.FromWorld(anchorPos, HexRadiusMeters);

        if (!forceCenterUpdate && center == _lastCenterHex)
        {
            return;
        }

        _lastCenterHex = center;
        int recycleRadius = Math.Max(RecycleRadiusHex, ActiveRadiusHex + 1);

        // Recycle distant slots back into the pool.
        List<HexCoord>? toRecycle = null;
        foreach (var kvp in _activeCells)
        {
            if (kvp.Key.DistanceTo(center) > recycleRadius)
            {
                toRecycle ??= new List<HexCoord>();
                toRecycle.Add(kvp.Key);
            }
        }

        if (toRecycle is not null)
        {
            foreach (HexCoord hex in toRecycle)
            {
                RecycleSlot(hex);
            }
        }

        // Queue missing rings inside ActiveRadiusHex, nearest-first.
        for (int r = 0; r <= ActiveRadiusHex; r++)
        {
            foreach (HexCoord coord in center.Ring(r))
            {
                if (_activeCells.ContainsKey(coord) || _queuedSet.Contains(coord))
                {
                    continue;
                }

                _queuedSet.Add(coord);
                _buildQueue.Enqueue(coord);
            }
        }
    }

    private void ProcessBuildBudget()
    {
        int built = 0;
        int budget = Math.Max(1, MaxCellsBuiltPerFrame);

        while (built < budget && _buildQueue.Count > 0)
        {
            HexCoord coord = _buildQueue.Dequeue();
            _queuedSet.Remove(coord);

            if (_activeCells.ContainsKey(coord))
            {
                continue;
            }

            if (coord.DistanceTo(_lastCenterHex) > Math.Max(RecycleRadiusHex, ActiveRadiusHex + 1))
            {
                continue;
            }

            HexCellSlot slot = AcquireSlot();
            PopulateHexSlot(slot, coord);
            _activeCells[coord] = slot;
            built++;
        }
    }

    public void ClampTuning()
    {
        HexRadiusMeters = Mathf.Max(0.5f, HexRadiusMeters);
        ElevationScaleMeters = Mathf.Max(0.0f, ElevationScaleMeters);
        SkirtDepthMeters = Mathf.Max(0.1f, SkirtDepthMeters);
        ActiveRadiusHex = Math.Max(1, ActiveRadiusHex);
        RecycleRadiusHex = Math.Max(ActiveRadiusHex + 1, RecycleRadiusHex);
    }

    /// <summary>Rebuilds all currently active hex cell meshes/colliders after live parameter tuning.</summary>
    public void RebuildVisibleHexes()
    {
        ClampTuning();
        RefreshStreamWindow(forceCenterUpdate: true);
        ProcessBuildBudget();
        var activeCoords = new List<HexCoord>(_activeCells.Keys);
        foreach (var coord in activeCoords)
        {
            if (_activeCells.TryGetValue(coord, out var slot))
                PopulateHexSlot(slot, coord);
        }
    }

    private void UpdateMarchingWaveOffsets()
    {
        float t = _elapsedTime * WaveSpeed;
        HexCoord currentHex = _target != null && IsInstanceValid(_target)
            ? HexCoord.FromWorld(_target.GlobalPosition, HexRadiusMeters)
            : _lastCenterHex;

        foreach (var kvp in _activeCells)
        {
            HexCoord hex = kvp.Key;
            bool isUnderTarget = hex == currentHex;
            float baseY = SampleDeterministicElevation(hex);
            float phase = (hex.Q * 0.65f + hex.R * 0.45f) + t;
            float lift = isUnderTarget ? (0.12f + Mathf.Sin(_elapsedTime * 5.0f) * 0.04f) : 0f;
            float y = SampleDeterministicElevation(hex) + VerticalOffsetMeters + Mathf.Sin(phase) * WaveAmplitudeMeters + lift;

            Vector3 pos = hex.ToWorld(HexRadiusMeters, y);
            kvp.Value.MeshNode.Position = pos;
            if (kvp.Value.MeshNode.MaterialOverride is ShaderMaterial)
                kvp.Value.MeshNode.SetInstanceShaderParameter("palette_shift", isUnderTarget ? 7.0f : 0.0f);
            if (kvp.Value.ColliderBody is not null)
            {
                kvp.Value.ColliderBody.Position = pos;
            }
        }
    }

    private bool _arenaActive = true;

    public bool AreCollidersDisabled => !_arenaActive;

    /// <summary>
    /// Enables or disables both visuals and physics colliders on all active/pooled hex slots.
    /// Keeps embedded battle arenas from creating invisible platforms at spawn while idle.
    /// </summary>
    public void SetArenaActive(bool active)
    {
        _arenaActive = active;
        Visible = active;
        foreach (var slot in _activeCells.Values)
            ApplySlotActiveState(slot, active);
        foreach (var slot in _freeSlots)
            ApplySlotActiveState(slot, false);
    }

    private static void ApplySlotActiveState(HexCellSlot slot, bool active)
    {
        if (slot.MeshNode != null && IsInstanceValid(slot.MeshNode))
            slot.MeshNode.Visible = active;
        if (slot.ColliderShape != null && IsInstanceValid(slot.ColliderShape))
            slot.ColliderShape.Disabled = !active;
        if (slot.ColliderBody != null && IsInstanceValid(slot.ColliderBody))
            slot.ColliderBody.CollisionLayer = active ? 1u : 0u;
    }

    private HexCellSlot AcquireSlot()
    {
        if (_freeSlots.Count > 0)
        {
            HexCellSlot recycled = _freeSlots.Dequeue();
            ApplySlotActiveState(recycled, _arenaActive);
            return recycled;
        }

        var meshNode = new MeshInstance3D
        {
            MaterialOverride = _sharedMaterial,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.On
        };
        AddChild(meshNode);

        StaticBody3D? body = null;
        CollisionShape3D? shape = null;
        if (CreateCollisionShapes)
        {
            body = new StaticBody3D();
            shape = new CollisionShape3D();
            body.AddChild(shape);
            AddChild(body);
        }

        var slot = new HexCellSlot
        {
            MeshNode = meshNode,
            ColliderBody = body,
            ColliderShape = shape
        };
        if (!_arenaActive)
            ApplySlotActiveState(slot, false);
        return slot;
    }

    private void RecycleSlot(HexCoord coord)
    {
        if (!_activeCells.Remove(coord, out HexCellSlot? slot))
        {
            return;
        }

        slot.AssignedHex = null;
        slot.MeshNode.Visible = false;
        if (slot.ColliderShape is not null)
        {
            slot.ColliderShape.Disabled = true;
        }
        _freeSlots.Enqueue(slot);
    }

    private void PopulateHexSlot(HexCellSlot slot, HexCoord coord)
    {
        slot.AssignedHex = coord;
        slot.MeshNode.Name = $"Hex_{coord.Q}_{coord.R}";

        ArrayMesh mesh = BuildMarchingTriangleHexMesh(coord);
        slot.MeshNode.Mesh = mesh;

        Vector3 worldPos = coord.ToWorld(HexRadiusMeters, SampleDeterministicElevation(coord) + VerticalOffsetMeters);
        slot.MeshNode.Position = worldPos;

        if (slot.ColliderBody is not null && slot.ColliderShape is not null)
        {
            slot.ColliderBody.Name = $"HexBody_{coord.Q}_{coord.R}";
            slot.ColliderBody.Position = worldPos;
            slot.ColliderShape.Shape = mesh.CreateTrimeshShape();
        }
    }

    private ArrayMesh BuildMarchingTriangleHexMesh(HexCoord coord)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        ulong h = coord.HashWithSeed(WorldSeed);
        float centerTilt = ((h & 0xFFUL) / 255f - 0.5f) * ElevationScaleMeters * 0.35f;

        Vector3 center = new(0f, centerTilt, 0f);
        Vector2 centerUv = new(0.5f, 0.5f);

        // Build 6 faceted marching-triangle wedges with subtle deterministic height offsets.
        for (int i = 0; i < 6; i++)
        {
            float a0 = Mathf.DegToRad(60f * i - 30f);
            float a1 = Mathf.DegToRad(60f * (i + 1) - 30f);

            float h0 = SampleVertexJitter(coord, i);
            float h1 = SampleVertexJitter(coord, (i + 1) % 6);

            Vector3 v0 = new(Mathf.Cos(a0) * HexRadiusMeters, h0, Mathf.Sin(a0) * HexRadiusMeters);
            Vector3 v1 = new(Mathf.Cos(a1) * HexRadiusMeters, h1, Mathf.Sin(a1) * HexRadiusMeters);

            // Godot front-facing winding is CW when viewed from +Y: (center, v0, v1) with a0 < a1.
            // Cross product (v1 - center) x (v0 - center) points +Y in right-handed space.
            Vector3 normal = (v1 - center).Cross(v0 - center).Normalized();
            if (normal.Y < 0f)
                normal = -normal;

            float paletteU = ((h >> ((i * 5) % 48)) & 0x7UL) / 7f;
            Color vertexColor = new(paletteU, 0.5f, 1.0f, 1.0f);

            st.SetNormal(normal);
            st.SetColor(vertexColor);
            st.SetUV(centerUv);
            st.AddVertex(center);

            st.SetNormal(normal);
            st.SetColor(vertexColor);
            st.SetUV(new Vector2(0.5f + Mathf.Cos(a0) * 0.5f, 0.5f + Mathf.Sin(a0) * 0.5f));
            st.AddVertex(v0);

            st.SetNormal(normal);
            st.SetColor(vertexColor);
            st.SetUV(new Vector2(0.5f + Mathf.Cos(a1) * 0.5f, 0.5f + Mathf.Sin(a1) * 0.5f));
            st.AddVertex(v1);

            // Vertical rim skirt along each outer hex edge (CW outward winding) so tiles read solid.
            float skirtDepth = Mathf.Max(0.1f, SkirtDepthMeters);
            Vector3 b0 = new(v0.X, v0.Y - skirtDepth, v0.Z);
            Vector3 b1 = new(v1.X, v1.Y - skirtDepth, v1.Z);
            Vector3 edgeMid = (v0 + v1) * 0.5f;
            Vector3 sideN = (v1 - v0).Cross(Vector3.Down).Normalized();
            if (sideN.Dot(new Vector3(edgeMid.X, 0f, edgeMid.Z)) < 0f)
                sideN = -sideN;
            Color skirtColor = vertexColor.Darkened(0.28f);

            // Triangle 1: v0 -> b0 -> b1 (or flipped to match outward sideN)
            Vector3 triN = (b1 - v0).Cross(b0 - v0);
            if (triN.Dot(sideN) >= 0f)
            {
                AddSkirtVertex(st, v0, sideN, skirtColor, new Vector2(0f, 0f));
                AddSkirtVertex(st, b0, sideN, skirtColor, new Vector2(0f, 1f));
                AddSkirtVertex(st, b1, sideN, skirtColor, new Vector2(1f, 1f));

                AddSkirtVertex(st, v0, sideN, skirtColor, new Vector2(0f, 0f));
                AddSkirtVertex(st, b1, sideN, skirtColor, new Vector2(1f, 1f));
                AddSkirtVertex(st, v1, sideN, skirtColor, new Vector2(1f, 0f));
            }
            else
            {
                AddSkirtVertex(st, v0, sideN, skirtColor, new Vector2(0f, 0f));
                AddSkirtVertex(st, b1, sideN, skirtColor, new Vector2(1f, 1f));
                AddSkirtVertex(st, b0, sideN, skirtColor, new Vector2(0f, 1f));

                AddSkirtVertex(st, v0, sideN, skirtColor, new Vector2(0f, 0f));
                AddSkirtVertex(st, v1, sideN, skirtColor, new Vector2(1f, 0f));
                AddSkirtVertex(st, b1, sideN, skirtColor, new Vector2(1f, 1f));
            }
        }

        return st.Commit();
    }

    private static void AddSkirtVertex(SurfaceTool st, Vector3 pos, Vector3 normal, Color color, Vector2 uv)
    {
        st.SetNormal(normal);
        st.SetColor(color);
        st.SetUV(uv);
        st.AddVertex(pos);
    }

    /// <summary>Samples the deterministic surface height (including active wave offset) for a hex cell.</summary>
    public float SampleHexHeight(HexCoord coord)
    {
        float baseY = SampleDeterministicElevation(coord) + VerticalOffsetMeters;
        float phase = (coord.Q * 0.65f + coord.R * 0.45f) + (_elapsedTime * WaveSpeed);
        return baseY + Mathf.Sin(phase) * WaveAmplitudeMeters;
    }

    /// <summary>Samples the deterministic surface height at a world-space XZ position.</summary>
    public float SampleHexHeightAtWorld(Vector3 worldPos) =>
        SampleHexHeight(HexCoord.FromWorld(worldPos, HexRadiusMeters));

    private float SampleDeterministicElevation(HexCoord coord)
    {
        ulong hash = coord.HashWithSeed(WorldSeed ^ 0x51A7F3UL);
        float n = (hash & 0xFFFFUL) / 65535f;
        return (n - 0.5f) * ElevationScaleMeters;
    }

    private float SampleVertexJitter(HexCoord coord, int cornerIndex)
    {
        ulong hash = HexCoord.SplitMix64(coord.HashWithSeed(WorldSeed) ^ (ulong)(cornerIndex * 7919));
        float n = (hash & 0xFFUL) / 255f;
        return (n - 0.5f) * ElevationScaleMeters * 0.25f;
    }

    public void SetTargetNode(Node3D? target)
    {
        _target = target;
        RefreshStreamWindow(forceCenterUpdate: true);
    }

    public void RefreshPaletteForCurrentZone()
    {
        _sharedMaterial = ResolveSurfaceMaterial();
        foreach (var slot in _activeCells.Values)
            if (slot.MeshNode != null && IsInstanceValid(slot.MeshNode))
                slot.MeshNode.MaterialOverride = _sharedMaterial;
    }

    private Material ResolveSurfaceMaterial()
    {
        if (SurfaceMaterialOverride is not null)
        {
            return SurfaceMaterialOverride;
        }

        if (!string.IsNullOrEmpty(SurfaceShaderPath) && ResourceLoader.Exists(SurfaceShaderPath))
        {
            var zone = CelestialHearts2.Autoloads.ZoneManager.Instance?.CurrentZone;
            var tags = new List<string>();
            if (zone?.PrimaryTag?.TagId != null) tags.Add(zone.PrimaryTag.TagId);
            if (zone?.PrimaryTag?.FluxAbilityName != null) tags.Add(zone.PrimaryTag.FluxAbilityName);

            var ctx = new ZoneVisualContext
            {
                Seed = zone?.DerivedPaletteSeed ?? 1981,
                ZoneId = zone?.Id ?? "combat_hex_field",
                AetherTags = tags,
                TraceryDescriptors = new[] { "obsidian", "glass" }
            };
            var mat = PainterAdeptRydia.CreateVoxelSurfaceMaterial(
                ctx,
                useObjectSpace: true,
                gridRes: 5.0f,
                cycleFps: 3.0f);
            if (mat != null)
            {
                mat.SetShaderParameter("animate_row7", true);
                mat.SetShaderParameter("use_object_space", true);
                mat.SetShaderParameter("grid_res", 5.0f);
                return mat;
            }
        }

        // Safe fallback material when rydia_surface.gdshader is absent during stub smoke tests.
        return new StandardMaterial3D
        {
            AlbedoColor = new Color(0.24f, 0.58f, 0.72f),
            VertexColorUseAsAlbedo = false,
            Roughness = 0.75f
        };
    }
}