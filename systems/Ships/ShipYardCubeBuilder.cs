// Drop-in path: res://systems/Ships/ShipYardCubeBuilder.cs
// CelestialHearts2 — Godot 4.7.2 C# (.NET 8), zero extra NuGet packages.

using Godot;
using System;
using CelestialHearts2.Systems.MarchingHex;

namespace CelestialHearts2.Systems.Ships;

/// <summary>
/// Minimal ship-hull seed descriptor matching ShipYard conventions without coupling
/// directly to or modifying ShipYard.cs.
/// </summary>
public readonly record struct CubeHullSeed(
    string ShipId,
    ulong SeedHash,
    Color PrimaryColor,
    Color AccentColor,
    int SubSquaresPerFace = 3);

/// <summary>
/// Extension helper that constructs a deterministic CubeGridSpec and starter
/// stepped-face Rubik-style MeshInstance3D hull for the player's cube avatar.
/// </summary>
public static class ShipYardCubeBuilder
{
    public const float DefaultAvatarExtentMeters = 1.6f;

    /// <summary>
    /// Populates a CubeGridSpec with a deterministic stepped cube core aligned to 8x8 LUT indices.
    /// </summary>
    public static CubeGridSpec BuildCubeGridSpec(CubeHullSeed seed, float voxelScaleMeters = 1.0f)
    {
        var spec = new CubeGridSpec(voxelScaleMeters);

        // Centered 16x16x16 core shell sitting near the base of the 32x256x32 column.
        const byte baseMat = 9;
        const byte trimMat = 18;
        const byte accentMat = 27;

        spec.FillBox(8, 0, 8, 23, 15, 23, baseMat);

        // Subtle deterministic stepped bevel trims per face.
        ulong h = HexCoord.SplitMix64(seed.SeedHash);
        byte cornerIndex = (byte)(1 + (h & 62UL));
        spec.FillBox(10, 16, 10, 21, 17, 21, trimMat);
        spec.FillBox(12, 18, 12, 19, 18, 19, accentMat);
        spec.Set(8, 15, 8, cornerIndex);
        spec.Set(23, 15, 23, cornerIndex);

        if ((h & 1UL) == 1UL)
        {
            spec.RotateLayerY90(16, clockwise: true);
        }

        return spec;
    }

    /// <summary>
    /// Builds a starter Godot MeshInstance3D hull with stepped face/sub-square cues
    /// sized at 1 world unit = 1 meter (default 1.6m cube avatar).
    /// </summary>
    public static MeshInstance3D BuildStarterCubeHull(
        CubeHullSeed seed,
        float extentMeters = DefaultAvatarExtentMeters,
        Material? materialOverride = null)
    {
        int grid = Math.Clamp(seed.SubSquaresPerFace, 2, 5);
        float half = extentMeters * 0.5f;
        float cell = extentMeters / grid;
        float inset = cell * 0.08f;
        float stepDepth = extentMeters * 0.045f;

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        // Six cube faces: (+X, -X, +Y, -Y, +Z, -Z)
        (Vector3 normal, Vector3 uAxis, Vector3 vAxis)[] faces =
        {
            (Vector3.Right,   Vector3.Back,    Vector3.Up),
            (Vector3.Left,    Vector3.Forward, Vector3.Up),
            (Vector3.Up,      Vector3.Right,   Vector3.Back),
            (Vector3.Down,    Vector3.Right,   Vector3.Forward),
            (Vector3.Back,    Vector3.Left,    Vector3.Up),
            (Vector3.Forward, Vector3.Right,   Vector3.Up)
        };

        ulong seedState = HexCoord.SplitMix64(seed.SeedHash);

        for (int f = 0; f < faces.Length; f++)
        {
            var (n, u, v) = faces[f];
            Vector3 faceCenter = n * half;

            // Backing plate so seams between stepped sub-squares remain watertight.
            EmitQuad(st, faceCenter - u * half - v * half, u * extentMeters, v * extentMeters, n, seed.PrimaryColor.Darkened(0.35f));

            for (int iy = 0; iy < grid; iy++)
            {
                for (int ix = 0; ix < grid; ix++)
                {
                    seedState = HexCoord.SplitMix64(seedState ^ (ulong)((f << 8) + (iy << 4) + ix));
                    bool isAccent = (seedState & 3UL) == 0UL || (ix == grid / 2 && iy == grid / 2);
                    Color tileColor = isAccent ? seed.AccentColor : seed.PrimaryColor;

                    float u0 = -half + ix * cell + inset;
                    float v0 = -half + iy * cell + inset;
                    float tileSize = cell - inset * 2f;

                    Vector3 baseOrigin = faceCenter + u * u0 + v * v0 + n * stepDepth;
                    EmitQuad(st, baseOrigin, u * tileSize, v * tileSize, n, tileColor);
                }
            }
        }

        ArrayMesh mesh = st.Commit();
        Material mat = materialOverride ?? new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            Roughness = 0.55f,
            Metallic = 0.15f
        };

        return new MeshInstance3D
        {
            Name = $"CubeHull_{seed.ShipId}",
            Mesh = mesh,
            MaterialOverride = mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.On
        };
    }

    private static void EmitQuad(SurfaceTool st, Vector3 origin, Vector3 uVec, Vector3 vVec, Vector3 normal, Color color)
    {
        Vector3 p0 = origin;
        Vector3 p1 = origin + uVec;
        Vector3 p2 = origin + uVec + vVec;
        Vector3 p3 = origin + vVec;

        // Triangle 1
        AddVertex(st, p0, normal, color, new Vector2(0, 0));
        AddVertex(st, p1, normal, color, new Vector2(1, 0));
        AddVertex(st, p2, normal, color, new Vector2(1, 1));

        // Triangle 2
        AddVertex(st, p0, normal, color, new Vector2(0, 0));
        AddVertex(st, p2, normal, color, new Vector2(1, 1));
        AddVertex(st, p3, normal, color, new Vector2(0, 1));
    }

    private static void AddVertex(SurfaceTool st, Vector3 pos, Vector3 normal, Color color, Vector2 uv)
    {
        st.SetNormal(normal);
        st.SetColor(color);
        st.SetUV(uv);
        st.AddVertex(pos);
    }
}