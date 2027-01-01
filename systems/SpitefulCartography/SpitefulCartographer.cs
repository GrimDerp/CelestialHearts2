using Godot;
using System.Collections.Generic;
using Godot.Collections;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Combat;
using CelestialHearts2.Systems.Tracery;
using SpitefulCartography;
using System.Linq;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Main-thread pooler/recycler. Tracks the ship's position, requests chunk data
/// from LithoForgeBasalt, and assigns pooled MeshInstance3D + StaticBody3D pairs.
/// </summary>
public partial class SpitefulCartographer : Node3D
{
    [Export] public bool Enable3DPockets { get; set; } = true;
    [Export] public float ChunkCellSize { get; set; } = 8.0f;
	[Export] public float ChunkGridSize { get; set; } = 32.0f;

    // Pocket guardrails: cap to nearest 3x3 chunks, 1 site per chunk, max 48^3 voxels
    private const int MaxPocketsPerChunk = 8; // Allow multiple pockets/caves per chunk
    private const float MinPocketRadius = 4f;
    private const float MaxPocketRadius = 36f;

    public struct ChunkPair
    {
        public MeshInstance3D Mesh;
        public StaticBody3D Body;
        public CollisionShape3D Shape;
        public MeshInstance3D? PocketMeshInstance;  // Child mesh for pocket/cave sites (local space)
        public CollisionShape3D? PocketColShape;  // Collision shape for pocket mesh
        public MultiMeshInstance3D? CrystalMultiMesh;  // Crystal anomaly spire cluster
        public Node? PocketMeshNode;  // Reference to spawned pocket mesh (for cleanup)
        public MultiMeshInstance3D? AnomalySpireNode;  // Reference to crystal anomaly spire (for cleanup)
        public MultiMeshInstance3D? MicroScatter;  // Pooled ground micro-scatter (no lights/shadows)
        public LithoForgeBasalt.ChunkData? CachedChunkData; // Cached render-only ChunkData for lazy collision promotion
        public bool HasCollision;
        public ArrayMesh? HoleMesh;  // Mesh for pocket/cave sites
        public Node3D Root;  // Parent node that positions both Mesh and Body together
    }

    /// <summary>Chunks inside Chebyshev radius 1 (3x3) keep active ConcavePolygonShape3D hulls; outer ring stays render-only.</summary>
    public const int PhysicsChebyshevRadius = 1;

    //public const float ChunkGridSize = 16.0f; 
    public readonly List<ChunkPair> _pool = new();
    public readonly System.Collections.Generic.Dictionary<Vector2I, ChunkPair> _activeChunks = new();
    private readonly System.Collections.Generic.Stack<MultiMeshInstance3D> _microScatterPool = new();
    public int _zoneSeed;
    public int _terrainBaseSeed;

    // Track last spawned chunk cell for Chebyshev distance gating
    private Vector2I _lastCenterCell = Vector2I.Zero;

    public WorldFeatureManifest Manifest { get; set; } = new();
    public TerrainDeltaRegistry DeltaRegistry { get; } = new();

    // Track spawned pocket sites to avoid duplicate mesh generation
    private readonly System.Collections.Generic.HashSet<string> _spawnedPocketSites = new();
    private readonly System.Collections.Generic.HashSet<string> _spawnedAnomalies = new();
    private readonly System.Collections.Generic.Dictionary<Vector2I, System.Collections.Generic.List<string>> _chunkSiteIds = new();
    private readonly FifoDebrisPoolTracker<RigidBody3D> _debrisPool = new(16);

    /// <summary>The starfield skybox dome rendered by the cartography system.</summary>
    private StarfieldSkybox _skybox;

    /// <summary>
    /// The node whose position drives streaming (ship during intro, pilot after).
    /// </summary>
    public Node3D Target { get; set; }

    // 24u is the design's "comfortable" radius; chunks are 64u, so the player sits in
    // one chunk and clips at most a few neighbors. Spawn/recycle thresholds pad that
    // with half/full chunk diagonals so nothing pops in or vanishes at the edge.
    public const float StreamRadius = 48f;

    public override void _Ready()
    {
        var zone = ZoneManager.Instance?.CurrentZone;
        if (zone == null)
        {
            GD.PushWarning($"SpitefulCartographer: CurrentZone is null at /{GetPath()}, deferring terrain forge.");
            return;
        }

        // Use ZoneDefinition's derived seeds for deterministic palette/terrain generation
        _zoneSeed = zone.DerivedPaletteSeed;
        _terrainBaseSeed = zone.DerivedTerrainSeed;

        // Populate Manifest BEFORE forging the origin chunk so caves, overhangs, shrines, and crystals spawn immediately.
        float chunkWorldSize = ChunkGridSize * ChunkCellSize;
        if (ZoneManager.AetherWeave != null)
        {
            Manifest = WorldSiteDirector.BuildZoneManifest(
                _terrainBaseSeed,
                zone.Id,
                (wx, wz) => LithoForgeBasalt.SampleWorldHeight(_terrainBaseSeed, wx, wz),
                ZoneManager.AetherWeave,
                chunkWorldSize);
        }

        // Spawn the starfield skybox immediately (it's part of the cartographer system)
        var skybox = StarfieldSkybox.Create(_terrainBaseSeed, "default");
        skybox.Name = "StarfieldSkybox";
        AddChild(skybox);
        _skybox = skybox;

        // Forge the origin chunk synchronously; streaming takes over once Target is set.
        CartographySettings.Instance.SettingsChanged += OnCartographySettingsChanged;
        StarLight.Instance?.Subscribe<BusterHitContext>(StarLight.TopicShotHit, OnBusterShotHit);
        var data = LithoForgeBasalt.Forge(_terrainBaseSeed, Vector2.Zero, (int)ChunkGridSize, ChunkCellSize, padRadius: 12f, activeSites: Manifest.GetSitesInBounds(ZoneManager.Instance.CurrentZone!.BoundingRect).ToList());
        SpawnChunk(Vector2I.Zero, data);
    }

