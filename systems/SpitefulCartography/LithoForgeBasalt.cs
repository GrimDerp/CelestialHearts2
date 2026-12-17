using Godot;
using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.SpitefulCartography;

[System.Flags]
public enum CoarseNeighborFlags
{
    None  = 0,
    North = 1 << 0, // -Z edge
    South = 1 << 1, // +Z edge
    West  = 1 << 2, // -X edge
    East  = 1 << 3  // +X edge
}

/// <summary>
/// Pure-data terrain forge. Runs on worker threads: zero scene tree access.
/// Produces heightfield + mesh arrays + collision shape for one chunk.
/// </summary>
public static class LithoForgeBasalt
{
    public struct ChunkData
    {
        public float[] HeightData;
        public Vector3[] Vertices;
        public Vector3[] Normals;
        public Vector2[] Uvs;
        public int[] Indices;
        public HeightMapShape3D CollisionShape;
        public int GridSize;
        public float CellSize;
    }

    /// <summary>
    /// Forge one terrain chunk. Safe to call from a worker thread.
    /// </summary>
    public static ChunkData Forge(int seed, int gridSize, float cellSize, float padRadius = 0f)
    {
        var noise = new FastNoiseLite();
        noise.Seed = seed;
        noise.Frequency = 0.08f / cellSize;
        noise.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;

        var heightData = new float[gridSize * gridSize];
        float center = (gridSize - 1) / 2f * cellSize;
        for (int z = 0; z < gridSize; z++)
        {
            for (int x = 0; x < gridSize; x++)
            {
                float n = noise.GetNoise2D(x * cellSize, z * cellSize);
                float h = n * 4.0f + 4.0f;

                // Flatten a landing pad around the chunk center (world origin).
                if (padRadius > 0f)
                {
                    float wx = x * cellSize - center;
                    float wz = z * cellSize - center;
                    if (Mathf.Sqrt(wx * wx + wz * wz) < padRadius)
                        h = 4.0f;
                }

                heightData[z * gridSize + x] = h;
            }
        }
		//Vertex Stitching (Eliminates T-Junction Cracks)
		//After generating the height grid float[,] heights of size (vertsPerSide, vertsPerSide) 
		//where vertsPerSide = (gridSize / lodStep) + 1, snap odd border vertices whenever that 
		//edge touches a lower-resolution neighbor:
		
		static void StitchBorders(float[,] heights, int vertsPerSide, CoarseNeighborFlags coarseEdges)
		{

    int last = vertsPerSide - 1;

    if (coarseEdges.HasFlag(CoarseNeighborFlags.North))
        for (int x = 1; x < last; x += 2)
            heights[x, 0] = (heights[x - 1, 0] + heights[x + 1, 0]) * 0.5f;

    if (coarseEdges.HasFlag(CoarseNeighborFlags.South))
        for (int x = 1; x < last; x += 2)
            heights[x, last] = (heights[x - 1, last] + heights[x + 1, last]) * 0.5f;

    if (coarseEdges.HasFlag(CoarseNeighborFlags.West))
        for (int z = 1; z < last; z += 2)
            heights[0, z] = (heights[0, z - 1] + heights[0, z + 1]) * 0.5f;

    if (coarseEdges.HasFlag(CoarseNeighborFlags.East))
        for (int z = 1; z < last; z += 2)
            heights[last, z] = (heights[last, z - 1] + heights[last, z + 1]) * 0.5f;
}


        var vertices = new Vector3[gridSize * gridSize];
        var normals = new Vector3[gridSize * gridSize];
        var uvs = new Vector2[gridSize * gridSize];
        for (int z = 0; z < gridSize; z++)
        {
            for (int x = 0; x < gridSize; x++)
            {
                int i = z * gridSize + x;
                float h = heightData[i];
                vertices[i] = new Vector3(x * cellSize - center, h, z * cellSize - center);

                float hx = x > 0 ? heightData[z * gridSize + x - 1] : h;
                float hx2 = x < gridSize - 1 ? heightData[z * gridSize + x + 1] : h;
                float hz = z > 0 ? heightData[(z - 1) * gridSize + x] : h;
                float hz2 = z < gridSize - 1 ? heightData[(z + 1) * gridSize + x] : h;

                Vector3 v1 = new Vector3(cellSize, hx2 - hx, 0);
                Vector3 v2 = new Vector3(0, hz2 - hz, cellSize);
                normals[i] = v1.Cross(v2).Normalized();

                uvs[i] = new Vector2(x * cellSize, z * cellSize);
            }
        }

        var indices = new int[(gridSize - 1) * (gridSize - 1) * 6];
        int idx = 0;
        for (int z = 0; z < gridSize - 1; z++)
        {
            for (int x = 0; x < gridSize - 1; x++)
            {
                int a = z * gridSize + x;
                int b = a + 1;
                int c = a + gridSize;
                int d = c + 1;

                indices[idx++] = a; indices[idx++] = b; indices[idx++] = c;
                indices[idx++] = b; indices[idx++] = d; indices[idx++] = c;
            }
        }

        var collisionShape = new HeightMapShape3D();
        collisionShape.MapWidth = gridSize;
        collisionShape.MapDepth = gridSize;

        // HeightMapShape3D uses 1-unit grid spacing centered on the body origin.
        // Scale the body by cellSize (uniform, Jolt-supported) and pre-scale
        // heights by the inverse so world heights match the mesh exactly.
        var mapData = new float[gridSize * gridSize];
        for (int i = 0; i < heightData.Length; i++)
            mapData[i] = heightData[i] / cellSize;
        collisionShape.MapData = mapData;

        return new ChunkData
        {
            HeightData = heightData,
            Vertices = vertices,
            Normals = normals,
            Uvs = uvs,
            Indices = indices,
            CollisionShape = collisionShape,
            GridSize = gridSize,
            CellSize = cellSize,
        };
    }
}
