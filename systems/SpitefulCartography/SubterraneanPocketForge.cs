using Godot;
using System;
using System.Collections.Generic;
using SpitefulCartography;

namespace CelestialHearts2.Systems.SpitefulCartography;

public static class SubterraneanPocketForge
{
    /// <summary>
    /// Thread-safe plain-data container generated on worker threads.
    /// Commit to ArrayMesh / ConcavePolygonShape3D ONLY on the main thread.
    /// </summary>
    public sealed class PocketMeshData
    {
        public required Vector3[] Vertices { get; init; }
        public required List<Vector3> CrystalAnomalies { get; init; }
        public required Vector3 WorldOrigin { get; init; }
        public int TriangleCount => Vertices.Length / 3;
    }

    private static readonly Vector3I[] CornerOffsets =
    {
        new(0, 0, 0), new(1, 0, 0), new(1, 0, 1), new(0, 0, 1),
        new(0, 1, 0), new(1, 1, 0), new(1, 1, 1), new(0, 1, 1)
    };

    private static readonly int[,] EdgeCorners =
    {
        {0, 1}, {1, 2}, {2, 3}, {3, 0},
        {4, 5}, {5, 6}, {6, 7}, {7, 4},
        {0, 4}, {1, 5}, {2, 6}, {3, 7}
    };

    public static bool IsNearChunkSeam(Vector3 worldPos, float chunkWorldSize, float seamBand = 6.0f)
    {
        float localX = Mathf.PosMod(worldPos.X, chunkWorldSize);
        float localZ = Mathf.PosMod(worldPos.Z, chunkWorldSize);
        return localX <= seamBand || localX >= (chunkWorldSize - seamBand)
            || localZ <= seamBand || localZ >= (chunkWorldSize - seamBand);
    }

    /// <summary>
    /// Snaps (wx, wz) toward the nearest chunkWorldSize seam so the resulting point is within
    /// maxSeamOffset (default 4.0m) of a chunk boundary and passes IsNearChunkSeam (<= 6.0m).
    /// Call before sampling terrain height so Y stays grounded on the snapped coordinate.
    /// </summary>
    public static Vector2 SnapXZToNearestSeam(float wx, float wz, float chunkWorldSize, float maxSeamOffset = 4.0f)
    {
        if (chunkWorldSize <= 0f)
            return new Vector2(wx, wz);

        float safeOffset = Mathf.Clamp(maxSeamOffset, 0f, chunkWorldSize * 0.25f);
        float localX = Mathf.PosMod(wx, chunkWorldSize);
        float localZ = Mathf.PosMod(wz, chunkWorldSize);

        float distX = Mathf.Min(localX, chunkWorldSize - localX);
        float distZ = Mathf.Min(localZ, chunkWorldSize - localZ);

        // Already within the target seam band.
        if (distX <= safeOffset || distZ <= safeOffset)
            return new Vector2(wx, wz);

        if (distX <= distZ)
        {
            float snappedX = localX < chunkWorldSize * 0.5f
                ? wx - localX + safeOffset
                : wx + (chunkWorldSize - localX) - safeOffset;
            return new Vector2(snappedX, wz);
        }

        float snappedZ = localZ < chunkWorldSize * 0.5f
            ? wz - localZ + safeOffset
            : wz + (chunkWorldSize - localZ) - safeOffset;
        return new Vector2(wx, snappedZ);
    }

    /// <summary>
    /// Room node for procedural room graph generation.
    /// </summary>
    public readonly record struct RoomNode(Vector3 Center, float Radius, int ParentIndex);

