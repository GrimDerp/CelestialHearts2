using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Tracery;
using SpitefulCartography;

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
/// Pure-data terrain forge. Safe to call from worker threads: zero scene tree access.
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
        public ArrayMesh Mesh;
        public ConcavePolygonShape3D CollisionShape;
        public ArrayMesh? EntranceHoleMesh;
        public int GridSize;
        public float CellSize;
    }

    public static ChunkData Forge(int seed, int gridSize, float cellSize, float padRadius = 0f)
    {
        return Forge(seed, Vector2.Zero, gridSize, cellSize, padRadius: padRadius);
    }

    public static ChunkData Forge(
        int seed,
        Vector2 worldOffset,
        int gridSize,
        float cellSize,
        int lodStep = 1,
        CoarseNeighborFlags coarseEdges = CoarseNeighborFlags.None,
        IReadOnlyList<WorldFeatureSite>? activeSites = null,
        bool buildCollision = true,
        float padRadius = 0f)
    {
        int step = Mathf.Max(1, lodStep);
        int cellsPerSide = Mathf.Max(1, gridSize / step);
        int vertsPerSide = cellsPerSide + 1;
        float stepSize = cellSize * step;

        float[,] heights = new float[vertsPerSide, vertsPerSide];
        float[] flatHeights = new float[vertsPerSide * vertsPerSide];

        for (int z = 0; z < vertsPerSide; z++)
        {
            for (int x = 0; x < vertsPerSide; x++)
            {
                float wx = worldOffset.X + x * stepSize;
                float wz = worldOffset.Y + z * stepSize;
                float h = SampleWorldHeight(seed, wx, wz, padRadius);
                heights[x, z] = h;
                flatHeights[z * vertsPerSide + x] = h;
            }
        }

        StitchBorders(heights, vertsPerSide, coarseEdges);

        int capacity = vertsPerSide * vertsPerSide + vertsPerSide * 4;
        var verts = new List<Vector3>(capacity);
        var normals = new List<Vector3>(capacity);
        var uvs = new List<Vector2>(capacity);

        for (int z = 0; z < vertsPerSide; z++)
        {
            for (int x = 0; x < vertsPerSide; x++)
            {
                float localX = x * stepSize;
                float localZ = z * stepSize;
                verts.Add(new Vector3(localX, heights[x, z], localZ));
                uvs.Add(new Vector2((float)x / cellsPerSide, (float)z / cellsPerSide));

                float hL = heights[Mathf.Max(0, x - 1), z];
                float hR = heights[Mathf.Min(vertsPerSide - 1, x + 1), z];
                float hD = heights[x, Mathf.Max(0, z - 1)];
                float hU = heights[x, Mathf.Min(vertsPerSide - 1, z + 1)];
                normals.Add(new Vector3(hL - hR, 2f * stepSize, hD - hU).Normalized());
            }
        }

        var indices = new List<int>(cellsPerSide * cellsPerSide * 6 + vertsPerSide * 24);
        var colFaces = buildCollision ? new List<Vector3>(cellsPerSide * cellsPerSide * 6) : null;
        var holeVerts = new List<Vector3>();
        var holeNormals = new List<Vector3>();
        var holeUvs = new List<Vector2>();
        var holeIndices = new List<int>();

        for (int z = 0; z < cellsPerSide; z++)
        {
            for (int x = 0; x < cellsPerSide; x++)
            {
                int a = z * vertsPerSide + x;
                int b = a + 1;
                int c = a + vertsPerSide;
                int d = c + 1;

                // Carve cave entrance opening when near-LOD quad falls inside EntranceRadius
                if (step == 1 && activeSites != null && activeSites.Count > 0 &&
                    IsInsideCaveEntrance(worldOffset, x, z, stepSize, activeSites))
                {
                    int baseIdx = holeVerts.Count;
                    holeVerts.Add(verts[a]); holeVerts.Add(verts[b]); holeVerts.Add(verts[c]); holeVerts.Add(verts[d]);
                    holeNormals.Add(normals[a]); holeNormals.Add(normals[b]); holeNormals.Add(normals[c]); holeNormals.Add(normals[d]);
                    holeUvs.Add(uvs[a]); holeUvs.Add(uvs[b]); holeUvs.Add(uvs[c]); holeUvs.Add(uvs[d]);

                    holeIndices.Add(baseIdx);     holeIndices.Add(baseIdx + 1); holeIndices.Add(baseIdx + 2);
                    holeIndices.Add(baseIdx + 1); holeIndices.Add(baseIdx + 3); holeIndices.Add(baseIdx + 2);
                    continue;
                }

                // Clockwise (+Y up) winding
                indices.Add(a); indices.Add(b); indices.Add(c);
                indices.Add(b); indices.Add(d); indices.Add(c);

                if (colFaces != null)
                {
                    colFaces.Add(verts[a]); colFaces.Add(verts[b]); colFaces.Add(verts[c]);
                    colFaces.Add(verts[b]); colFaces.Add(verts[d]); colFaces.Add(verts[c]);
                }
            }
        }

        // Attach perimeter skirts (adds matching entries to verts, normals, uvs, and indices)
        AppendSkirts(verts, normals, uvs, indices, vertsPerSide, skirtDepth: 4.5f);

        ArrayMesh? entranceMesh = null;
        if (holeIndices.Count > 0)
        {
            var holeArrays = new Godot.Collections.Array();
            holeArrays.Resize((int)Mesh.ArrayType.Max);
            holeArrays[(int)Mesh.ArrayType.Vertex] = holeVerts.ToArray();
            holeArrays[(int)Mesh.ArrayType.Normal] = holeNormals.ToArray();
            holeArrays[(int)Mesh.ArrayType.TexUV] = holeUvs.ToArray();
            holeArrays[(int)Mesh.ArrayType.Index] = holeIndices.ToArray();

            entranceMesh = new ArrayMesh();
            entranceMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, holeArrays);
        }

        var vertArr = verts.ToArray();
        var normArr = normals.ToArray();
        var uvArr = uvs.ToArray();
        var idxArr = indices.ToArray();

        var meshArrays = new Godot.Collections.Array();
        meshArrays.Resize((int)Mesh.ArrayType.Max);
        meshArrays[(int)Mesh.ArrayType.Vertex] = vertArr;
        meshArrays[(int)Mesh.ArrayType.Normal] = normArr;
        meshArrays[(int)Mesh.ArrayType.TexUV] = uvArr;
        meshArrays[(int)Mesh.ArrayType.Index] = idxArr;

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, meshArrays);

        ConcavePolygonShape3D? colShape = null;
        if (buildCollision && colFaces != null && colFaces.Count > 0)
        {
            colShape = new ConcavePolygonShape3D();
            colShape.SetFaces(colFaces.ToArray());
        }

        return new ChunkData
        {
            HeightData = flatHeights,
            Vertices = vertArr,
            Normals = normArr,
            Uvs = uvArr,
            Indices = idxArr,
            Mesh = mesh,
            CollisionShape = colShape,
            EntranceHoleMesh = entranceMesh,
            GridSize = gridSize,
            CellSize = cellSize
        };
    }

    /// <summary>
    /// Builds a localized ConcavePolygonShape3D ONLY for quads inside cellBounds (clamped to chunk dimensions).
    /// Always reads step-1 resolution vertices and honors IsInsideCaveEntrance exclusions identically to Forge().
    /// </summary>
    public static ConcavePolygonShape3D? ForgeLocalCollision(
        ChunkData chunk,
        Vector2 worldOffset,
        Rect2I cellBounds,
        IReadOnlyList<WorldFeatureSite>? activeSites = null)
    {
        if (chunk.Vertices == null || chunk.GridSize <= 0)
            return null;

        int gridSize = chunk.GridSize;
        int vertsPerSide = gridSize + 1;
        if (chunk.Vertices.Length < vertsPerSide * vertsPerSide)
            return null;

        int x0 = Mathf.Clamp(cellBounds.Position.X, 0, gridSize);
        int z0 = Mathf.Clamp(cellBounds.Position.Y, 0, gridSize);
        int x1 = Mathf.Clamp(cellBounds.End.X, 0, gridSize);
        int z1 = Mathf.Clamp(cellBounds.End.Y, 0, gridSize);
        if (x1 <= x0 || z1 <= z0)
            return null;

        var faces = new List<Vector3>((x1 - x0) * (z1 - z0) * 6);
        for (int z = z0; z < z1; z++)
        {
            for (int x = x0; x < x1; x++)
            {
                if (activeSites != null && activeSites.Count > 0 &&
                    IsInsideCaveEntrance(worldOffset, x, z, chunk.CellSize, activeSites))
                {
                    continue;
                }

                int a = z * vertsPerSide + x;
                int b = a + 1;
                int c = a + vertsPerSide;
                int d = c + 1;

                faces.Add(chunk.Vertices[a]); faces.Add(chunk.Vertices[b]); faces.Add(chunk.Vertices[c]);
                faces.Add(chunk.Vertices[b]); faces.Add(chunk.Vertices[d]); faces.Add(chunk.Vertices[c]);
            }
        }

        if (faces.Count < 3)
            return null;

        var shape = new ConcavePolygonShape3D();
        shape.SetFaces(faces.ToArray());
        return shape;
    }

    /// <summary>
    /// Lazy full-chunk collision promotion from cached render-only ChunkData (step-1 resolution).
    /// </summary>
    public static ConcavePolygonShape3D? ForgeFullChunkCollision(
        ChunkData chunk,
        Vector2 worldOffset,
        IReadOnlyList<WorldFeatureSite>? activeSites = null) =>
        ForgeLocalCollision(chunk, worldOffset, new Rect2I(0, 0, chunk.GridSize, chunk.GridSize), activeSites);

    public static float SampleWorldHeight(int seed, float x, float z, float padRadius = 0f)
    {
        float dist = Mathf.Sqrt(x * x + z * z);
        float flatten = padRadius > 0f ? Mathf.Clamp((dist - padRadius) / 16f, 0f, 1f) : 1f;

        float sx = x * 0.015f;
        float sz = z * 0.015f;
        float h = CartographerMath.Fbm2D(sx, sz, seed);

        // Keep starting flatlands gentle while ramping mountain/cliff regions up to 55–85m relief.
        float originCalm = Mathf.SmoothStep(48f, 180f, dist);
        float continentMask = CartographerMath.SampleContinentalMask(sx, sz, seed) * originCalm;
        float amplitude = Mathf.Lerp(18f, 80f, continentMask);

        return h * amplitude * flatten;
    }

    public static void AppendSkirts(
        List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs,
        List<int> indices, int n, float skirtDepth)
    {
        var ring = new List<int>(n * 4);
        for (int x = 0; x < n; x++) ring.Add(x); // North (z = 0)
        for (int z = 1; z < n; z++) ring.Add(z * n + (n - 1)); // East (x = n-1)
        for (int x = n - 2; x >= 0; x--) ring.Add((n - 1) * n + x); // South (z = n-1)
        for (int z = n - 2; z >= 1; z--) ring.Add(z * n); // West (x = 0)

        int count = ring.Count;
        int skirtStart = verts.Count;
        for (int i = 0; i < count; i++)
        {
            Vector3 p = verts[ring[i]];
            verts.Add(new Vector3(p.X, p.Y - skirtDepth, p.Z));
            normals.Add(normals[ring[i]]);
            uvs.Add(uvs[ring[i]]);
        }

        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            int t0 = ring[i];
            int t1 = ring[next];
            int b0 = skirtStart + i;
            int b1 = skirtStart + next;
            indices.Add(t0); indices.Add(t1); indices.Add(b0);
            indices.Add(t1); indices.Add(b1); indices.Add(b0);
        }
    }

    /// <summary>Eliminates T-junction cracks by snapping odd border vertices to neighbor midpoints.</summary>
    private static void StitchBorders(float[,] heights, int vertsPerSide, CoarseNeighborFlags coarseEdges)
    {
        int last = vertsPerSide - 1;

        if ((coarseEdges & CoarseNeighborFlags.North) != 0)
            for (int x = 1; x < last; x += 2)
                heights[x, 0] = (heights[x - 1, 0] + heights[x + 1, 0]) * 0.5f;

        if ((coarseEdges & CoarseNeighborFlags.South) != 0)
            for (int x = 1; x < last; x += 2)
                heights[x, last] = (heights[x - 1, last] + heights[x + 1, last]) * 0.5f;

        if ((coarseEdges & CoarseNeighborFlags.West) != 0)
            for (int z = 1; z < last; z += 2)
                heights[0, z] = (heights[0, z - 1] + heights[0, z + 1]) * 0.5f;

        if ((coarseEdges & CoarseNeighborFlags.East) != 0)
            for (int z = 1; z < last; z += 2)
                heights[last, z] = (heights[last, z - 1] + heights[last, z + 1]) * 0.5f;
    }

    public static bool IsInsideCaveEntrance(
        Vector2 worldOffset, int cellX, int cellZ, float stepSize,
        IReadOnlyList<WorldFeatureSite> sites)
    {
        float minX = worldOffset.X + cellX * stepSize;
        float maxX = minX + stepSize;
        float minZ = worldOffset.Y + cellZ * stepSize;
        float maxZ = minZ + stepSize;

        foreach (var s in sites)
        {
            float effectiveRadius = s.EntranceRadius > 0.1f
                ? s.EntranceRadius
                : (s.Kind == FeatureKind.Cave || s.Kind == FeatureKind.Dungeon ? 5.5f : 0f);
            if (effectiveRadius <= 0f) continue;

            // Closest point on the quad XZ bounds to the site center so narrow cave mouths
            // never get skipped between quad centers.
            float closestX = Mathf.Clamp(s.WorldOrigin.X, minX, maxX);
            float closestZ = Mathf.Clamp(s.WorldOrigin.Z, minZ, maxZ);
            float dx = closestX - s.WorldOrigin.X;
            float dz = closestZ - s.WorldOrigin.Z;
            if ((dx * dx + dz * dz) < (effectiveRadius * effectiveRadius))
                return true;
        }
        return false;
    }
}



