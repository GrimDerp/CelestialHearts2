using Godot;
using System.Collections.Generic;
using Godot.Collections;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Main-thread pooler/recycler. Tracks the ship's position, requests chunk data
/// from LithoForgeBasalt, and assigns pooled MeshInstance3D + StaticBody3D pairs.
/// </summary>
public partial class SpitefulCartographer : Node3D
{
    [Export] public int ChunkGridSize { get; set; } = 32;
    [Export] public float ChunkCellSize { get; set; } = 2.0f;

    private struct ChunkPair
    {
        public MeshInstance3D Mesh;
        public StaticBody3D Body;
        public CollisionShape3D Shape;
    }

    private readonly List<ChunkPair> _pool = new();
    private readonly System.Collections.Generic.Dictionary<Vector2I, ChunkPair> _activeChunks = new();
    private int _zoneSeed;

    public override void _Ready()
    {
        var zone = ZoneManager.Instance.CurrentZone;
        if (zone == null)
        {
            GD.PushWarning("SpitefulCartographer: no current zone, skipping terrain forge.");
            return;
        }

        // Palette seed derives from world seed + zone id (not zone.Seed), so the look
        // stays in lockstep with dialogue/quest seeds even if the terrain re-rolls.
        _zoneSeed = TracerySeedRegistry.Derive(ZoneManager.Instance.WorldSeed, "palette:" + zone.Id);

        // Stub-first: forge one chunk synchronously at the origin.
        // Worker-thread offload lands with the intro flight system.
        // Terrain noise rides the same Tracery chain as the palette — hills and hues
        // are born from one seed, so a zone always looks like it sounds.
        int terrainSeed = TracerySeedRegistry.Derive(ZoneManager.Instance.WorldSeed, "terrain:" + zone.Id);
        var data = LithoForgeBasalt.Forge(terrainSeed, ChunkGridSize, ChunkCellSize, padRadius: 12f);
        SpawnChunk(Vector2I.Zero, data);
    }

    public override void _PhysicsProcess(double delta)
    {
        // Stub: ship position is fixed at origin until the intro flight lands.
        // TODO: track real ship coords and request/recycle chunks by distance.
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

        var arrayMesh = new ArrayMesh();
        var arrays = new Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = data.Vertices;   // 0: VERTEX
        arrays[(int)Mesh.ArrayType.Normal] = data.Normals;    // 1: NORMAL
        arrays[(int)Mesh.ArrayType.TexUV] = data.Uvs;         // 4: TEX_UV
        arrays[(int)Mesh.ArrayType.Index] = data.Indices;     // 12: INDEX
        arrayMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);

        pair.Mesh.Mesh = arrayMesh;
        pair.Mesh.MaterialOverride = PainterAdeptRydia.CreateBiomeMaterial(_zoneSeed);
        pair.Mesh.Position = new Vector3(cell.X * ChunkGridSize * ChunkCellSize, 0, cell.Y * ChunkGridSize * ChunkCellSize);
        pair.Shape.Shape = data.CollisionShape;
        // Forge pre-scales map heights by 1/cellSize; scale the body to match.
        pair.Body.Scale = new Vector3(ChunkCellSize, ChunkCellSize, ChunkCellSize);
        pair.Body.Position = pair.Mesh.Position;

        PainterAdeptRydia.ApplyBiomeColor(pair.Mesh, _zoneSeed);

        _activeChunks[cell] = pair;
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
        pair.Mesh.Visible = false;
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

        var mesh = new MeshInstance3D();
        AddChild(mesh);

        var body = new StaticBody3D();
        var collisionShape = new CollisionShape3D();
        body.AddChild(collisionShape);
        AddChild(body);

        return new ChunkPair { Mesh = mesh, Body = body, Shape = collisionShape };
    }
}
