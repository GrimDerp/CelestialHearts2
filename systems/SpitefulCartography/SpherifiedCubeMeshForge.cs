using Godot;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Pre-bakes 6-face analytic spherified-cube ArrayMesh variants once per zone for
/// additive floating monoliths and asteroids. Never called per frame or per chunk.
/// </summary>
public static class SpherifiedCubeMeshForge
{
	public readonly record struct SpherifiedBank(
		ArrayMesh[] Meshes,
		SurfaceAnchor[][] SurfaceSamples
	);

	public static ArrayMesh BuildArrayMesh(int seed, in SpherifiedBodyProfile profile, out SurfaceAnchor[] surfaceSamples)
	{
		RawSpherifiedMesh raw = SpherifiedCubeMath.BuildRawMesh(seed, profile);
		surfaceSamples = raw.SurfaceSamples;

		var gVerts = new Vector3[raw.Vertices.Length];
		var gNorms = new Vector3[raw.Normals.Length];
		var gUvs = new Vector2[raw.Uvs.Length];

		for (int i = 0; i < raw.Vertices.Length; i++)
		{
			var v = raw.Vertices[i];
			var n = raw.Normals[i];
			var uv = raw.Uvs[i];
			gVerts[i] = new Vector3(v.X, v.Y, v.Z);
			gNorms[i] = new Vector3(n.X, n.Y, n.Z);
			gUvs[i] = new Vector2(uv.X, uv.Y);
		}

		var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = gVerts;
		arrays[(int)Mesh.ArrayType.Normal] = gNorms;
		arrays[(int)Mesh.ArrayType.TexUV] = gUvs;
		arrays[(int)Mesh.ArrayType.Index] = raw.Indices;

		var mesh = new ArrayMesh();
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		return mesh;
	}

	/// <summary>
	/// Pre-bakes variantCount spherified ArrayMeshes (alternating Asteroid / FloatingMonolith)
	/// and appends them to baseMeshes without discarding existing primitive/box meshes.
	/// </summary>
	public static SpherifiedBank BakeZoneBank(
		int worldSeed,
		string zoneId,
		int variantCount = 4,
		ArrayMesh[] baseMeshes = null,
		int subdivisions = 10)
	{
		int count = Mathf.Clamp(variantCount, 2, 4);
		int baseLen = baseMeshes?.Length ?? 0;

		var meshes = new ArrayMesh[baseLen + count];
		var samples = new SurfaceAnchor[baseLen + count][];

		for (int i = 0; i < baseLen; i++)
		{
			meshes[i] = baseMeshes[i];
			samples[i] = System.Array.Empty<SurfaceAnchor>();
		}

		for (int i = 0; i < count; i++)
		{
			int meshSeed = CartographerMath.CombineSeedInt(worldSeed, $"{zoneId ?? ""}:sphere_mesh:{i}");
			SpherifiedBodyProfile profile = (i % 2 == 0)
				? SpherifiedBodyProfile.DefaultAsteroid(subdivisions)
				: SpherifiedBodyProfile.DefaultMonolith(subdivisions);

			meshes[baseLen + i] = BuildArrayMesh(meshSeed, profile, out SurfaceAnchor[] s);
			samples[baseLen + i] = s;
		}

		return new SpherifiedBank(meshes, samples);
	}
}