/* old version, groovy but had some weird issues.
using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Tracery;
using SpitefulCartography;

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
        public ArrayMesh Mesh;
        public ConcavePolygonShape3D CollisionShape;
        public ArrayMesh? EntranceHoleMesh;  // Trimesh for cave/dungeon openings
        public int GridSize;
        public float CellSize;
    }

    /// <summary>Shared vertex array across Forge() calls.</summary>
    private static List<Vector3> verts = new();
    private static List<Vector3> normals = new();
    private static List<Vector2> uvs = new();
    private static List<int> indices = new();

    /// <summary>
    /// Forge one terrain chunk with default world offset (centered). Safe to call from a worker thread.
    /// </summary>
    public static ChunkData Forge(int seed, int gridSize, float cellSize, float padRadius = 0f)
    {
        return Forge(seed, Vector2.Zero, gridSize, cellSize, padRadius: padRadius);
    }

    /// <summary>
    /// Forge one terrain chunk. Safe to call from a worker thread.
    /// </summary>
    public static ChunkData Forge(
        int seed,
        Vector2 worldOffset,
        int gridSize,
        float cellSize,
        int lodStep = 1,
        CoarseNeighborFlags coarseEdges = CoarseNeighborFlags.None,
        IReadOnlyList<WorldFeatureSite>? activeSites = null,
        bool buildCollision = true,
        float padRadius = 0f)
    {
        int step = Mathf.Max(1, lodStep);
        int cellsPerSide = gridSize / step;
        int vertsPerSide = cellsPerSide + 1;
        float stepSize = cellSize * step;
        float[,] heights = new float[vertsPerSide, vertsPerSide];
        for (int z = 0; z < vertsPerSide; z++)
        {
            for (int x = 0; x < vertsPerSide; x++)
            {
                float wx = worldOffset.X + x * stepSize;
                float wz = worldOffset.Y + z * stepSize;
                heights[x, z] = SampleWorldHeight(seed, wx, wz, padRadius);
            }
        }
        StitchBorders(heights, vertsPerSide, coarseEdges);

        var vertices = new List<Vector3>(vertsPerSide * vertsPerSide + vertsPerSide * 4);
        var holeVerts = new List<Vector3>();  // Entrance holes
        var holeNormals = new List<Vector3>();
        var holeUvs = new List<Vector2>();
        var normals = new List<Vector3>(vertsPerSide * vertsPerSide + vertsPerSide * 4);
        for (int z = 0; z < vertsPerSide; z++)
        {
            for (int x = 0; x < vertsPerSide; x++)
            {
                float worldX = x * stepSize;
                float worldZ = z * stepSize;
                verts.Add(new Vector3(worldX, heights[x, z], worldZ));
                uvs.Add(new Vector2((float)x / cellsPerSide, (float)z / cellsPerSide));
                float hL = heights[Mathf.Max(0, x - 1), z];
                float hR = heights[Mathf.Min(vertsPerSide - 1, x + 1), z];
                float hD = heights[x, Mathf.Max(0, z - 1)];
                float hU = heights[x, Mathf.Min(vertsPerSide - 1, z + 1)];
                normals.Add(new Vector3(hL - hR, 2f * stepSize, hD - hU).Normalized());
            }
        }

        var indices = new List<int>(cellsPerSide * cellsPerSide * 6);
        var colFaces = buildCollision ? new List<Vector3>(cellsPerSide * cellsPerSide * 6) : null;
        var entranceHoleIndices = new List<int>();  // Collect quad indices for cave entrances

        for (int z = 0; z < cellsPerSide; z++)
        {
            for (int x = 0; x < cellsPerSide; x++)
            {
                int a = z * vertsPerSide + x;
                int b = a + 1;
                int c = a + vertsPerSide;
                int d = c + 1;

                // Carve cave entrance opening when near-LOD quad falls inside EntranceRadius
                if (step == 1 && activeSites != null)
                {
                    var siteRects = new List<Rect2>();
                    foreach (var s in activeSites)
                    {
                        if (s.EntranceRadius <= 0f) continue;
                        float wx = worldOffset.X + (x + 0.5f) * stepSize;
                        float wz = worldOffset.Y + (z + 0.5f) * stepSize;
                        float dx = wx - s.WorldOrigin.X;
                        float dz = wz - s.WorldOrigin.Z;
                        if ((dx * dx + dz * dz) < (s.EntranceRadius * s.EntranceRadius))
                            siteRects.Add(new Rect2(
                                new Vector2(s.WorldOrigin.X - s.EntranceRadius, s.WorldOrigin.Z - s.EntranceRadius),
                                new Vector2(s.EntranceRadius * 2f, s.EntranceRadius * 2f)
                            ));
                    }

                    if (siteRects.Count > 0)
                    {
                        // Find which site this quad intersects
                        float worldX = worldOffset.X + (x + 0.5f) * stepSize;
                        float worldZ = worldOffset.Y + (z + 0.5f) * stepSize;
                        Rect2 quadRect = new Rect2(worldX, worldZ, stepSize, stepSize);
                        var intersectingSite = siteRects.Find(r => r.Intersects(quadRect));
                        if (intersectingSite != null)
                        {
                            // Add quad indices to entrance hole mesh (will be converted to trimesh later)
                            entranceHoleIndices.Add(a); entranceHoleIndices.Add(b); entranceHoleIndices.Add(c);
                            entranceHoleIndices.Add(b); entranceHoleIndices.Add(d); entranceHoleIndices.Add(c);
                            // Add collision faces for the hole boundary (ring around opening)
                            if (colFaces != null)
                            {
                                colFaces.Add(verts[a]); colFaces.Add(verts[b]); colFaces.Add(new Vector3((worldX + worldZ) * 0.5f, verts[b].Y, (worldZ + worldX) * 0.5f));
                                colFaces.Add(verts[b]); colFaces.Add(verts[c]); colFaces.Add(new Vector3((worldZ + worldX) * 0.5f, verts[c].Y, (worldX + worldZ) * 0.5f));
                            }
                            continue;
                        }
                    }
                }

                // Clockwise (+Y up) winding
                indices.Add(a); indices.Add(b); indices.Add(c);
                indices.Add(b); indices.Add(d); indices.Add(c);
                if (colFaces != null)
                {
                    colFaces.Add(verts[a]); colFaces.Add(verts[b]); colFaces.Add(verts[c]);
                    colFaces.Add(verts[b]); colFaces.Add(verts[d]); colFaces.Add(verts[c]);
                }
            }
        }

        // Build trimesh collision shape for entrance holes if any
        ArrayMesh? entranceMesh = null;
        if (entranceHoleIndices.Count > 0)
        {
            var holeArrays = new Godot.Collections.Array();
            holeArrays.Resize((int)Mesh.ArrayType.Max);
            holeArrays[(int)Mesh.ArrayType.Vertex] = holeVerts.ToArray();
            holeArrays[(int)Mesh.ArrayType.Normal] = holeNormals.ToArray();
            holeArrays[(int)Mesh.ArrayType.TexUV] = holeUvs.ToArray();
            holeArrays[(int)Mesh.ArrayType.Index] = entranceHoleIndices.ToArray();

            entranceMesh = new ArrayMesh();
            entranceMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, holeArrays);
        }

        var meshArrays = new Godot.Collections.Array();
        meshArrays.Resize((int)Mesh.ArrayType.Max);
        meshArrays[(int)Mesh.ArrayType.Vertex] = verts.ToArray();
        meshArrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        meshArrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        meshArrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, meshArrays);

        // Build collision shape using ConcavePolygonShape3D
        ConcavePolygonShape3D? colShape = null;
        if (buildCollision && colFaces != null && colFaces.Count > 0)
        {
            colShape = new ConcavePolygonShape3D();
            colShape.SetFaces(colFaces.ToArray());
        }

        return new ChunkData
        {
            Mesh = mesh,
            CollisionShape = colShape,
            EntranceHoleMesh = entranceMesh,
            GridSize = gridSize,
            CellSize = cellSize
        };
    }

    /// <summary>
    /// Sample world height at a given (x, z) coordinate using the same noise function as Forge().
    /// </summary>
    /// <summary>
    /// Builds a localized ConcavePolygonShape3D ONLY for quads inside cellBounds (clamped to chunk dimensions).
    /// Always reads step-1 resolution vertices and honors IsInsideCaveEntrance exclusions identically to Forge().
    /// </summary>
    public static ConcavePolygonShape3D? ForgeLocalCollision(
        ChunkData chunk,
        Vector2 worldOffset,
        Rect2I cellBounds,
        IReadOnlyList<WorldFeatureSite>? activeSites = null)
    {
        if (chunk.Vertices == null || chunk.GridSize <= 0)
            return null;

        int gridSize = chunk.GridSize;
        int vertsPerSide = gridSize + 1;
        if (chunk.Vertices.Length < vertsPerSide * vertsPerSide)
            return null;

        int x0 = Mathf.Clamp(cellBounds.Position.X, 0, gridSize);
        int z0 = Mathf.Clamp(cellBounds.Position.Y, 0, gridSize);
        int x1 = Mathf.Clamp(cellBounds.End.X, 0, gridSize);
        int z1 = Mathf.Clamp(cellBounds.End.Y, 0, gridSize);
        if (x1 <= x0 || z1 <= z0)
            return null;

        var faces = new List<Vector3>((x1 - x0) * (z1 - z0) * 6);
        for (int z = z0; z < z1; z++)
        {
            for (int x = x0; x < x1; x++)
            {
                if (activeSites != null && activeSites.Count > 0 &&
                    IsInsideCaveEntrance(worldOffset, x, z, chunk.CellSize, activeSites))
                {
                    continue;
                }

                int a = z * vertsPerSide + x;
                int b = a + 1;
                int c = a + vertsPerSide;
                int d = c + 1;

                faces.Add(chunk.Vertices[a]); faces.Add(chunk.Vertices[b]); faces.Add(chunk.Vertices[c]);
                faces.Add(chunk.Vertices[b]); faces.Add(chunk.Vertices[d]); faces.Add(chunk.Vertices[c]);
            }
        }

        if (faces.Count < 3)
            return null;

        var shape = new ConcavePolygonShape3D();
        shape.SetFaces(faces.ToArray());
        return shape;
    }

    /// <summary>
    /// Lazy full-chunk collision promotion from cached render-only ChunkData (step-1 resolution).
    /// </summary>
    public static ConcavePolygonShape3D? ForgeFullChunkCollision(
        ChunkData chunk,
        Vector2 worldOffset,
        IReadOnlyList<WorldFeatureSite>? activeSites = null) =>
        ForgeLocalCollision(chunk, worldOffset, new Rect2I(0, 0, chunk.GridSize, chunk.GridSize), activeSites);

    public static float SampleWorldHeight(int seed, float x, float z, float padRadius = 0f)
    {
        float dist = Mathf.Sqrt(x * x + z * z);
        float flatten = padRadius > 0f ? Mathf.Clamp((dist - padRadius) / 16f, 0f, 1f) : 1f;

        float sx = x * 0.015f;
        float sz = z * 0.015f;
        float h = CartographerMath.Fbm2D(sx, sz, seed);

        // Keep starting flatlands gentle while ramping mountain/cliff regions up to 55–85m relief.
        float originCalm = Mathf.SmoothStep(48f, 180f, dist);
        float continentMask = CartographerMath.SampleContinentalMask(sx, sz, seed) * originCalm;
        float amplitude = Mathf.Lerp(18f, 80f, continentMask);

        return h * amplitude * flatten;
    }

    public static void AppendSkirts(
        List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs,
        List<int> indices, int n, float skirtDepth)
    {
        // Collect top perimeter indices in clockwise order: North -> East -> South -> West
        var ring = new List<int>(n * 4);
        for (int x = 0; x < n; x++)
            ring.Add(x); // North (z = 0)
        for (int z = 1; z < n; z++) ring.Add(z * n + (n - 1)); // East (x = n-1)
        for (int x = n - 2; x >= 0; x--) ring.Add((n - 1) * n + x); // South (z = n-1)
        for (int z = n - 2; z >= 1; z--) ring.Add(z * n); // West (x = 0)
        int count = ring.Count;
        int skirtStart = verts.Count;
        for (int i = 0; i < count; i++)
        {
            Vector3 p = verts[ring[i]];
            verts.Add(new Vector3(p.X, p.Y - skirtDepth, p.Z));
            normals.Add(normals[ring[i]]);
            uvs.Add(uvs[ring[i]]);
        }
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            int t0 = ring[i];
            int t1 = ring[next];
            int b0 = skirtStart + i;
            int b1 = skirtStart + next;
            indices.Add(t0); indices.Add(t1); indices.Add(b0);
            indices.Add(t1); indices.Add(b1); indices.Add(b0);
        }
    }


    /// <summary>Smooths heightfield edges by blending with neighboring chunks.</summary>
    private static void StitchBorders(float[,] heights, int vertsPerSide, CoarseNeighborFlags coarseEdges)
    {
        float[] borderBlend = new float[vertsPerSide];
        for (int i = 0; i < vertsPerSide; i++)
            borderBlend[i] = Mathf.Sin(Mathf.Pi * (float)(i + 1) / vertsPerSide);

        if ((coarseEdges & CoarseNeighborFlags.North) != 0)
            for (int x = 0; x < vertsPerSide; x++)
                heights[x, 0] *= borderBlend[0];
        if ((coarseEdges & CoarseNeighborFlags.South) != 0)
            for (int x = 0; x < vertsPerSide; x++)
                heights[x, vertsPerSide - 1] *= borderBlend[vertsPerSide - 1];
        if ((coarseEdges & CoarseNeighborFlags.West) != 0)
            for (int z = 0; z < vertsPerSide; z++)
                heights[0, z] *= borderBlend[0];
        if ((coarseEdges & CoarseNeighborFlags.East) != 0)
            for (int z = 0; z < vertsPerSide; z++)
                heights[vertsPerSide - 1, z] *= borderBlend[vertsPerSide - 1];

        // Corner blending
        float[] cornerBlend = new float[] {
            borderBlend[0], borderBlend[vertsPerSide - 1],
            borderBlend[vertsPerSide - 1], borderBlend[0]
        };
        heights[0, 0] *= cornerBlend[0];
        heights[vertsPerSide - 1, 0] *= cornerBlend[1];
        heights[0, vertsPerSide - 1] *= cornerBlend[2];
        heights[vertsPerSide - 1, vertsPerSide - 1] *= cornerBlend[3];
    }

    /// <summary>Check if a given world position is inside any cave entrance.</summary>
    public static bool IsInsideCaveEntrance(
        Vector2 worldOffset, int cellX, int cellZ, float stepSize,
        IReadOnlyList<WorldFeatureSite> sites)
    {
        float minX = worldOffset.X + cellX * stepSize;
        float maxX = minX + stepSize;
        float minZ = worldOffset.Y + cellZ * stepSize;
        float maxZ = minZ + stepSize;

        foreach (var s in sites)
        {
            float effectiveRadius = s.EntranceRadius > 0.1f
                ? s.EntranceRadius
                : (s.Kind == FeatureKind.Cave || s.Kind == FeatureKind.Dungeon ? 5.5f : 0f);
            if (effectiveRadius <= 0f) continue;

            // Closest point on the quad XZ bounds to the site center so narrow cave mouths
            // never get skipped between quad centers.
            float closestX = Mathf.Clamp(s.WorldOrigin.X, minX, maxX);
            float closestZ = Mathf.Clamp(s.WorldOrigin.Z, minZ, maxZ);
            float dx = closestX - s.WorldOrigin.X;
            float dz = closestZ - s.WorldOrigin.Z;
            if ((dx * dx + dz * dz) < (effectiveRadius * effectiveRadius))
                return true;
        }
        return false;
    }
}
*/