    /// <summary>
    /// Build a procedural room graph for subterranean features.
    /// </summary>
    public static RoomNode[] BuildRoomGraph(WorldFeatureSite site, out float effectiveMaxRadius)
    {
        var rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(uint)site.LocalSeed;
        float roll = rng.Randf();
        int roomCount;
        float maxRadiusCap;

        if (roll < 0.65f)
        {
            roomCount = rng.RandiRange(2, 4);
            maxRadiusCap = 26f;
        }
        else if (roll < 0.88f)
        {
            roomCount = rng.RandiRange(4, 7);
            maxRadiusCap = 40f;
        }
        else if (roll < 0.98f)
        {
            roomCount = rng.RandiRange(6, 16);
            maxRadiusCap = 60f;
        }
        else
        {
            roomCount = rng.RandiRange(8, 30);
            maxRadiusCap = 84f;
        }

        effectiveMaxRadius = Mathf.Min(Mathf.Max(site.Radius, 14f), maxRadiusCap);
        var rooms = new RoomNode[roomCount];
        float rootRadius = Mathf.Clamp(effectiveMaxRadius * 0.38f, 5.5f, 14.0f);
        rooms[0] = new RoomNode(site.WorldOrigin, rootRadius, -1);

        float yaw = rng.RandfRange(0f, Mathf.Tau);
        float maxReach = rootRadius;

        for (int i = 1; i < roomCount; i++)
        {
            int parentIdx = (i == 1) ? 0 : rng.RandiRange(Mathf.Max(0, i - 3), i - 1);
            RoomNode parent = rooms[parentIdx];
            yaw += rng.RandfRange(-0.96f, 0.96f);

            float pitch = (site.Kind == FeatureKind.Cave || site.Kind == FeatureKind.Dungeon)
                ? rng.RandfRange(-0.55f, -0.15f)
                : rng.RandfRange(-0.10f, 0.25f);

            float r = rng.RandfRange(4.8f, 11.0f);
            float stepDist = parent.Radius + r * 0.72f;

            Vector3 dir = new Vector3(
                Mathf.Cos(yaw) * Mathf.Cos(pitch),
                Mathf.Sin(pitch),
                Mathf.Sin(yaw) * Mathf.Cos(pitch)
            ).Normalized();

            Vector3 candidate = parent.Center + dir * stepDist;
            Vector3 offsetFromOrigin = candidate - site.WorldOrigin;

            if (offsetFromOrigin.Length() + r > effectiveMaxRadius)
            {
                candidate = site.WorldOrigin + offsetFromOrigin.Normalized() * Mathf.Max(1f, effectiveMaxRadius - r);
            }

            rooms[i] = new RoomNode(candidate, r, parentIdx);
            maxReach = Mathf.Max(maxReach, candidate.DistanceTo(site.WorldOrigin) + r);
        }

        effectiveMaxRadius = Mathf.Min(effectiveMaxRadius, maxReach + 2f);
        return rooms;
    }

    /// <summary>
    /// Sample density at a world position considering room graph clearance.
    /// </summary>
    public static float SampleDensity(
        int worldSeed,
        Vector3 worldPos,
        WorldFeatureSite site,
        RoomNode[]? rooms = null,
        IReadOnlyList<TerrainEditStamp>? activeStamps = null)
    {
        float surfaceY = LithoForgeBasalt.SampleWorldHeight(worldSeed, worldPos.X, worldPos.Z);

        // Sign convention: positive = air, negative = solid rock
        float groundDensity = worldPos.Y - surfaceY;
        float density = groundDensity;

        float warp = (
            Mathf.Sin(worldPos.X * 0.23f + site.LocalSeed) +
            Mathf.Cos(worldPos.Y * 0.31f) +
            Mathf.Sin(worldPos.Z * 0.23f)
        ) * 1.4f;

        float bestClearance = -999f;

        if (rooms != null && rooms.Length > 0)
        {
            for (int i = 0; i < rooms.Length; i++)
            {
                RoomNode room = rooms[i];
                float dRoom = room.Radius - worldPos.DistanceTo(room.Center);
                bestClearance = Mathf.Max(bestClearance, dRoom);

                if (room.ParentIndex >= 0)
                {
                    RoomNode parent = rooms[room.ParentIndex];
                    float corridorRadius = Mathf.Min(room.Radius, parent.Radius) * 0.65f;
                    float dCorridor = corridorRadius - DistanceToSegment(worldPos, parent.Center, room.Center);
                    bestClearance = Mathf.Max(bestClearance, dCorridor);
                }
            }

            if (bestClearance > -8f)
            {
                float field = bestClearance + warp;
                if (site.Kind == FeatureKind.Cave || site.Kind == FeatureKind.Dungeon)
                {
                    float effectiveEntrance = site.EntranceRadius > 0.1f
                        ? site.EntranceRadius
                        : Mathf.Clamp(site.Radius * 0.38f, 6.5f, 14.0f);
                    float throatDist = new Vector2(
                        worldPos.X - site.WorldOrigin.X,
                        worldPos.Z - site.WorldOrigin.Z
                    ).Length();
                    float throat = (worldPos.Y >= site.WorldOrigin.Y - 4.0f && throatDist < effectiveEntrance)
                        ? (effectiveEntrance - throatDist) * 2.5f
                        : -10f;
                    density = Mathf.Max(groundDensity, Mathf.Max(field, throat));
                }
                else
                {
                    // FIX (v2): Only add solid mass inside the positive core so empty
                    // air outside the feature never gets pulled negative into a floating block.
                    if (field > 0f)
                    {
                        density = Mathf.Min(groundDensity, -field);
                    }
                }
            }
        }
        else
        {
            // Fallback to simpler mask-based calculation for backward compatibility
            float dist = worldPos.DistanceTo(site.WorldOrigin);
            float mask = 1f - Mathf.Clamp(dist / site.Radius, 0f, 1f);

            if (mask > 0f)
            {
                float chamber = (mask * 10f) + warp - 3.5f;
                float throatDist = new Vector2(
                    worldPos.X - site.WorldOrigin.X,
                    worldPos.Z - site.WorldOrigin.Z
                ).Length();

                float effectiveEntrance = site.EntranceRadius > 0.1f
                    ? site.EntranceRadius
                    : Mathf.Clamp(site.Radius * 0.38f, 6.5f, 14.0f);
                float throat = (worldPos.Y >= site.WorldOrigin.Y - 4.0f && throatDist < effectiveEntrance)
                    ? (effectiveEntrance - throatDist) * 2.5f
                    : -10f;

                density = Mathf.Max(groundDensity, Mathf.Max(chamber, throat));
            }
        }

        if (activeStamps != null)
        {
            foreach (var stamp in activeStamps)
            {
                float stampDist = worldPos.DistanceTo(stamp.WorldCenter);
                if (stampDist < stamp.Radius)
                {
                    float falloff = 1.0f - (stampDist / stamp.Radius);
                    falloff = falloff * falloff * (3.0f - 2.0f * falloff);

                    if (stamp.Operation == EditOp.Carve)
                        density += falloff * stamp.Strength;
                    else if (stamp.Operation == EditOp.Fill)
                        density -= falloff * stamp.Strength;
                }
            }
        }

        return density;
    }

