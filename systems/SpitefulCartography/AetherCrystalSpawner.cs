using Godot;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.SpitefulCartography;

public static class AetherCrystalSpawner
{
 /// <summary>
 /// MUST be called on the Godot main thread.
 /// Returns null when anomalyPoints is empty to avoid zero-instance MultiMesh crashes.
 /// </summary>
 public static MultiMeshInstance3D? CreateAnomalySpireCluster(
 IReadOnlyList<Vector3> anomalyPoints,
 int seed,
 Color accentColor)
 {
 if (anomalyPoints == null || anomalyPoints.Count == 0)
 return null;
 var shardMesh = new PrismMesh
 {
 Size = new Vector3(0.45f, 1.8f, 0.45f)
 };
 var scatterShader = GD.Load<Shader>("res://shaders/rydia_scatter.gdshader");
 var mat = new ShaderMaterial { Shader = scatterShader };
 mat.SetShaderParameter("use_vertex_color", false);
 mat.SetShaderParameter("base_color", accentColor);
 mat.SetShaderParameter("awaken_color", accentColor.Lightened(0.45f));
 mat.SetShaderParameter("wake_radius", 12.0f);
 mat.SetShaderParameter("breathe_amplitude", 0.45f);
 mat.SetShaderParameter("emissive_base", 0.9f);
 mat.SetShaderParameter("emissive_boost", 2.2f);
 shardMesh.Material = mat;
 var multiMesh = new MultiMesh
 {
 TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
 Mesh = shardMesh,
 InstanceCount = anomalyPoints.Count
 };
 var rng = new RandomNumberGenerator();
 rng.Seed = (ulong)(uint)seed;
 for (int i = 0; i < anomalyPoints.Count; i++)
 {
 Vector3 pos = anomalyPoints[i];
 if (!float.IsFinite(pos.X) || !float.IsFinite(pos.Y) || !
float.IsFinite(pos.Z))
 continue;
 Basis rot = Basis.Identity
 .Rotated(Vector3.Up, rng.RandfRange(0f, Mathf.Tau))
 .Rotated(Vector3.Right, rng.RandfRange(-0.35f, 0.35f));
 float scale = rng.RandfRange(0.6f, 1.5f);
 Basis scaledRot = rot.Scaled(new Vector3(scale * 0.8f, scale * 1.4f,
scale * 0.8f));
 multiMesh.SetInstanceTransform(i, new Transform3D(scaledRot, pos));
 }
 return new MultiMeshInstance3D
 {
 Name = "AetherCrystalAnomalies",
 Multimesh = multiMesh
 };
 }
}