    public override void _ExitTree()
    {
        CartographySettings.Instance.SettingsChanged -= OnCartographySettingsChanged;
        StarLight.Instance?.Unsubscribe<BusterHitContext>(StarLight.TopicShotHit, OnBusterShotHit);
        foreach (var body in _debrisPool.ClearAll())
        {
            if (IsInstanceValid(body))
                body.QueueFree();
        }
    }

    private void OnCartographySettingsChanged()
    {
        var cs = CartographySettings.Instance;
        // Immediately enforce shrinking DebrisPoolCap (evicts oldest FIFO bodies).
        foreach (var evicted in _debrisPool.SetCapacity(cs.DebrisPoolCap))
        {
            if (IsInstanceValid(evicted))
                evicted.QueueFree();
        }

        // Safe live-apply: mark active chunks dirty so updates stream through the 2-chunk/frame queue.
        int size = Mathf.CeilToInt(ChunkGridSize * ChunkCellSize);
        var fullLocal = new Rect2I(0, 0, size, size);
        foreach (var cell in _activeChunks.Keys)
            DeltaRegistry.MarkDirty(cell, fullLocal);
    }

    private void OnBusterShotHit(BusterHitContext hit)
    {
        if (hit.Target == null || !IsInstanceValid(hit.Target))
            return;

        // Only react to terrain bodies owned by this cartographer.
        if (!IsAncestorOf(hit.Target) || hit.Target is not StaticBody3D)
            return;

        float chunkWorldSize = ChunkGridSize * ChunkCellSize;
        var stamp = new TerrainEditStamp(
            hit.Point,
            Radius: Mathf.Max(1.0f, hit.Config.Radius * 6.0f),
            Strength: Mathf.Max(0.25f, hit.Config.MiningPower),
            Operation: EditOp.Carve);

        var palette = PixelPaletteForge.ForSeed(_zoneSeed);
        int toolTier = hit.Config.Kind == ShotKind.MiningBeam ? 2 : 1;
        var outcome = DeltaRegistry.TryApplyDelta(
            stamp,
            chunkWorldSize,
            palette.Materials,
            targetPaletteIndex: 4, // Default rock/cliff index
            toolTier: toolTier);

        if (outcome.Result != DeltaResult.Applied)
            return;

        var cs = CartographySettings.Instance;
        if (!cs.EnableLocalExtrudedDebris || cs.DebrisPoolCap <= 0)
            return;

        int hitCellX = Mathf.FloorToInt(hit.Point.X / chunkWorldSize);
        int hitCellZ = Mathf.FloorToInt(hit.Point.Z / chunkWorldSize);
        if (!ContourExtrusionForge.IsActiveForCell(hitCellX, hitCellZ, _lastCenterCell.X, _lastCenterCell.Y))
            return;

        Color terrainDebrisColor = palette.Colors.Length > 5 ? palette.Colors[5] : Colors.Gray;
        SpawnDebrisBurst(hit.Point, hit.Normal, terrainDebrisColor, 2);
        HitVfxSystem.Instance?.SpawnNumber(hit.Point, $"+{Mathf.Max(1, (int)(hit.Config.MiningPower * 10f))}", HitPopupKind.Mining);
        HitVfxSystem.Instance?.SpawnHitSparks(hit.Point, hit.Normal, terrainDebrisColor, count: 5, heavy: false);
    }

    private void SpawnDebrisBurst(Vector3 worldPos, Vector3 normal, Color color, int count)
    {
        var mat = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.85f };
        var box = new BoxMesh { Size = new Vector3(0.28f, 0.22f, 0.28f) };
        var shape = new BoxShape3D { Size = new Vector3(0.28f, 0.22f, 0.28f) };
        var rng = new RandomNumberGenerator { Seed = (ulong)(uint)System.Environment.TickCount };

        for (int i = 0; i < count; i++)
        {
            var body = new RigidBody3D
            {
                Mass = 0.4f,
                // Zero player collision damage / snagging: visual-only layer/mask.
                CollisionLayer = 0,
                CollisionMask = 1
            };
            body.AddChild(new MeshInstance3D { Mesh = box, MaterialOverride = mat });
            body.AddChild(new CollisionShape3D { Shape = shape });
            AddChild(body);
            body.GlobalPosition = worldPos + normal * 0.35f + new Vector3(rng.RandfRange(-0.2f, 0.2f), 0.1f, rng.RandfRange(-0.2f, 0.2f));

            Vector3 impulse = (normal + new Vector3(rng.RandfRange(-0.6f, 0.6f), rng.RandfRange(0.5f, 1.2f), rng.RandfRange(-0.6f, 0.6f))).Normalized() * rng.RandfRange(2.5f, 5.5f);
            body.ApplyCentralImpulse(impulse);

            if (_debrisPool.TryPush(body, out var evicted) && evicted != null && IsInstanceValid(evicted))
                evicted.QueueFree();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Target == null || !IsInstanceValid(Target) || !Target.IsInsideTree())
            return;

        Vector3 pos = Target.GlobalPosition;
        Vector2 posXZ = pos.XZ();
        float chunkWorldSize = ChunkGridSize * ChunkCellSize; // 256u (32x8)

        // Chunks occupy [cell * chunkWorldSize, (cell + 1) * chunkWorldSize].
        int playerCellX = Mathf.FloorToInt(pos.X / chunkWorldSize);
        int playerCellY = Mathf.FloorToInt(pos.Z / chunkWorldSize);
        var centerCell = new Vector2I(playerCellX, playerCellY);

        // Update current center cell BEFORE spawning so Chebyshev gates in SpawnChunk/MicroScatter stay current.
        _lastCenterCell = centerCell;

        const int ActiveChebyshevRadius = 2;  // 5x5 active grid around Target
        const int RecycleChebyshevRadius = 3; // Hysteresis band prevents thrashing at chunk borders
        const int MaxChunksPerFrame = 2;