    /// <summary>
    /// Helper to calculate distance from point to line segment.
    /// </summary>
    private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float lenSq = ab.LengthSquared();
        if (lenSq <= 1e-6f) return p.DistanceTo(a);
        float t = Mathf.Clamp((p - a).Dot(ab) / lenSq, 0f, 1f);
        return p.DistanceTo(a + ab * t);
    }

    /// <summary>
    /// Build pocket mesh data on worker thread. Returns pure vertex arrays in LOCAL space
    /// (relative to site.WorldOrigin) to prevent double-offset colliders.
    /// </summary>
    public static PocketMeshData? BuildPocketMeshData(
        int worldSeed,
        WorldFeatureSite site,
        RoomNode[]? rooms = null,
        float baseVoxelSize = 1.25f,
        IReadOnlyList<TerrainEditStamp>? activeStamps = null)
    {
        var crystalAnomalies = new List<Vector3>();

        // Use provided rooms or generate via BuildRoomGraph
        if (rooms == null)
        {
            rooms = BuildRoomGraph(site, out _);
        }

        float safeRadius = rooms.Length > 0 ? rooms[0].Radius * 2f : site.Radius;
        float voxelSize = Mathf.Max(Mathf.Max(0.5f, baseVoxelSize), (safeRadius * 2f) / 64f);
        // Cap dim at 63 so the (dim + 1)^3 float density grid never exceeds 64x64x64 (1 MB).
        int dim = Mathf.Clamp(Mathf.CeilToInt((safeRadius * 2f) / voxelSize) + 2, 4, 63);

        Vector3 minCorner = site.WorldOrigin - Vector3.One * (safeRadius + voxelSize);
        Vector3 maxCorner = site.WorldOrigin + Vector3.One * (safeRadius + voxelSize);

        float[,,] grid = new float[dim + 1, dim + 1, dim + 1];
        for (int x = 0; x <= dim; x++)
        {
            for (int y = 0; y <= dim; y++)
            {
                for (int z = 0; z <= dim; z++)
                {
                    Vector3 wp = minCorner + new Vector3(x, y, z) * voxelSize;
                    grid[x, y, z] = SampleDensity(worldSeed, wp, site, rooms, activeStamps);
                }
            }
        }

        int[,,] cellVertIndex = new int[dim, dim, dim];
        var verts = new List<Vector3>();
        float[] cornerVal = new float[8];

        for (int x = 0; x < dim; x++)
        {
            for (int y = 0; y < dim; y++)
            {
                for (int z = 0; z < dim; z++)
                {
                    cellVertIndex[x, y, z] = -1;
                    int mask = 0;
                    for (int i = 0; i < 8; i++)
                    {
                        var o = CornerOffsets[i];
                        float v = grid[x + o.X, y + o.Y, z + o.Z];
                        cornerVal[i] = v;
                        if (v < 0f) mask |= (1 << i);
                    }

                    if (mask == 0 || mask == 255) continue;

                    Vector3 avg = Vector3.Zero;
                    int crossings = 0;
                    for (int e = 0; e < 12; e++)
                    {
                        int c0 = EdgeCorners[e, 0];
                        int c1 = EdgeCorners[e, 1];
                        float v0 = cornerVal[c0];
                        float v1 = cornerVal[c1];
                        if ((v0 < 0f) == (v1 < 0f)) continue;

                        float denom = v0 - v1;
                        float t = Mathf.Abs(denom) > 1e-5f ? Mathf.Clamp(v0 / denom, 0f, 1f) : 0.5f;
                        avg += ((Vector3)CornerOffsets[c0]).Lerp((Vector3)CornerOffsets[c1], t);
                        crossings++;
                    }

                    if (crossings > 0)
                    {
                        Vector3 pos = minCorner + (new Vector3(x, y, z) + avg / crossings) * voxelSize;

                        if (!float.IsFinite(pos.X) || !float.IsFinite(pos.Y) || !float.IsFinite(pos.Z))
                        {
                            if (crystalAnomalies.Count < 32)
                                crystalAnomalies.Add((minCorner + new Vector3(x, y, z) * voxelSize) - site.WorldOrigin);
                            continue;
                        }

                        pos = pos.Clamp(minCorner, maxCorner);
                        cellVertIndex[x, y, z] = verts.Count;
                        // Store in local space relative to site.WorldOrigin
                        verts.Add(pos - site.WorldOrigin);
                    }
                }
            }
        }

        if (verts.Count == 0) return null;

        var triVerts = new List<Vector3>(verts.Count * 6);
        float maxAllowedEdge = voxelSize * 3.5f;

        for (int x = 1; x < dim; x++)
        {
            for (int y = 1; y < dim; y++)
            {
                for (int z = 1; z < dim; z++)
                {
                    float d0 = grid[x, y, z];

                    if ((d0 < 0f) != (grid[x + 1, y, z] < 0f))
                    {
                        EmitSanitizedQuad(triVerts, verts,
                            cellVertIndex[x, y - 1, z - 1], cellVertIndex[x, y, z - 1],
                            cellVertIndex[x, y, z], cellVertIndex[x, y - 1, z],
                            d0 < 0f, maxAllowedEdge, crystalAnomalies);
                    }

                    float dy = grid[x, y + 1, z];
                    if ((d0 < 0f) != (dy < 0f))
                    {
                        EmitSanitizedQuad(triVerts, verts,
                            cellVertIndex[x - 1, y - 1, z - 1], cellVertIndex[x - 1, y, z],
                            cellVertIndex[x, y, z], cellVertIndex[x, y, z - 1],
                            d0 < 0f, maxAllowedEdge, crystalAnomalies);
                    }

                    float dz = grid[x, y, z + 1];
                    if ((d0 < 0f) != (dz < 0f))
                    {
                        EmitSanitizedQuad(triVerts, verts,
                            cellVertIndex[x - 1, y - 1, z], cellVertIndex[x, y - 1, z],
                            cellVertIndex[x, y, z], cellVertIndex[x - 1, y, z],
                            d0 < 0f, maxAllowedEdge, crystalAnomalies);
                    }
                }
            }
        }

        if (triVerts.Count < 3) return null;

        return new PocketMeshData
        {
            Vertices = triVerts.ToArray(),
            CrystalAnomalies = crystalAnomalies,
            WorldOrigin = site.WorldOrigin
        };
    }

    /// <summary>
    /// Build pocket mesh data with explicit safeRadius and voxelSize parameters.
    /// Returns pure vertex arrays in LOCAL space (relative to site.WorldOrigin).
    /// </summary>
    public static PocketMeshData? BuildPocketMesh(
        int worldSeed,
        WorldFeatureSite site,
        float safeRadius,
        float voxelSize,
        IReadOnlyList<TerrainEditStamp>? activeStamps = null)
    {
        var crystalAnomalies = new List<Vector3>();

        var rooms = BuildRoomGraph(site, out _);

        // Cap dim at 63 so the (dim + 1)^3 float density grid never exceeds 64x64x64 (1 MB).
        int dim = Mathf.Clamp(Mathf.CeilToInt((safeRadius * 2f) / voxelSize) + 2, 4, 63);

        Vector3 minCorner = site.WorldOrigin - Vector3.One * (safeRadius + voxelSize);
        Vector3 maxCorner = site.WorldOrigin + Vector3.One * (safeRadius + voxelSize);

        float[,,] grid = new float[dim + 1, dim + 1, dim + 1];
        for (int x = 0; x <= dim; x++)
        {
            for (int y = 0; y <= dim; y++)
            {
                for (int z = 0; z <= dim; z++)
                {
                    Vector3 wp = minCorner + new Vector3(x, y, z) * voxelSize;
                    grid[x, y, z] = SampleDensity(worldSeed, wp, site, rooms, activeStamps);
                }
            }
        }

        int[,,] cellVertIndex = new int[dim, dim, dim];
        var verts = new List<Vector3>();
        float[] cornerVal = new float[8];

        for (int x = 0; x < dim; x++)
        {
            for (int y = 0; y < dim; y++)
            {
                for (int z = 0; z < dim; z++)
                {
                    cellVertIndex[x, y, z] = -1;
                    int mask = 0;
                    for (int i = 0; i < 8; i++)
                    {
                        var o = CornerOffsets[i];
                        float v = grid[x + o.X, y + o.Y, z + o.Z];
                        cornerVal[i] = v;
                        if (v < 0f) mask |= (1 << i);
                    }

                    if (mask == 0 || mask == 255) continue;

                    Vector3 avg = Vector3.Zero;
                    int crossings = 0;
                    for (int e = 0; e < 12; e++)
                    {
                        int c0 = EdgeCorners[e, 0];
                        int c1 = EdgeCorners[e, 1];
                        float v0 = cornerVal[c0];
                        float v1 = cornerVal[c1];
                        if ((v0 < 0f) == (v1 < 0f)) continue;

                        float denom = v0 - v1;
                        float t = Mathf.Abs(denom) > 1e-5f ? Mathf.Clamp(v0 / denom, 0f, 1f) : 0.5f;
                        avg += ((Vector3)CornerOffsets[c0]).Lerp((Vector3)CornerOffsets[c1], t);
                        crossings++;
                    }

                    if (crossings > 0)
                    {
                        Vector3 pos = minCorner + (new Vector3(x, y, z) + avg / crossings) * voxelSize;

                        if (!float.IsFinite(pos.X) || !float.IsFinite(pos.Y) || !float.IsFinite(pos.Z))
                        {
                            if (crystalAnomalies.Count < 32)
                                crystalAnomalies.Add((minCorner + new Vector3(x, y, z) * voxelSize) - site.WorldOrigin);
                            continue;
                        }

                        pos = pos.Clamp(minCorner, maxCorner);
                        cellVertIndex[x, y, z] = verts.Count;
                        verts.Add(pos - site.WorldOrigin);
                    }
                }
            }
        }

        if (verts.Count == 0) return null;

        var triVerts = new List<Vector3>(verts.Count * 6);
        float maxAllowedEdge = voxelSize * 3.5f;

        for (int x = 1; x < dim; x++)
        {
            for (int y = 1; y < dim; y++)
            {
                for (int z = 1; z < dim; z++)
                {
                    float d0 = grid[x, y, z];

                    if ((d0 < 0f) != (grid[x + 1, y, z] < 0f))
                    {
                        EmitSanitizedQuad(triVerts, verts,
                            cellVertIndex[x, y - 1, z - 1], cellVertIndex[x, y, z - 1],
                            cellVertIndex[x, y, z], cellVertIndex[x, y - 1, z],
                            d0 < 0f, maxAllowedEdge, crystalAnomalies);
                    }

                    float dy = grid[x, y + 1, z];
                    if ((d0 < 0f) != (dy < 0f))
                    {
                        EmitSanitizedQuad(triVerts, verts,
                            cellVertIndex[x - 1, y - 1, z - 1], cellVertIndex[x - 1, y, z],
                            cellVertIndex[x, y, z], cellVertIndex[x, y, z - 1],
                            d0 < 0f, maxAllowedEdge, crystalAnomalies);
                    }

                    float dz = grid[x, y, z + 1];
                    if ((d0 < 0f) != (dz < 0f))
                    {
                        EmitSanitizedQuad(triVerts, verts,
                            cellVertIndex[x - 1, y - 1, z], cellVertIndex[x, y - 1, z],
                            cellVertIndex[x, y, z], cellVertIndex[x - 1, y, z],
                            d0 < 0f, maxAllowedEdge, crystalAnomalies);
                    }
                }
            }
        }

        if (triVerts.Count < 3) return null;

        return new PocketMeshData
        {
            Vertices = triVerts.ToArray(),
            CrystalAnomalies = crystalAnomalies,
            WorldOrigin = site.WorldOrigin
        };
    }

    /// <summary>
    /// MUST be called on the Godot main thread (e.g., via CallDeferred).
    /// </summary>
    public static ArrayMesh? CommitPocketMeshMainThread(PocketMeshData data)
    {
        if (data.Vertices.Length < 3) return null;

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        for (int i = 0; i < data.Vertices.Length; i++)
        {
            st.AddVertex(data.Vertices[i]);
        }

        st.GenerateNormals();
        return st.Commit();
    }

    /// <summary>
    /// MUST be called on the Godot main thread. Returns null if no valid faces exist.
    /// </summary>
    public static ConcavePolygonShape3D? BuildCollisionShapeMainThread(PocketMeshData data)
    {
        if (data.Vertices.Length < 3) return null;

        var shape = new ConcavePolygonShape3D();
        shape.SetFaces(data.Vertices);
        return shape;
    }

    /// <summary>
    /// Commits a DualSpeedPocketMesher result (Tier A culled or Tier B greedy) into a Godot ArrayMesh.
    /// MUST be called on the main thread.
    /// </summary>
    public static ArrayMesh? CommitPocketBuildMainThread(PocketMeshBuildResult result)
    {
        if (result == null || result.Vertices.Length < 3 || result.Indices.Length < 3)
            return null;

        var verts = new Vector3[result.Vertices.Length];
        var norms = new Vector3[result.Normals.Length];
        for (int i = 0; i < result.Vertices.Length; i++)
        {
            var v = result.Vertices[i];
            var n = result.Normals[i];
            verts[i] = new Vector3(v.X, v.Y, v.Z);
            norms[i] = new Vector3(n.X, n.Y, n.Z);
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = verts;
        arrays[(int)Mesh.ArrayType.Normal] = norms;
        arrays[(int)Mesh.ArrayType.Index] = result.Indices;

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>
    /// Applies a DualSpeedPocketMesher collision face array to a ConcavePolygonShape3D.
    /// MUST be called on the main thread.
    /// </summary>
    public static void ApplyCollisionFacesMainThread(ConcavePolygonShape3D shape, System.Numerics.Vector3[] faces)
    {
        if (shape == null || faces == null || faces.Length < 3)
            return;

        var godotFaces = new Vector3[faces.Length];
        for (int i = 0; i < faces.Length; i++)
        {
            var f = faces[i];
            godotFaces[i] = new Vector3(f.X, f.Y, f.Z);
        }
        shape.SetFaces(godotFaces);
    }


    private static void EmitSanitizedQuad(
        List<Vector3> triVerts, List<Vector3> verts,
        int i0, int i1, int i2, int i3,
        bool flip, float maxEdge, List<Vector3> anomalies)
    {
        if (i0 < 0 || i1 < 0 || i2 < 0 || i3 < 0) return;

        if (!flip)
        {
            TryEmitTriangle(triVerts, verts[i0], verts[i1], verts[i2], maxEdge, anomalies);
            TryEmitTriangle(triVerts, verts[i0], verts[i2], verts[i3], maxEdge, anomalies);
        }
        else
        {
            TryEmitTriangle(triVerts, verts[i0], verts[i2], verts[i1], maxEdge, anomalies);
            TryEmitTriangle(triVerts, verts[i0], verts[i3], verts[i2], maxEdge, anomalies);
        }
    }

    private static void TryEmitTriangle(
        List<Vector3> triVerts, Vector3 a, Vector3 b, Vector3 c,
        float maxEdge, List<Vector3> anomalies)
    {
        float e0 = a.DistanceTo(b);
        float e1 = b.DistanceTo(c);
        float e2 = c.DistanceTo(a);

        if (e0 > maxEdge || e1 > maxEdge || e2 > maxEdge)
        {
            if (anomalies.Count < 32)
                anomalies.Add((a + b + c) / 3f);
            return;
        }

        if ((b - a).Cross(c - a).LengthSquared() <= 1e-6f)
            return;

        triVerts.Add(a);
        triVerts.Add(b);
        triVerts.Add(c);
    }
}
