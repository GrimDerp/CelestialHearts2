using Godot;
using System.Collections.Generic;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Systems.Combat;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.SpitefulCartography;

public partial class SkylineScatter : Node3D
{
    public sealed class ScatterSlot
    {
        public int Index;
        public MeshInstance3D Box;
        public OmniLight3D Beacon;
        public DestructibleScatterBody HitBody;
        public bool InUse;
        public float GroundY;
        public float TargetY;
        public float TargetHeight = 1f;
        public Vector3 TargetScale = Vector3.One;
        public float GrowProgress = 1f;
        public bool IsGrowing;
        public float Hp = 100f;
        public float MaxHp = 100f;
        public string PersistKey = string.Empty;
    }

    /// <summary>Future extension hook for spawning loot crystals, salvage, or chain-reaction VFX.</summary>
    public event System.Action<Vector3, string, float> StructureDestroyed;

    [Export] public int PoolSize { get; set; } = 64;
    [Export] public float SpawnRadius { get; set; } = 192f;
    [Export] public float RecycleRadius { get; set; } = 320f;
    [Export] public float ScatterCellSize { get; set; } = 64f;
    [Export(PropertyHint.Range, "0.05,1.0,0.05")] public float SpawnChance { get; set; } = 0.69f;
    [Export] public float GrowInDurationSeconds { get; set; } = 0.65f;

    /// <summary>Optional terrain height lookup (x, z) -> y so structures sit flush on hills.</summary>
    public System.Func<float, float, float> SampleTerrainHeight { get; set; }

    /// <summary>Node whose position drives the skyline (ship during intro, pilot after).</summary>
    public Node3D Target { get; set; }

    private sealed class FloatingSlot
    {
        public MeshInstance3D Mesh;
        public MultiMeshInstance3D Crystals;
        public Vector3 BasePos;
        public float BobPhase;
        public float BobAmp;
        public float RotSpeed;
        public bool InUse;
    }

    [Export] public int FloatingPoolSize { get; set; } = 16;
    [Export(PropertyHint.Range, "0.0,1.0,0.05")] public float FloatingSpawnChance { get; set; } = 0.45f;

    private readonly List<ScatterSlot> _pool = new();
    private readonly List<FloatingSlot> _floatingPool = new();
    private readonly Dictionary<Vector2I, ScatterSlot> _active = new();
    private readonly Dictionary<Vector2I, List<SkylineClusterSpawner.ClusterHandle>> _activeClusters = new();
    private readonly Dictionary<Vector2I, FloatingSlot> _activeFloating = new();
    private readonly Dictionary<Vector2I, OvergrownVaultPool.VaultSlot> _activeVaults = new();
    private readonly List<(Vector2I cell, float distSq)> _candidates = new();
    private readonly HashSet<string> _destroyedKeys = new();
    private readonly FifoDebrisPoolTracker<RigidBody3D> _debrisPool = new(48);
    private int _worldSeed;
    private string _zoneId;
    private Color[] _palette16;
    private SkylineClusterRecipe _clusterRecipe;
    private SpherifiedCubeMeshForge.SpherifiedBank _zoneMeshBank;
    private OvergrownVaultPool _vaultPool;
    private float _floatTime;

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
        _palette16 = palette.Colors;
        _clusterRecipe = SkylineClusterRecipe.Default(_worldSeed, _zoneId);
        // Pre-bake 4 spherified-cube monolith/asteroid variants once per zone (zero per-chunk rebuilds).
        _zoneMeshBank = SpherifiedCubeMeshForge.BakeZoneBank(_worldSeed, _zoneId, variantCount: 4);
        _vaultPool = new OvergrownVaultPool(this, _worldSeed, _zoneId, palette.Colors[8], variantCount: 3, poolSize: 12);

        for (int i = 0; i < FloatingPoolSize; i++)
        {
            var meshNode = new MeshInstance3D
            {
                Visible = false,
                MaterialOverride = CreateBeaconMaterial(palette.Colors[8 + (i % 4)])
            };
            AddChild(meshNode);
            _floatingPool.Add(new FloatingSlot { Mesh = meshNode, InUse = false });
        }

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