        // 1. Recycle chunks well outside the active 5x5 window first.
        var toRecycle = new List<Vector2I>();
        foreach (var cell in _activeChunks.Keys)
        {
            int chebyshev = Mathf.Max(Mathf.Abs(cell.X - centerCell.X), Mathf.Abs(cell.Y - centerCell.Y));
            if (chebyshev > RecycleChebyshevRadius)
                toRecycle.Add(cell);
        }
        foreach (var cell in toRecycle)
            RecycleChunk(cell);

        // 1b. Emergency zero-fall-through check: ensure chunk directly under Target has collision immediately.
        if (_activeChunks.TryGetValue(centerCell, out var centerPair) && !centerPair.HasCollision && centerPair.CachedChunkData.HasValue)
        {
            PromoteChunkCollision(centerCell, ref centerPair, chunkWorldSize);
            _activeChunks[centerCell] = centerPair;
        }

        // 1c. Proximity-gate collision: demote chunks outside PhysicsHullRadius, lazily promote inside.
        int physRadius = CartographySettings.Instance.PhysicsHullRadius;
        var activeCellsSnapshot = _activeChunks.Keys.ToList();
        int colPromotionsThisFrame = 0;
        foreach (var cell in activeCellsSnapshot)
        {
            int chebyshev = Mathf.Max(Mathf.Abs(cell.X - centerCell.X), Mathf.Abs(cell.Y - centerCell.Y));
            var activePair = _activeChunks[cell];

            if (chebyshev > physRadius && activePair.HasCollision)
            {
                if (activePair.Shape != null && IsInstanceValid(activePair.Shape))
                {
                    activePair.Shape.Shape = null;
                    activePair.Shape.Disabled = true;
                }
                activePair.HasCollision = false;
                _activeChunks[cell] = activePair;
            }
            else if (chebyshev <= physRadius && !activePair.HasCollision && activePair.CachedChunkData.HasValue && colPromotionsThisFrame < 2)
            {
                PromoteChunkCollision(cell, ref activePair, chunkWorldSize);
                _activeChunks[cell] = activePair;
                colPromotionsThisFrame++;
            }
        }

