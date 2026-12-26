using Godot;
using System.Collections.Generic;
using Godot.Collections;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.AetherWeave;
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
    [Export] public float ChunkCellSize { get; set; } = 16.0f;
	[Export] public float ChunkGridSize { get; set; } = 16.0f;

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
        public ArrayMesh? HoleMesh;  // Mesh for pocket/cave sites
        public Node3D Root;  // Parent node that positions both Mesh and Body together
    }

    //public const float ChunkGridSize = 16.0f; 
    public readonly List<ChunkPair> _pool = new();
    public readonly System.Collections.Generic.Dictionary<Vector2I, ChunkPair> _activeChunks = new();
    public int _zoneSeed;
    public int _terrainBaseSeed;

    // Track last spawned chunk cell for Chebyshev distance gating
    private Vector2I _lastCenterCell = Vector2I.Zero;

    public WorldFeatureManifest Manifest { get; set; } = new();
    public TerrainDeltaRegistry DeltaRegistry { get; } = new();

    // Track spawned pocket sites to avoid duplicate mesh generation
    private readonly System.Collections.Generic.HashSet<string> _spawnedPocketSites = new();

    // Track spawned crystal anomalies for cleanup
    private readonly System.Collections.Generic.HashSet<string> _spawnedAnomalies = new();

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

        // Spawn the starfield skybox immediately (it's part of the cartographer system)
        var skybox = StarfieldSkybox.Create(_terrainBaseSeed, "default");
        skybox.Name = "StarfieldSkybox";
        AddChild(skybox);
        _skybox = skybox;

        // Forge the origin chunk synchronously; streaming takes over once Target is set.
        var data = LithoForgeBasalt.Forge(_terrainBaseSeed, Vector2.Zero, (int)ChunkGridSize, ChunkCellSize, padRadius: 12f, activeSites: Manifest.GetSitesInBounds(ZoneManager.Instance.CurrentZone!.BoundingRect).ToList());
        SpawnChunk(Vector2I.Zero, data);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Target == null || !Target.IsInsideTree())
            return;

        Vector3 pos = Target.GlobalPosition;
        float chunkWorldSize = ChunkGridSize * ChunkCellSize; // 64u

        int playerCellX = Mathf.FloorToInt(pos.X / chunkWorldSize + 0.5f);
        int playerCellY = Mathf.FloorToInt(pos.Z / chunkWorldSize + 0.5f);

        float halfDiag = chunkWorldSize * Mathf.Sqrt(2f) * 0.5f;
        float spawnDist = StreamRadius + halfDiag;      // ~69u: cell center close enough to forge
        float recycleDist = StreamRadius + chunkWorldSize * Mathf.Sqrt(2f); // ~114u: far enough to drop

        int windowRadius = Mathf.CeilToInt(recycleDist / chunkWorldSize) + 2; // +2 extends spawn by 1 cell in each direction

        const int MaxChunksPerFrame = 2;
        int chunksSpawnedThisFrame = 0;

        for (int dx = -windowRadius; dx <= windowRadius; dx++)
        {
            for (int dy = -windowRadius; dy <= windowRadius; dy++)
            {
                var cell = new Vector2I(playerCellX + dx, playerCellY + dy);
                float distToCenter = pos.XZ().DistanceTo(new Vector2(cell.X * chunkWorldSize, cell.Y * chunkWorldSize));

                if (distToCenter < spawnDist)
                {
                    if (chunksSpawnedThisFrame < MaxChunksPerFrame && !_activeChunks.ContainsKey(cell))
                    {
                        EnsureChunk(cell);
                        chunksSpawnedThisFrame++;
                    }
                }
                else if (distToCenter > recycleDist && _activeChunks.ContainsKey(cell))
                {
                    RecycleChunk(cell);
                }
            }
        }

        // Update last center cell for Chebyshev distance gating
        _lastCenterCell = new Vector2I(playerCellX, playerCellY);

        // Snap skybox to the active viewport camera so it stays overhead during gameplay
        if (_skybox != null)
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

        var data = LithoForgeBasalt.Forge(_terrainBaseSeed, worldOffset, (int)ChunkGridSize, ChunkCellSize, activeSites: activeSites);
        SpawnChunk(cell, data);
    }

    /// <summary>
    /// Instantiate (or recycle from pool) a chunk at the given grid cell.
    /// </summary>
    public void SpawnChunk(Vector2I cell, LithoForgeBasalt.ChunkData data)
    {
        if (_activeChunks.ContainsKey(cell))
        {
            return;
        }

        ChunkPair pair = GetOrCreatePair();
        pair.Mesh.Visible = true; // Ensure recycled mesh is visible

        var _zone = ZoneManager.Instance.CurrentZone;
        // WHAT: Always assign the main terrain mesh (data.Mesh) to the chunk's MeshInstance3D.
        // WHY: Previously, if data.EntranceHoleMesh was non-null it replaced data.Mesh completely,
        //      discarding all surrounding terrain geometry and rendering only the hole quads.
        // HOW: Bind data.Mesh directly and apply the biome shader material.
        pair.Mesh.Mesh = data.Mesh;
        pair.Mesh.MaterialOverride = PainterAdeptRydia.CreateBiomeMaterial(_zoneSeed);
        
        // Position the Root node (which holds both Mesh and Body)
        float chunkWorldSize = ChunkGridSize * ChunkCellSize;
        pair.Root.Position = new Vector3(cell.X * chunkWorldSize, 0, cell.Y * chunkWorldSize);
        
        pair.Shape.Shape = data.CollisionShape;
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
        
        if (chebyshevDist <= 1 && Manifest != null && _zone != null)
        {
            // Build chunk's world XZ Rect2
            float cellMinX = cell.X * ChunkGridSize * ChunkCellSize;
            float cellMaxX = (cell.X + 1) * ChunkGridSize * ChunkCellSize;
            float cellMinZ = cell.Y * ChunkGridSize * ChunkCellSize;
            float cellMaxZ = (cell.Y + 1) * ChunkGridSize * ChunkCellSize;
            var chunkRect = new Rect2(new Vector2(cellMinX, cellMinZ), new Vector2(ChunkGridSize * ChunkCellSize, ChunkGridSize * ChunkCellSize));

            // Track sites already spawned in this chunk to enforce "1 site per chunk" rule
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
                            // WHAT: Subtract chunkWorldOrigin.Z (not .Y, which is always 0) on the Z axis.
                            // WHY: Using -chunkWorldOrigin.Y left pocket meshes misaligned in Z for any
                            //      chunk where cell.Y != 0.
                            // HOW: Negate X and Z of chunkWorldOrigin to convert world coords to Root-local space.
                            Vector3 chunkWorldOrigin = new Vector3(cellMinX, 0f, cellMinZ);
                            pair.PocketMeshInstance.Position = new Vector3(-chunkWorldOrigin.X, 0f, -chunkWorldOrigin.Z);
                            pair.PocketMeshInstance.Name = $"Pocket_{site.SiteId}";
                            
                            // Apply collision shape
                            var colShape = SubterraneanPocketForge.BuildCollisionShapeMainThread(meshData);
                            if (colShape != null)
                            {
                                pair.PocketColShape = new CollisionShape3D();
                                pair.PocketColShape.Shape = colShape;
                                // Position in local space (same as mesh)
                                pair.PocketColShape.Transform = Transform3D.Identity;
                            }

                            // Log pocket mesh dimensions for debugging
                            GD.Print($"[Pocket] {site.SiteId}: vertices={meshData.Vertices.Length}, anomalies={meshData.CrystalAnomalies.Count}");
                            
                            pair.Root.AddChild(pair.PocketMeshInstance);
                            _spawnedPocketSites.Add(site.SiteId);
                            pocketsSpawnedThisChunk++;
                        }

                        // Spawn crystal anomalies for matching sites
                        if (meshData.CrystalAnomalies.Count > 0)
                        {
                            var accentColor = PixelPaletteForge.ForSeed(_zoneSeed).Colors.Length > 0 ? PixelPaletteForge.ForSeed(_zoneSeed).Colors[2] : new Color(0.4f, 0.85f, 1.0f); // Accent row
                            var spireCluster = AetherCrystalSpawner.CreateAnomalySpireCluster(meshData.CrystalAnomalies, _terrainBaseSeed, accentColor);
                            if (spireCluster != null)
                            {
                                // Convert world origin to local chunk space
                                Vector3 chunkWorldOrigin = new Vector3(cellMinX, 0f, cellMinZ);
                                spireCluster.Position = site.WorldOrigin - chunkWorldOrigin;
                                
                                GD.Print($"[Crystals] {site.SiteId}: world={site.WorldOrigin}, local={spireCluster.Position}, anomalies={meshData.CrystalAnomalies.Count}");
                                
                                spireCluster.Name = $"Crystals_{site.SiteId}";
                                pair.CrystalMultiMesh = spireCluster;
                                AddChild(spireCluster);
                                _spawnedAnomalies.Add(site.SiteId);
                            }
                        }
                    }
                }
            }
        }

        _activeChunks[cell] = pair;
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

        // Clean up spawned pocket mesh nodes and crystal anomalies
        if (pair.PocketMeshInstance != null && pair.PocketMeshInstance.IsInsideTree())
        {
            pair.PocketMeshInstance.QueueFree();
            pair.PocketMeshInstance = null;
        }

        if (pair.PocketColShape != null && pair.PocketColShape.IsInsideTree())
        {
            pair.PocketColShape.QueueFree();
            pair.PocketColShape = null;
        }

        if (pair.CrystalMultiMesh != null && pair.CrystalMultiMesh.IsInsideTree())
        {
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

        pair.Mesh.Visible = false;
        pair.HoleMesh = null;
        
        // Clear pocket mesh references (don't free, just reset)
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
            candidate.Mesh.Visible = true;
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