            var hitBody = new DestructibleScatterBody
            {
                Name = "HitBody",
                SlotIndex = i,
                CollisionLayer = 0,
                CollisionMask = 0,
                OnHit = HandleSlotHit
            };
            box.AddChild(hitBody);

            box.Visible = false;
            _pool.Add(new ScatterSlot { Index = i, Box = box, Beacon = beacon, HitBody = hitBody, InUse = false });
        }
    }

    private void HandleSlotHit(int slotIndex, BusterHitContext hit)
    {
        if (slotIndex < 0 || slotIndex >= _pool.Count)
            return;
        var slot = _pool[slotIndex];
        if (!slot.InUse || !slot.Box.Visible || slot.Hp <= 0f)
            return;

        float mult = hit.Config.IsDefenderBolt ? 3.0f
            : hit.Config.BlastRadius > 0f ? 2.5f
            : hit.Config.Kind == ShotKind.ChargedBuster ? 1.75f
            : 1.0f;
        float dmg = Mathf.Max(1f, hit.Config.Damage * mult);
        slot.Hp -= dmg;
        if (slot.HitBody != null)
            slot.HitBody.CurrentHp = slot.Hp;

        Color debrisCol = _palette16 != null && _palette16.Length > 8
            ? _palette16[8 + (slotIndex % 4)]
            : Colors.Cyan;

        if (slot.Hp > 0f)
        {
            // Subtle impact shudder + small chip debris + pooled arcade sparks & mining popup.
            Vector3 baseScale = slot.Box.Scale;
            var tween = CreateTween();
            tween.TweenProperty(slot.Box, "scale", baseScale * 1.04f, 0.05f);
            tween.TweenProperty(slot.Box, "scale", baseScale, 0.08f);
            SpawnDebrisBurst(hit.Point, hit.Normal, debrisCol, 2, 3.0f);
            HitVfxSystem.Instance?.SpawnNumber(hit.Point, $"{(int)dmg}", HitPopupKind.Mining);
            HitVfxSystem.Instance?.SpawnHitSparks(hit.Point, hit.Normal, debrisCol, count: 6, heavy: hit.Config.IsDefenderBolt);
            return;
        }

        ShatterSlot(slot, hit.Point, hit.Normal, debrisCol);
    }

    private void ShatterSlot(ScatterSlot slot, Vector3 hitPoint, Vector3 hitNormal, Color color)
    {
        if (!string.IsNullOrEmpty(slot.PersistKey))
            _destroyedKeys.Add(slot.PersistKey);

        slot.Hp = 0f;
        if (slot.HitBody != null)
        {
            slot.HitBody.CurrentHp = 0f;
            slot.HitBody.CollisionLayer = 0;
        }
        slot.Box.Visible = false;
        if (slot.Beacon != null)
            slot.Beacon.Visible = false;

        Vector3 center = slot.Box.GlobalPosition;
        SpawnDebrisBurst(hitPoint.DistanceTo(center) < 12f ? hitPoint : center, hitNormal, color, 8, 6.5f);
        HitVfxSystem.Instance?.SpawnNumber(center, "BREAK!", HitPopupKind.Break);
        HitVfxSystem.Instance?.SpawnHitSparks(hitPoint.DistanceTo(center) < 12f ? hitPoint : center, hitNormal, color, count: 12, heavy: true);

        // Award direct XP now; loot/crystal pickups plug into TrySpawnLootDrop / StructureDestroyed later.
        CharacterSheetManager.Instance?.AwardXp(10);
        StarLight.Instance?.EmitAction(
            "scatter_destroyed",
            nameof(SkylineScatter),
            new Dictionary<string, string>
            {
                ["persist_key"] = slot.PersistKey,
                ["max_hp"] = slot.MaxHp.ToString("F0", System.Globalization.CultureInfo.InvariantCulture)
            });

        StructureDestroyed?.Invoke(center, slot.PersistKey, slot.MaxHp);
        TrySpawnLootDrop(center, slot.PersistKey, slot.MaxHp);
    }

    /// <summary>
    /// Extension seam for future physical salvage/crystal pickups on monolith shatter.
    /// Currently a deliberate no-op (XP is awarded directly).
    /// </summary>
    protected virtual void TrySpawnLootDrop(Vector3 worldPos, string persistKey, float maxHp) { }

    private void SpawnDebrisBurst(Vector3 worldPos, Vector3 normal, Color color, int count, float forceScale)
    {
        var mat = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.72f };
        var box = new BoxMesh { Size = new Vector3(0.45f, 0.36f, 0.45f) };
        var shape = new BoxShape3D { Size = new Vector3(0.45f, 0.36f, 0.45f) };
        var rng = new RandomNumberGenerator { Seed = (ulong)(uint)System.Environment.TickCount };

        for (int i = 0; i < count; i++)
        {
            var body = new RigidBody3D
            {
                Mass = 0.5f,
                // Visual-only debris: zero player snagging.
                CollisionLayer = 0,
                CollisionMask = 1
            };
            body.AddChild(new MeshInstance3D { Mesh = box, MaterialOverride = mat });
            body.AddChild(new CollisionShape3D { Shape = shape });
            AddChild(body);
            body.GlobalPosition = worldPos + new Vector3(rng.RandfRange(-0.6f, 0.6f), 0.25f, rng.RandfRange(-0.6f, 0.6f));

            Vector3 dir = (normal + new Vector3(rng.RandfRange(-0.9f, 0.9f), rng.RandfRange(0.4f, 1.3f), rng.RandfRange(-0.9f, 0.9f))).Normalized();
            body.ApplyCentralImpulse(dir * rng.RandfRange(forceScale * 0.6f, forceScale * 1.4f));

            if (_debrisPool.TryPush(body, out var evicted) && evicted != null && IsInstanceValid(evicted))
                evicted.QueueFree();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Target == null || !Target.IsInsideTree())
            return;

        // Gentle deterministic bob + slow spin for additive floating monoliths/asteroids.
        float dt = (float)delta;
        _floatTime = (_floatTime + dt) % 628.3185f;
        foreach (var kvp in _activeFloating)
        {
            var fs = kvp.Value;
            if (!fs.InUse || fs.Mesh == null || !GodotObject.IsInstanceValid(fs.Mesh))
                continue;
            float bob = Mathf.Sin(_floatTime * 0.65f + fs.BobPhase) * fs.BobAmp;
            fs.Mesh.Position = new Vector3(fs.BasePos.X, fs.BasePos.Y + bob, fs.BasePos.Z);
            fs.Mesh.RotateY(fs.RotSpeed * dt);
        }

        // Smooth grow-in animation for newly spawned skyline monoliths & cluster pillars.
        float growInv = 1f / Mathf.Max(0.1f, GrowInDurationSeconds);
        for (int i = 0; i < _pool.Count; i++)
        {
            var s = _pool[i];
            if (!s.InUse || !s.IsGrowing || s.Box == null || !GodotObject.IsInstanceValid(s.Box))
                continue;

            s.GrowProgress = Mathf.Min(1f, s.GrowProgress + dt * growInv);
            float eased = 1f - Mathf.Pow(1f - s.GrowProgress, 3f);
            float curY = Mathf.Lerp(s.GroundY, s.TargetY, eased);
            float curScaleY = Mathf.Lerp(s.TargetScale.Y * 0.05f, s.TargetScale.Y, eased);
            Vector3 p = s.Box.GlobalPosition;
            s.Box.GlobalPosition = new Vector3(p.X, curY, p.Z);
            s.Box.Scale = new Vector3(s.TargetScale.X, curScaleY, s.TargetScale.Z);
            if (s.GrowProgress >= 1f)
                s.IsGrowing = false;
        }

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
        foreach (var kvp in _activeClusters)
        {
            Vector2 cellCenter = new Vector2((kvp.Key.X + 0.5f) * ScatterCellSize, (kvp.Key.Y + 0.5f) * ScatterCellSize);
            if (posXZ.DistanceTo(cellCenter) > RecycleRadius && !toRelease.Contains(kvp.Key))
                toRelease.Add(kvp.Key);
        }
        foreach (var kvp in _activeVaults)
        {
            Vector2 cellCenter = new Vector2((kvp.Key.X + 0.5f) * ScatterCellSize, (kvp.Key.Y + 0.5f) * ScatterCellSize);
            if (posXZ.DistanceTo(cellCenter) > RecycleRadius && !toRelease.Contains(kvp.Key))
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
                if (_active.ContainsKey(cell) || _activeClusters.ContainsKey(cell) || _activeVaults.ContainsKey(cell))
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
        if (_active.ContainsKey(cell) || _activeClusters.ContainsKey(cell) || _activeVaults.ContainsKey(cell))
            return;

        // Additive floating monolith / asteroid layer (dedicated pool so ground slots are never starved).
        TrySpawnFloatingBody(cell);

        // Deterministic split: RuinBlueprintRatio of cells use Herringbone Wang Tile Ruin Blueprint clusters.
        var cs = CartographySettings.Instance;
        if (HerringboneWangBlueprint.ShouldUseRuinBlueprint(_worldSeed, _zoneId, cell.X, cell.Y, cs.RuinBlueprintRatio))
        {
            RuinBlueprint bp = HerringboneWangBlueprint.BuildForChunk(
                _worldSeed,
                _zoneId,
                cell.X,
                cell.Y,
                ScatterCellSize,
                tileSize: 16f,
                maxClusterAnchors: 2,
                maxAnomalyPoints: 2);

            if (bp.ClusterAnchors.Count > 0)
            {
                var handles = new List<SkylineClusterSpawner.ClusterHandle>(bp.ClusterAnchors.Count);
                float originX = cell.X * ScatterCellSize;
                float originZ = cell.Y * ScatterCellSize;

                for (int i = 0; i < bp.ClusterAnchors.Count; i++)
                {
                    var anchor = bp.ClusterAnchors[i];
                    float wx = originX + anchor.LocalX;
                    float wz = originZ + anchor.LocalZ;
                    float wy = SampleTerrainHeight?.Invoke(wx, wz) ?? 4.0f;
                    int clusterIdx = (int)(CartographerMath.CombineSeed64((ulong)(uint)_worldSeed, $"cl:{cell.X}:{cell.Y}:{i}") & 0x7FFFFFFFUL);

                    if (SkylineClusterSpawner.TrySpawnCluster(
                        _pool,
                        _clusterRecipe,
                        _palette16,
                        _zoneMeshBank.Meshes,
                        clusterIdx,
                        new Vector3(wx, wy, wz),
                        SampleTerrainHeight,
                        out var handle,
                        destroyedKeys: _destroyedKeys))
                    {
                        handles.Add(handle);
                    }
                }

                if (handles.Count > 0)
                    _activeClusters[cell] = handles;
            }
            return;
        }

        // Independent gate on REMAINING features (not claimed by full Wang Ruin Blueprints):
        // spawn a Puffed Cube + Wang Tile Overgrown Vault with clear -Z doorway + threshold crystals.
        if (_vaultPool != null && OvergrownVaultBuilder.ShouldUseOvergrownVault(_worldSeed, _zoneId, cell.X, cell.Y, cs.VaultOvergrowthRatio))
        {
            string siteKey = $"{_zoneId}:{cell.X}:{cell.Y}";
            int vaultSeed = CartographerMath.CombineSeedInt(_worldSeed, "vault:" + siteKey);
            float wx = (cell.X + 0.5f) * ScatterCellSize;
            float wz = (cell.Y + 0.5f) * ScatterCellSize;
            float wy = SampleTerrainHeight?.Invoke(wx, wz) ?? 4.0f;

            VaultLayout layout = OvergrownVaultBuilder.BuildVaultLayout(_worldSeed, siteKey, entranceRadius: 3.5f, domeRadius: 6.5f);
            var crystalPts = new List<Vector3>(layout.ThresholdCrystals.Length);
            for (int i = 0; i < layout.ThresholdCrystals.Length; i++)
            {
                var p = layout.ThresholdCrystals[i];
                crystalPts.Add(new Vector3(p.X, p.Y + 0.25f, p.Z));
            }

            Color accent = _palette16 != null && _palette16.Length > 9 ? _palette16[9] : Colors.Cyan;
            var vaultSlot = _vaultPool.Claim(vaultSeed, new Vector3(wx, wy, wz), layout.ApproachYaw, crystalPts, vaultSeed, accent);
            if (vaultSlot != null)
            {
                _activeVaults[cell] = vaultSlot;

                // Optional rim pillars via SkylineClusterSpawner (vault dome still renders if pool is low).
                if (layout.RimPillars.Length > 0)
                {
                    var p = layout.RimPillars[0];
                    Vector3 rimWorld = new Vector3(wx + p.X, wy, wz + p.Z);
                    if (SkylineClusterSpawner.TrySpawnCluster(
                        _pool,
                        _clusterRecipe,
                        _palette16,
                        _zoneMeshBank.Meshes,
                        vaultSeed,
                        rimWorld,
                        SampleTerrainHeight,
                        out var rimHandle,
                        destroyedKeys: _destroyedKeys))
                    {
                        _activeClusters[cell] = new List<SkylineClusterSpawner.ClusterHandle> { rimHandle };
                    }
                }
                return;
            }
        }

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
            case 7 or 8: baseScale = rng.RandfRange(10.0f, 15.0f); break; // Dungeon/Fortress (largest subset halved)
            default: baseScale = rng.RandfRange(5.0f, 15.0f); break;
        }

        float width = baseScale * rng.RandfRange(0.8f, 1.2f);
        float depth = baseScale * rng.RandfRange(0.8f, 1.2f);
        float height = baseScale * rng.RandfRange(1.2f, 1.6f);
		float sink = Mathf.Max(0.8f, Mathf.Min(width, depth) * 0.25f);

        float worldX = (cell.X + 0.5f) * ScatterCellSize + rng.RandfRange(-halfCell + width * 0.5f, halfCell - width * 0.5f);
        float worldZ = (cell.Y + 0.5f) * ScatterCellSize + rng.RandfRange(-halfCell + depth * 0.5f, halfCell - depth * 0.5f);
        float groundY = SampleTerrainHeight?.Invoke(worldX, worldZ) ?? 4.0f;

		string persistKey = $"{_zoneId}:simple:{cell.X}:{cell.Y}";
		if (_destroyedKeys.Contains(persistKey))
		{
			slot.InUse = false;
			return;
		}

		float maxHp = Mathf.Clamp(width * height * 0.45f, 35f, 320f);
		slot.PersistKey = persistKey;
		slot.MaxHp = maxHp;
		slot.Hp = maxHp;
		if (slot.HitBody != null)
		{
			slot.HitBody.PersistKey = persistKey;
			slot.HitBody.MaxHp = maxHp;
			slot.HitBody.CurrentHp = maxHp;
			slot.HitBody.CollisionLayer = 1;
		}

		slot.GroundY = groundY;
		slot.TargetHeight = height;
		slot.TargetScale = new Vector3(width, height, depth);
		slot.TargetY = groundY + height * 0.5f - sink;
		slot.GrowProgress = 0f;
		slot.IsGrowing = true;
		slot.Box.Scale = new Vector3(width, height * 0.05f, depth);
		slot.Box.Position = new Vector3(worldX, groundY, worldZ);
		slot.Box.Rotation = new Vector3(0f, rng.RandfRange(0f, Mathf.Tau), 0f);
		// Beacon is a child of the scaled Box, so local Y=0.5 is the top face.
		slot.Beacon.Position = new Vector3(0f, 0.5f + (1f / Mathf.Max(height, 0.1f)), 0f);

        slot.Box.Visible = true;
        _active[cell] = slot;

        // Read-only herringbone Wang tile log (no layout mutation yet).
        HerringboneTileInfo hb = HerringboneTileSelector.GetTileForCell(_worldSeed, _zoneId, cell);
        GD.Print($"[Herringbone] cell={cell} origin={hb.Origin} orient={hb.Orientation} half={hb.HalfIndex} edges(N:{hb.NorthEdgeA}/{hb.NorthEdgeB} S:{hb.SouthEdgeA}/{hb.SouthEdgeB} W:{hb.WestEdgeA}/{hb.WestEdgeB} E:{hb.EastEdgeA}/{hb.EastEdgeB})");
    }

    public void RebuildForZone(CelestialHearts2.Systems.Zones.Zone zone, IReadOnlyCollection<string> tags)
    {
        if (zone == null) return;

        var allCells = new List<Vector2I>(_active.Keys);
        foreach (var c in _activeClusters.Keys)
            if (!allCells.Contains(c)) allCells.Add(c);
        foreach (var c in _activeVaults.Keys)
            if (!allCells.Contains(c)) allCells.Add(c);
        foreach (var c in _activeFloating.Keys)
            if (!allCells.Contains(c)) allCells.Add(c);
        foreach (var c in allCells)
            ReleaseScatter(c);

        _destroyedKeys.Clear();
        _worldSeed = zone.DerivedPaletteSeed;
        _zoneId = zone.Id;

        var ctx = new ZoneVisualContext(
            _worldSeed,
            _zoneId,
            tags ?? System.Array.Empty<string>(),
            System.Array.Empty<string>());
        var palette = PixelPaletteForge.ForContext(ctx);
        _palette16 = palette.Colors;
        _clusterRecipe = SkylineClusterRecipe.Default(_worldSeed, _zoneId);
        _zoneMeshBank = SpherifiedCubeMeshForge.BakeZoneBank(_worldSeed, _zoneId, variantCount: 4);

        for (int i = 0; i < _pool.Count; i++)
        {
            var s = _pool[i];
            Color accent = _palette16[8 + (i % 4)];
            if (s.Box != null && GodotObject.IsInstanceValid(s.Box))
            {
                if (s.Box.MaterialOverride is ShaderMaterial sm)
                    PainterAdeptRydia.RefreshZoneSurfaceMaterial(sm, ctx);
                else
                    s.Box.MaterialOverride = CreateBeaconMaterial(accent);
            }
            if (s.Beacon != null && GodotObject.IsInstanceValid(s.Beacon))
                s.Beacon.LightColor = accent;
        }
        for (int i = 0; i < _floatingPool.Count; i++)
        {
            var fs = _floatingPool[i];
            Color accent = _palette16[8 + (i % 4)];
            if (fs.Mesh != null && GodotObject.IsInstanceValid(fs.Mesh))
            {
                if (fs.Mesh.MaterialOverride is ShaderMaterial sm)
                    PainterAdeptRydia.RefreshZoneSurfaceMaterial(sm, ctx);
                else
                    fs.Mesh.MaterialOverride = CreateBeaconMaterial(accent);
            }
        }
    }

    private void ReleaseScatter(Vector2I cell)
    {
        if (_active.TryGetValue(cell, out var slot))
        {
            _active.Remove(cell);
            slot.Box.Visible = false;
            if (slot.HitBody != null) slot.HitBody.CollisionLayer = 0;
            slot.InUse = false;
        }

        if (_activeClusters.TryGetValue(cell, out var handles))
        {
            _activeClusters.Remove(cell);
            for (int i = 0; i < handles.Count; i++)
                SkylineClusterSpawner.RecycleCluster(_pool, handles[i]);
        }

        if (_activeVaults.TryGetValue(cell, out var vs))
        {
            _activeVaults.Remove(cell);
            OvergrownVaultPool.Release(vs);
        }

        if (_activeFloating.TryGetValue(cell, out var fs))
        {
            _activeFloating.Remove(cell);
            fs.InUse = false;
            if (fs.Mesh != null && GodotObject.IsInstanceValid(fs.Mesh))
                fs.Mesh.Visible = false;
            if (fs.Crystals != null && GodotObject.IsInstanceValid(fs.Crystals))
            {
                fs.Crystals.QueueFree();
                fs.Crystals = null;
            }
        }
    }

    private void TrySpawnFloatingBody(Vector2I cell)
    {
        var cs = CartographySettings.Instance;
        if (!cs.FloatingMonolithsEnabled || _activeFloating.ContainsKey(cell) || _zoneMeshBank.Meshes == null || _zoneMeshBank.Meshes.Length == 0)
            return;

        ulong h = CartographerMath.CombineSeed64((ulong)(uint)_worldSeed, $"float:{_zoneId}:{cell.X}:{cell.Y}");
        var rng = new RandomNumberGenerator { Seed = h };
        if (rng.Randf() > cs.FloatingMonolithDensity)
            return;

        FloatingSlot slot = null;
        for (int i = 0; i < _floatingPool.Count; i++)
        {
            if (!_floatingPool[i].InUse)
            {
                slot = _floatingPool[i];
                break;
            }
        }
        if (slot == null)
            return; // Pool starvation safety: skip gracefully without stalling or touching ground pool.

        int variant = rng.RandiRange(0, _zoneMeshBank.Meshes.Length - 1);
        float halfCell = ScatterCellSize * 0.5f;
        float wx = (cell.X + 0.5f) * ScatterCellSize + rng.RandfRange(-halfCell * 0.6f, halfCell * 0.6f);
        float wz = (cell.Y + 0.5f) * ScatterCellSize + rng.RandfRange(-halfCell * 0.6f, halfCell * 0.6f);
        float groundY = SampleTerrainHeight?.Invoke(wx, wz) ?? 4.0f;
        float altitude = rng.RandfRange(12f, 38f);
        float s = rng.RandfRange(0.9f, 2.4f);

        slot.InUse = true;
        slot.BasePos = new Vector3(wx, groundY + altitude, wz);
        slot.BobPhase = rng.RandfRange(0f, Mathf.Tau);
        slot.BobAmp = rng.RandfRange(0.6f, 1.8f);
        slot.RotSpeed = rng.RandfRange(-0.18f, 0.18f);

        slot.Mesh.Mesh = _zoneMeshBank.Meshes[variant];
        slot.Mesh.Position = slot.BasePos;
        slot.Mesh.Scale = new Vector3(s, s, s);
        slot.Mesh.Rotation = new Vector3(rng.RandfRange(-0.22f, 0.22f), rng.RandfRange(0f, Mathf.Tau), rng.RandfRange(-0.22f, 0.22f));
        slot.Mesh.Visible = true;

        // Optional radial surface crystal accents on hero floating bodies (guarded against empty samples).
        var anchors = _zoneMeshBank.SurfaceSamples[variant];
        if (anchors != null && anchors.Length > 0 && rng.Randf() < 0.5f)
        {
            var pts = new List<Vector3>(anchors.Length);
            for (int i = 0; i < anchors.Length; i++)
            {
                var p = anchors[i].Position;
                pts.Add(new Vector3(p.X, p.Y, p.Z));
            }
            if (pts.Count > 0)
            {
                Color accent = _palette16 != null && _palette16.Length > 10 ? _palette16[10] : Colors.Cyan;
                var crystals = AetherCrystalSpawner.CreateAnomalySpireCluster(pts, (int)(h & 0x7FFFFFFFUL), accent);
                if (crystals != null)
                {
                    slot.Mesh.AddChild(crystals);
                    slot.Crystals = crystals;
                }
            }
        }

        _activeFloating[cell] = slot;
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