        // 2. Gather missing chunks inside the 5x5 grid and sort closest-first.
        var missing = new List<(Vector2I Cell, float DistSq)>();
        for (int dx = -ActiveChebyshevRadius; dx <= ActiveChebyshevRadius; dx++)
        {
            for (int dy = -ActiveChebyshevRadius; dy <= ActiveChebyshevRadius; dy++)
            {
                var cell = new Vector2I(playerCellX + dx, playerCellY + dy);
                if (_activeChunks.ContainsKey(cell))
                    continue;

                var chunkCenter = new Vector2((cell.X + 0.5f) * chunkWorldSize, (cell.Y + 0.5f) * chunkWorldSize);
                missing.Add((cell, posXZ.DistanceSquaredTo(chunkCenter)));
            }
        }
        missing.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));

        int chunksSpawnedThisFrame = 0;
        for (int i = 0; i < missing.Count && chunksSpawnedThisFrame < MaxChunksPerFrame; i++)
        {
            EnsureChunk(missing[i].Cell);
            chunksSpawnedThisFrame++;
        }

        // 3. Process ONLY non-dormant active chunks with dirty rectangles using remaining budget.
        if (chunksSpawnedThisFrame < MaxChunksPerFrame && DeltaRegistry.DirtyChunks.Count > 0)
        {
            var dirtySnapshot = DeltaRegistry.DirtyChunks.ToList();
            for (int i = 0; i < dirtySnapshot.Count && chunksSpawnedThisFrame < MaxChunksPerFrame; i++)
            {
                var cell = dirtySnapshot[i];
                if (!_activeChunks.TryGetValue(cell, out var pair))
                    continue;
                if (!DeltaRegistry.TryConsumeDirtyRect(cell, out var localRect))
                    continue;

                if (pair.MicroScatter != null)
                {
                    GroundMicroScatter.UpdateDirtyRect(
                        pair.MicroScatter,
                        cell,
                        localRect,
                        chunkWorldSize,
                        _terrainBaseSeed,
                        (wx, wz) => LithoForgeBasalt.SampleWorldHeight(_terrainBaseSeed, wx, wz));
                }
                chunksSpawnedThisFrame++;
            }
        }

        // Snap skybox to the active viewport camera so it stays overhead during gameplay
        if (_skybox != null && IsInstanceValid(_skybox))
        {
            var viewport = GetViewport();
            if (viewport != null && viewport.GetCamera3D() is Camera3D cam)
            {
                _skybox.GlobalPosition = cam.GlobalPosition;
            }
        }
    }

    private void EnsureChunk(Vector2I cell)
    {
        if (_activeChunks.ContainsKey(cell))
            return;

        // WHAT: Use chunk world-space origin and the shared _terrainBaseSeed when forging chunks.
        // WHY: Passing raw cell indices (cell.X, cell.Y) sampled noise 256x too close, and using a
        //      different seed per cell produced discontinuities (cliffs/tears) along every chunk border.
        // HOW: Multiply cell coordinates by chunkWorldSize and pass _terrainBaseSeed so adjacent
        //      chunks evaluate one continuous heightfield.
        float chunkWorldSize = ChunkGridSize * ChunkCellSize;
        var worldOffset = new Vector2(cell.X * chunkWorldSize, cell.Y * chunkWorldSize);
        var chunkBounds = new Rect2(worldOffset.X, worldOffset.Y, chunkWorldSize, chunkWorldSize);
        var activeSites = Manifest.GetSitesInBounds(chunkBounds).ToList();

        // Outer chunks (Chebyshev > 1) are forged render-only (buildCollision: false) with zero trimesh cost.
        int chebyshevDist = Mathf.Max(Mathf.Abs(cell.X - _lastCenterCell.X), Mathf.Abs(cell.Y - _lastCenterCell.Y));
        bool buildCollision = chebyshevDist <= PhysicsChebyshevRadius;

        var data = LithoForgeBasalt.Forge(_terrainBaseSeed, worldOffset, (int)ChunkGridSize, ChunkCellSize, activeSites: activeSites, buildCollision: buildCollision);
        SpawnChunk(cell, data);
    }

    private void PromoteChunkCollision(Vector2I cell, ref ChunkPair pair, float chunkWorldSize)
    {
        if (!pair.CachedChunkData.HasValue || pair.Shape == null || !IsInstanceValid(pair.Shape))
            return;

        var worldOffset = new Vector2(cell.X * chunkWorldSize, cell.Y * chunkWorldSize);
        var chunkBounds = new Rect2(worldOffset.X, worldOffset.Y, chunkWorldSize, chunkWorldSize);
        var activeSites = Manifest.GetSitesInBounds(chunkBounds).ToList();

        var shape = LithoForgeBasalt.ForgeFullChunkCollision(pair.CachedChunkData.Value, worldOffset, activeSites);
        pair.Shape.Shape = shape;
        pair.Shape.Disabled = shape == null;
        pair.HasCollision = shape != null;
    }

    /// <summary>
    /// Instantiate (or recycle from pool) a chunk at the given grid cell.
    /// </summary>
    /// <summary>
    /// Recycles all active chunks, swaps seeds &amp; manifest for the new zone, and spawns the arrival chunk immediately.
    /// </summary>
    public void RebuildForZone(CelestialHearts2.Systems.Zones.Zone zone, Vector3 arrivalWorldPos)
    {
        if (zone == null) return;

        foreach (var cell in _activeChunks.Keys.ToList())
            RecycleChunk(cell);
        _spawnedPocketSites.Clear();

        _zoneSeed = zone.DerivedPaletteSeed;
        _terrainBaseSeed = zone.DerivedTerrainSeed;

        var visualCtx = BuildTerrainVisualContext(zone, out var visualTags);
        float visualGridRes = PainterAdeptRydia.ResolveTagDrivenGridRes(visualTags);
        Vector3 visualTagWeights = PainterAdeptRydia.ComputeTagWeights(visualCtx, out _);
        string resolvedTheme = PixelPaletteForge.ResolveThemeTag(visualCtx);
        string biomeId = zone.PrimaryTag?.FluxAbilityName ?? zone.PrimaryTag?.TagId ?? "none";
        GD.Print($"[ZoneVisuals] zone={zone.Id} biome={biomeId} theme={resolvedTheme} seed={zone.DerivedPaletteSeed} gridRes={visualGridRes} tagWeights={visualTagWeights} tags=[{string.Join(", ", visualTags)}]");

        float chunkWorldSize = ChunkGridSize * ChunkCellSize;
        if (ZoneManager.AetherWeave != null)
        {
            Manifest = WorldSiteDirector.BuildZoneManifest(
                _terrainBaseSeed,
                zone.Id,
                (wx, wz) => LithoForgeBasalt.SampleWorldHeight(_terrainBaseSeed, wx, wz),
                ZoneManager.AetherWeave,
                chunkWorldSize);
        }

        var originCell = new Vector2I(
            Mathf.FloorToInt(arrivalWorldPos.X / chunkWorldSize),
            Mathf.FloorToInt(arrivalWorldPos.Z / chunkWorldSize));
        var originData = LithoForgeBasalt.Forge(
            _terrainBaseSeed,
            new Vector2(originCell.X * chunkWorldSize, originCell.Y * chunkWorldSize),
            (int)ChunkGridSize,
            ChunkCellSize,
            padRadius: 12f,
            activeSites: Manifest?.GetSitesInBounds(new Rect2(
                originCell.X * chunkWorldSize,
                originCell.Y * chunkWorldSize,
                chunkWorldSize,
                chunkWorldSize)).ToList(),
            buildCollision: true);
        SpawnChunk(originCell, originData);
        RefreshPocketsForActiveChunks();
    }

    private ZoneVisualContext BuildTerrainVisualContext(CelestialHearts2.Systems.Zones.Zone zone, out List<string> terrainTags)
    {
        terrainTags = new List<string>();
        // Put explicit biome identity first so PixelPaletteForge honors it before GM modifiers.
        if (!string.IsNullOrWhiteSpace(zone?.PrimaryTag?.TagId))
            terrainTags.Add(zone.PrimaryTag.TagId);
        if (!string.IsNullOrWhiteSpace(zone?.PrimaryTag?.FluxAbilityName))
            terrainTags.Add(zone.PrimaryTag.FluxAbilityName);
        if (zone?.Tags != null)
        {
            foreach (var t in zone.Tags)
                if (!string.IsNullOrWhiteSpace(t) && !terrainTags.Contains(t))
                    terrainTags.Add(t);
        }
        if (WorldBlackboard.Instance != null)
        {
            foreach (var kvp in WorldBlackboard.Instance.Flags)
            {
                if (kvp.Key.StartsWith("zone.", System.StringComparison.OrdinalIgnoreCase) ||
                    kvp.Key.StartsWith("perk:", System.StringComparison.OrdinalIgnoreCase) ||
                    kvp.Key.StartsWith("gm.tag.", System.StringComparison.OrdinalIgnoreCase) ||
                    kvp.Key.StartsWith("quest:", System.StringComparison.OrdinalIgnoreCase) ||
                    kvp.Key.StartsWith("anomaly", System.StringComparison.OrdinalIgnoreCase))
                {
                    if (!terrainTags.Contains(kvp.Key))
                        terrainTags.Add(kvp.Key);
                }
            }
        }
        return new ZoneVisualContext
        {
            Seed = zone != null ? zone.DerivedPaletteSeed : _zoneSeed,
            ZoneId = zone?.Id ?? "origin_planet",
            AetherTags = terrainTags,
            TraceryDescriptors = !string.IsNullOrEmpty(zone?.Description) ? new[] { zone.Description } : System.Array.Empty<string>()
        };
    }

    public void SpawnChunk(Vector2I cell, LithoForgeBasalt.ChunkData data)
    {
        if (_activeChunks.ContainsKey(cell))
        {
            return;
        }

        ChunkPair pair = GetOrCreatePair();
        pair.Mesh.Visible = true; // Ensure recycled mesh is visible

        var _zone = ZoneManager.Instance.CurrentZone;
        pair.Mesh.Mesh = data.Mesh;
        var terrainCtx = BuildTerrainVisualContext(_zone, out var terrainTags);
        // Dynamically choose 4x4 retro vs 8x8 indexed voxel studio based on active Tracery, GM, and AetherWeave tags.
        float gridRes = PainterAdeptRydia.ResolveTagDrivenGridRes(terrainTags);
        var terrainMat = PainterAdeptRydia.CreateVoxelSurfaceMaterial(
            terrainCtx,
            useObjectSpace: false,
            gridRes: gridRes,
            cycleFps: 4.0f);
        if (terrainMat != null)
        {
            terrainMat.SetShaderParameter("use_object_space", false);
            terrainMat.SetShaderParameter("grid_res", gridRes);
            terrainMat.SetShaderParameter("animate_row7", true);
            terrainMat.SetShaderParameter("invert_wake_blend", true);
            // Keep global wake blend at 0 on terrain chunks so multi-color trails, contours, and
            // marching squares remain visible everywhere outside the player's proximity wake!
            terrainMat.SetShaderParameter("flipbook_blend", 0.0f);
            // Always bind fresh baked noise_tex and tile_index_tex for this zone seed.
            string zoneId = _zone?.Id ?? "origin_planet";
            terrainMat.SetShaderParameter("noise_tex", PixelTileRecipeForge.GetOrBakeNoiseTex(_terrainBaseSeed, zoneId));
            terrainMat.SetShaderParameter("tile_index_tex", PixelTileRecipeForge.GetOrBakeTileIndexTex(_terrainBaseSeed, zoneId));
            // Enable slow marching-squares contour morphing driven by Tracery, AetherWeave, and GM tags.
            Vector3 tagWeights = PainterAdeptRydia.ComputeTagWeights(terrainCtx, out int motifSeed);
            terrainMat.SetShaderParameter("enable_marching_squares", true);
            terrainMat.SetShaderParameter("tag_weights", tagWeights);
            terrainMat.SetShaderParameter("tag_motif_seed", motifSeed);
            terrainMat.SetShaderParameter("tag_pattern_mix", 0.72f);
            terrainMat.SetShaderParameter("ms_cell_scale", gridRes >= 8.0f ? 0.20f : 0.28f);
            // Keep layout_mode = 1 (marching-squares contours & trails) on terrain chunks so GM tags
            // like "ruin_rich" never collapse the whole world into repeating brick SDFs (mode 2).
            terrainMat.SetShaderParameter("layout_mode", 1);
            // Drive the near-player obsidian wake accent from the active ship hull / StarShipAI flux tag.
            string activeFlux = WorldBlackboard.Instance?.GetFlag("ship.flux", "LunarFlux") ?? "LunarFlux";
            Color shipAccent = StarShipEvolutionDriver.ResolveFluxAccent(activeFlux);
            terrainMat.SetShaderParameter("wake_obsidian_color", new Color("#0B0E17"));
            terrainMat.SetShaderParameter("wake_accent_color", shipAccent);
            // Always bind the 8x8 LUT for rydia_surface.gdshader (grid_res switches chunky 4x4 vs crisp 8x8 pixel scale).
            terrainMat.SetShaderParameter("palette_tex", PixelPaletteForge.ForContext8x8(terrainCtx).Texture);
            pair.Mesh.MaterialOverride = terrainMat;
        }
        else
        {
            pair.Mesh.MaterialOverride = PainterAdeptRydia.CreateBiomeMaterial(terrainCtx);
        }
        
        // Position the Root node (which holds both Mesh and Body)
        float chunkWorldSize = ChunkGridSize * ChunkCellSize;
        pair.Root.Position = new Vector3(cell.X * chunkWorldSize, 0, cell.Y * chunkWorldSize);
        
        pair.CachedChunkData = data;
        if (data.CollisionShape != null)
        {
            pair.Shape.Shape = data.CollisionShape;
            pair.Shape.Disabled = false;
            pair.HasCollision = true;
        }
        else
        {
            pair.Shape.Shape = null;
            pair.Shape.Disabled = true;
            pair.HasCollision = false;
        }
        // WHAT: Keep mesh and collision body at unit scale (1, 1, 1).
        // WHY: LithoForgeBasalt.Forge already outputs vertices and heights in world units
        //      (localX = x * stepSize, localZ = z * stepSize, height = Fbm2D * 18).
        //      Scaling by ChunkCellSize (16x) blew every chunk up 16x on X/Y/Z, causing massive
        //      overlapping geometry and towering cliffs.
        // HOW: Set both Body.Scale and Mesh.Scale to Vector3.One so visuals and physics match 1:1.
        pair.Body.Scale = Vector3.One;
        pair.Mesh.Scale = Vector3.One;

        GD.Print($"[SpitefulCartographer] Chunk {cell.X},{cell.Y} scaled: mesh={pair.Mesh.Scale}, body={pair.Body.Scale}");

        PainterAdeptRydia.ApplyBiomeColor(pair.Mesh, _zoneSeed);

        // WHAT: Compare cell.Y against _lastCenterCell.Y (not _lastCenterCell.X).
        // WHY: Comparing Y to X gated pocket spawning along the wrong row whenever the player moved
        //      off the diagonal (X != Z).
        // HOW: Use _lastCenterCell.Y for the second axis of the Chebyshev distance check.
        int chebyshevDist = Mathf.Max(Mathf.Abs(cell.X - _lastCenterCell.X), Mathf.Abs(cell.Y - _lastCenterCell.Y));

        // Lightweight palette-matched ground micro-scatter (260 instances, no lights/shadows, disabled past Chebyshev 2).
        // 50% of chunks deterministically use a Herringbone Wang Tile Ruin Blueprint.
        if (chebyshevDist <= GroundMicroScatter.MaxChebyshevDistance)
        {
            string zoneId = _zone?.Id ?? "default";
            var chunkBounds = new Rect2(cell.X * chunkWorldSize, cell.Y * chunkWorldSize, chunkWorldSize, chunkWorldSize);
            var chunkSites = Manifest != null ? Manifest.GetSitesInBounds(chunkBounds).ToList() : null;

            bool IsCaveExcluded(float wx, float wz)
            {
                if (chunkSites == null || chunkSites.Count == 0)
                    return false;
                for (int s = 0; s < chunkSites.Count; s++)
                {
                    var site = chunkSites[s];
                    float r = site.EntranceRadius > 0.1f
                        ? site.EntranceRadius
                        : (site.Kind == FeatureKind.Cave || site.Kind == FeatureKind.Dungeon ? 5.5f : 0f);
                    if (r <= 0f) continue;
                    float dx = wx - site.WorldOrigin.X;
                    float dz = wz - site.WorldOrigin.Z;
                    if (dx * dx + dz * dz < r * r)
                        return true;
                }
                return false;
            }

            RuinBlueprint? blueprint = null;
            if (HerringboneWangBlueprint.ShouldUseRuinBlueprint(_terrainBaseSeed, zoneId, cell.X, cell.Y, CartographySettings.Instance.RuinBlueprintRatio))
            {
                blueprint = HerringboneWangBlueprint.BuildForChunk(
                    _terrainBaseSeed,
                    zoneId,
                    cell.X,
                    cell.Y,
                    chunkWorldSize,
                    isExcludedWorldXZ: IsCaveExcluded);
            }

            MultiMeshInstance3D? pooledScatter = _microScatterPool.Count > 0 ? _microScatterPool.Pop() : null;
            pair.MicroScatter = GroundMicroScatter.PopulateOrCreate(
                pooledScatter,
                cell,
                chunkWorldSize,
                _terrainBaseSeed,
                _zoneSeed,
                (wx, wz) => LithoForgeBasalt.SampleWorldHeight(_terrainBaseSeed, wx, wz),
                instanceCount: CartographySettings.Instance.GetClampedMicroScatterCount(),
                blueprint: blueprint,
                isExcludedWorldXZ: IsCaveExcluded);

            if (pair.MicroScatter.GetParent() != pair.Root)
            {
                pair.MicroScatter.GetParent()?.RemoveChild(pair.MicroScatter);
                pair.Root.AddChild(pair.MicroScatter);
            }

            // Spawn capped crystal accents at blueprint AnomalySocket points (guarded against empty lists).
            if (blueprint != null && blueprint.AnomalyPoints.Count > 0)
            {
                var localAnomalies = new List<Vector3>(blueprint.AnomalyPoints.Count);
                float originX = cell.X * chunkWorldSize;
                float originZ = cell.Y * chunkWorldSize;
                for (int i = 0; i < blueprint.AnomalyPoints.Count; i++)
                {
                    var pt = blueprint.AnomalyPoints[i];
                    float wx = originX + pt.LocalX;
                    float wz = originZ + pt.LocalZ;
                    float wy = LithoForgeBasalt.SampleWorldHeight(_terrainBaseSeed, wx, wz);
                    if (float.IsFinite(wy))
                        localAnomalies.Add(new Vector3(pt.LocalX, wy + 0.25f, pt.LocalZ));
                }

                if (localAnomalies.Count > 0)
                {
                    var pal = PixelPaletteForge.ForSeed(_zoneSeed).Colors;
                    Color accent = pal.Length > 10 ? pal[10] : new Color(0.4f, 0.85f, 1.0f);
                    var ruinCrystals = AetherCrystalSpawner.CreateAnomalySpireCluster(localAnomalies, _terrainBaseSeed ^ (cell.X * 73856093 ^ cell.Y * 19349663), accent);
                    if (ruinCrystals != null)
                    {
                        ruinCrystals.Name = $"RuinAnomalies_{cell.X}_{cell.Y}";
                        pair.AnomalySpireNode = ruinCrystals;
                        pair.Root.AddChild(ruinCrystals);
                    }
                }
            }
        }
        else if (pair.MicroScatter != null)
        {
            GroundMicroScatter.Park(pair.MicroScatter);
            _microScatterPool.Push(pair.MicroScatter);
            pair.MicroScatter = null;
        }

        TrySpawnPocketsForChunk(cell, ref pair, _zone);

        _activeChunks[cell] = pair;
    }

    /// <summary>
    /// Re-evaluates all currently active chunks within Chebyshev distance 1 against Manifest.
    /// Call right after registering extra sites post-_Ready() so pockets spawn immediately.
    /// </summary>
    public void RefreshPocketsForActiveChunks()
    {
        var zone = ZoneManager.Instance?.CurrentZone;
        if (zone == null || Manifest == null)
            return;

        var cells = _activeChunks.Keys.ToList();
        foreach (var cell in cells)
        {
            var pair = _activeChunks[cell];
            TrySpawnPocketsForChunk(cell, ref pair, zone);
            _activeChunks[cell] = pair;
        }
    }

    private void TrySpawnPocketsForChunk(Vector2I cell, ref ChunkPair pair, CelestialHearts2.Systems.Zones.Zone? _zone)
    {
        int chebyshevDist = Mathf.Max(Mathf.Abs(cell.X - _lastCenterCell.X), Mathf.Abs(cell.Y - _lastCenterCell.Y));
        if (chebyshevDist > 1 || Manifest == null || _zone == null)
            return;

        // Build chunk's world XZ Rect2
        float cellMinX = cell.X * ChunkGridSize * ChunkCellSize;
        float cellMaxX = (cell.X + 1) * ChunkGridSize * ChunkCellSize;
        float cellMinZ = cell.Y * ChunkGridSize * ChunkCellSize;
        float cellMaxZ = (cell.Y + 1) * ChunkGridSize * ChunkCellSize;

        // Track sites already spawned in this chunk
        int pocketsSpawnedThisChunk = 0;

        // Query sites in bounds and spawn pocket meshes for matching sites
        foreach (var site in Manifest.GetSitesInBounds(_zone.BoundingRect))
        {
            if (_spawnedPocketSites.Contains(site.SiteId)) continue;

            // Check if site intersects this chunk's XZ bounds
            float siteMinX = site.WorldOrigin.X - site.Radius;
            float siteMaxX = site.WorldOrigin.X + site.Radius;
            float siteMinZ = site.WorldOrigin.Z - site.Radius;
            float siteMaxZ = site.WorldOrigin.Z + site.Radius;

            if (cellMinX <= siteMaxX && cellMaxX >= siteMinX &&
                cellMinZ <= siteMaxZ && cellMaxZ >= siteMinZ)
            {
                // Allow up to MaxPocketsPerChunk pockets per chunk
                if (pocketsSpawnedThisChunk >= MaxPocketsPerChunk) break;

                // Clamp radius to reasonable bounds
                float safeRadius = Mathf.Clamp(site.Radius, MinPocketRadius, MaxPocketRadius);

                // Calculate voxel size to keep pockets under 48^3 voxels
                float voxelSize = Mathf.Max(1.25f, (safeRadius * 2f) / 48f);

                // Spawn pocket mesh with active stamps
                var activeStamps = DeltaRegistry.GetStampsForChunk(cell);
                var meshData = SubterraneanPocketForge.BuildPocketMesh(_terrainBaseSeed, site, safeRadius, voxelSize, activeStamps: activeStamps);

                if (meshData != null && meshData.Vertices.Length > 0)
                {
                    var committedMesh = SubterraneanPocketForge.CommitPocketMeshMainThread(meshData);
                    if (committedMesh != null)
                    {
                        pair.PocketMeshInstance = new MeshInstance3D();
                        pair.PocketMeshInstance.Mesh = committedMesh;
                        pair.PocketMeshInstance.MaterialOverride = PainterAdeptRydia.CreateBiomeMaterial(_zoneSeed);
                        Vector3 chunkWorldOrigin = new Vector3(cellMinX, 0f, cellMinZ);
                        pair.PocketMeshInstance.Position = site.WorldOrigin - chunkWorldOrigin;
                        pair.PocketMeshInstance.Name = $"Pocket_{site.SiteId}";

                        // Apply collision shape directly onto the chunk's StaticBody3D (local space)
                        var colShape = SubterraneanPocketForge.BuildCollisionShapeMainThread(meshData);
                        if (colShape != null && pair.Body != null)
                        {
                            pair.PocketColShape = new CollisionShape3D
                            {
                                Shape = colShape,
                                Position = pair.PocketMeshInstance.Position
                            };
                            pair.Body.AddChild(pair.PocketColShape);
                        }

                        GD.Print($"[Pocket] {site.SiteId}: vertices={meshData.Vertices.Length}, anomalies={meshData.CrystalAnomalies.Count}");

                        pair.Root.AddChild(pair.PocketMeshInstance);
                        _spawnedPocketSites.Add(site.SiteId);
                        TrackChunkSite(cell, site.SiteId);
                        pocketsSpawnedThisChunk++;
                    }

                    // Spawn crystal anomalies for matching sites
                    if (meshData.CrystalAnomalies.Count > 0)
                    {
                        var accentColor = PixelPaletteForge.ForSeed(_zoneSeed).Colors.Length > 0 ? PixelPaletteForge.ForSeed(_zoneSeed).Colors[2] : new Color(0.4f, 0.85f, 1.0f);
                        var spireCluster = AetherCrystalSpawner.CreateAnomalySpireCluster(meshData.CrystalAnomalies, _terrainBaseSeed, accentColor);
                        if (spireCluster != null)
                        {
                            Vector3 chunkWorldOrigin = new Vector3(cellMinX, 0f, cellMinZ);
                            spireCluster.Position = site.WorldOrigin - chunkWorldOrigin;

                            GD.Print($"[Crystals] {site.SiteId}: world={site.WorldOrigin}, local={spireCluster.Position}, anomalies={meshData.CrystalAnomalies.Count}");

                            spireCluster.Name = $"Crystals_{site.SiteId}";
                            pair.CrystalMultiMesh = spireCluster;
                            // Parent under pair.Root so the local offset (site.WorldOrigin - chunkWorldOrigin) lands in world space
                            pair.Root.AddChild(spireCluster);
                            _spawnedAnomalies.Add(site.SiteId);
                            TrackChunkSite(cell, site.SiteId);
                        }
                    }
                }
            }
        }
    }

    private void TrackChunkSite(Vector2I cell, string siteId)
    {
        if (!_chunkSiteIds.TryGetValue(cell, out var list))
        {
            list = new System.Collections.Generic.List<string>();
            _chunkSiteIds[cell] = list;
        }
        if (!list.Contains(siteId))
            list.Add(siteId);
    }

    /// <summary>
    /// Spawn a 3D pocket mesh for a cave/dungeon site.
    /// </summary>
    private void SpawnPocketMesh(WorldFeatureSite site, ArrayMesh holeMesh)
    {
        // Apply shared terrain shader material
        var material = PainterAdeptRydia.CreateBiomeMaterial(_zoneSeed);

        var staticBody = new StaticBody3D();
        var collisionShape = new CollisionShape3D();
        var trimeshShape = holeMesh.CreateTrimeshShape();

        var pocketMesh = new MeshInstance3D();
        pocketMesh.Mesh = holeMesh;
        pocketMesh.MaterialOverride = material;

        staticBody.AddChild(pocketMesh);
        AddChild(staticBody);
    }

    /// <summary>
    /// Spawn crystal anomalies for a pocket site.
    /// </summary>
    private void SpawnCrystalAnomalies(WorldFeatureSite site, ArrayMesh holeMesh)
    {
        var meshData = SubterraneanPocketForge.BuildPocketMeshData(_terrainBaseSeed, site, baseVoxelSize: 1.25f);

        if (meshData == null || meshData.Vertices.Length == 0)
            return;

        // Commit mesh on main thread
        var mesh = SubterraneanPocketForge.CommitPocketMeshMainThread(meshData);
        if (mesh == null)
            return;

        var anomalies = meshData.CrystalAnomalies;
        if (anomalies.Count == 0)
            return;

        // Spawn crystal spire cluster
        var multiMeshInstance = CreateAnomalySpireCluster(anomalies, site.WorldOrigin);
        if (multiMeshInstance == null)
            return;

        AddChild(multiMeshInstance);
    }

    private MultiMeshInstance3D? CreateAnomalySpireCluster(List<Vector3> anomalies, Vector3 origin)
    {
        var palette = PixelPaletteForge.ForSeed(_zoneSeed);
        var accentColor = palette.Colors.Length > 0 ? palette.Colors[0] : new Color(0.4f, 0.85f, 1.0f);
        var multiMeshInstance = AetherCrystalSpawner.CreateAnomalySpireCluster(anomalies, _terrainBaseSeed, accentColor);

        if (multiMeshInstance == null)
            return null;

        multiMeshInstance.Position = origin;
        return multiMeshInstance;
    }

    /// <summary>
    /// Recycle a chunk back into the pool.
    /// </summary>
    public void RecycleChunk(Vector2I cell)
    {
        if (!_activeChunks.TryGetValue(cell, out var pair))
        {
            return;
        }

        _activeChunks.Remove(cell);
        DeltaRegistry.ClearDirty(cell);

        // Allow returning to this chunk later to reload its caves and crystal anomalies.
        if (_chunkSiteIds.TryGetValue(cell, out var siteIds))
        {
            foreach (string siteId in siteIds)
            {
                _spawnedPocketSites.Remove(siteId);
                _spawnedAnomalies.Remove(siteId);
            }
            _chunkSiteIds.Remove(cell);
        }

        // Clean up spawned pocket mesh nodes and crystal anomalies
        if (pair.PocketMeshInstance != null && pair.PocketMeshInstance.IsInsideTree())
        {
            pair.PocketMeshInstance.Mesh = null;
            pair.PocketMeshInstance.Position = Vector3.Zero;
            pair.PocketMeshInstance.QueueFree();
            pair.PocketMeshInstance = null;
        }

        if (pair.PocketColShape != null && pair.PocketColShape.IsInsideTree())
        {
            pair.PocketColShape.Shape = null;
            pair.PocketColShape.Transform = Transform3D.Identity;
            pair.PocketColShape.QueueFree();
            pair.PocketColShape = null;
        }

        if (pair.CrystalMultiMesh != null && pair.CrystalMultiMesh.IsInsideTree())
        {
            if (pair.CrystalMultiMesh.Multimesh != null)
                pair.CrystalMultiMesh.Multimesh.VisibleInstanceCount = 0;
            pair.CrystalMultiMesh.QueueFree();
            pair.CrystalMultiMesh = null;
        }

        if (pair.PocketMeshNode != null && pair.PocketMeshNode.IsInsideTree())
        {
            pair.PocketMeshNode.QueueFree();
            pair.PocketMeshNode = null;
        }

        if (pair.AnomalySpireNode != null && pair.AnomalySpireNode.IsInsideTree())
        {
            pair.AnomalySpireNode.QueueFree();
            pair.AnomalySpireNode = null;
        }

        if (pair.MicroScatter != null)
        {
            GroundMicroScatter.Park(pair.MicroScatter);
            pair.MicroScatter.GetParent()?.RemoveChild(pair.MicroScatter);
            _microScatterPool.Push(pair.MicroScatter);
            pair.MicroScatter = null;
        }

        pair.Mesh.Visible = false;
        pair.HoleMesh = null;
        if (pair.Root != null && IsInstanceValid(pair.Root))
            pair.Root.Visible = false;
        if (pair.Shape != null && IsInstanceValid(pair.Shape))
        {
            pair.Shape.Shape = null;
            pair.Shape.Disabled = true;
        }
        pair.HasCollision = false;
        pair.CachedChunkData = null;

        _pool.Add(pair);
    }

    private ChunkPair GetOrCreatePair()
    {
        for (int i = 0; i < _pool.Count; i++)
        {
            var candidate = _pool[i];
            if (!candidate.Mesh.IsInsideTree())
            {
                continue;
            }

            _pool.RemoveAt(i);
            if (candidate.Root != null && IsInstanceValid(candidate.Root))
                candidate.Root.Visible = true;
            candidate.Mesh.Visible = true;
            if (candidate.Shape != null && IsInstanceValid(candidate.Shape))
                candidate.Shape.Disabled = false;
            return candidate;
        }

        // Create a parent Node3D to hold both Mesh and Body together
        var root = new Node3D();
        AddChild(root);

        var mesh = new MeshInstance3D();
        root.AddChild(mesh);

        // Apply default biome material immediately on creation
        mesh.MaterialOverride = PainterAdeptRydia.CreateBiomeMaterial(_zoneSeed);

        var body = new StaticBody3D();
        var collisionShape = new CollisionShape3D();
        body.AddChild(collisionShape);
        root.AddChild(body);

        return new ChunkPair { Root = root, Mesh = mesh, Body = body, Shape = collisionShape };
    }
}
