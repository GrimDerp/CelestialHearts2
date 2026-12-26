using Godot;
using System.Collections.Generic;
using CelestialHearts2.Systems.SpitefulCartography;

namespace CelestialHearts2.Systems.AetherWeave;

/// <summary>
/// Spawns crystal anomaly spire clusters at pocket mesh locations.
/// Uses MultiMesh for performance when rendering many crystals.
/// </summary>
public partial class AetherCrystalSpawner : Node3D
{
    /// <summary>
    /// Create a cluster of crystal anomalies at the given positions.
    /// </summary>
    public MultiMeshInstance3D? CreateAnomalySpireCluster(
        List<Vector3> anomalyPositions,
        int seed,
        Color? accentColor = null)
    {
        if (anomalyPositions == null || anomalyPositions.Count == 0)
            return null;

        var clusterNode = new MultiMeshInstance3D();

        // Generate crystal mesh procedurally (simple tetrahedral shape)
        var crystalMesh = ProceduralCrystalMesh.CreateTetrahedron(0.8f);
        var mat = PainterAdeptRydia.CreateBiomeMaterial(seed);
        if (accentColor.HasValue)
        {
            mat.SetShaderParameter("biome_accent", accentColor.Value);
        }
        crystalMesh.SurfaceSetMaterial(0, mat);

        // Create multi-mesh with crystal instances
        var multiMesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = crystalMesh,
            InstanceCount = anomalyPositions.Count
        };

        clusterNode.Multimesh = multiMesh;

        // Spawn crystal instances at anomaly positions
        var rng = new RandomNumberGenerator { Seed = (ulong)(uint)seed };
        for (int i = 0; i < anomalyPositions.Count; i++)
        {
            Basis rot = Basis.Identity
                .Rotated(Vector3.Up, rng.RandfRange(0f, Mathf.Tau))
                .Rotated(Vector3.Right, rng.RandfRange(0f, Mathf.Tau))
                .Rotated(Vector3.Forward, rng.RandfRange(0f, Mathf.Tau));
            Basis scaled = rot.Scaled(new Vector3(
                0.8f + rng.RandfRange(0f, 0.4f),
                1.2f + rng.RandfRange(0f, 0.6f),
                0.8f + rng.RandfRange(0f, 0.4f)
            ));
            var instance = new Transform3D(scaled, anomalyPositions[i]);

            multiMesh.SetInstanceTransform(i, instance);
        }

        AddChild(clusterNode);
        return clusterNode;
    }
}

/// <summary>
/// Procedural mesh generator for crystal shapes.
/// </summary>
public static class ProceduralCrystalMesh
{
    /// <summary>
    /// Create a tetrahedral crystal mesh.
    /// </summary>
    public static ArrayMesh CreateTetrahedron(float scale)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        // Regular tetrahedron vertices
        float s = 1.0f;
        Vector3 v0 = new Vector3(0, s * Mathf.Sqrt(2f) / 3, s / 3);
        Vector3 v1 = new Vector3(-s * Mathf.Sqrt(3f) / 3, -s / 6, s / 3);
        Vector3 v2 = new Vector3(s * Mathf.Sqrt(3f) / 3, -s / 6, s / 3);
        Vector3 v3 = new Vector3(0, -s * Mathf.Sqrt(8f) / 6, s / 3);

        // Scale to desired size
        v0 *= scale; v1 *= scale; v2 *= scale; v3 *= scale;

        // Add vertices and faces (4 triangles for tetrahedron)
        st.AddVertex(v0); st.AddVertex(v1); st.AddVertex(v2); st.AddVertex(v3);

        st.AddIndex(0); st.AddIndex(1); st.AddIndex(2);
        st.AddIndex(0); st.AddIndex(2); st.AddIndex(3);
        st.AddIndex(0); st.AddIndex(3); st.AddIndex(1);
        st.AddIndex(1); st.AddIndex(3); st.AddIndex(2);

        st.GenerateNormals();
        return st.Commit();
    }
}
