using System;
using System.Collections.Generic;
using System.Numerics;

namespace CelestialHearts2.Systems.SpitefulCartography;

public enum SpherifiedBodyKind : byte
{
	Asteroid = 0,
	FloatingMonolith = 1
}

public readonly record struct SpherifiedBodyProfile(
	SpherifiedBodyKind Kind,
	int Subdivisions,
	float BaseRadius,
	Vector3 ScaleXYZ,
	float NoiseFrequency,
	float NoiseAmplitude,
	int TerraceSteps,
	bool FlatShaded
)
{
	public static SpherifiedBodyProfile DefaultAsteroid(int subdivisions = 10) => new(
		SpherifiedBodyKind.Asteroid,
		Math.Clamp(subdivisions, 4, 20),
		BaseRadius: 2.2f,
		ScaleXYZ: new Vector3(1.25f, 0.82f, 1.05f),
		NoiseFrequency: 2.4f,
		NoiseAmplitude: 0.38f,
		TerraceSteps: 5,
		FlatShaded: true);

	public static SpherifiedBodyProfile DefaultMonolith(int subdivisions = 10) => new(
		SpherifiedBodyKind.FloatingMonolith,
		Math.Clamp(subdivisions, 4, 20),
		BaseRadius: 1.8f,
		ScaleXYZ: new Vector3(0.85f, 2.35f, 0.85f),
		NoiseFrequency: 1.85f,
		NoiseAmplitude: 0.34f,
		TerraceSteps: 6,
		FlatShaded: true);
}

public readonly record struct SurfaceAnchor(Vector3 Position, Vector3 Normal);

public sealed class RawSpherifiedMesh
{
	public Vector3[] Vertices { get; init; } = Array.Empty<Vector3>();
	public Vector3[] Normals { get; init; } = Array.Empty<Vector3>();
	public Vector2[] Uvs { get; init; } = Array.Empty<Vector2>();
	public int[] Indices { get; init; } = Array.Empty<int>();
	public SurfaceAnchor[] SurfaceSamples { get; init; } = Array.Empty<SurfaceAnchor>();
}

/// <summary>
/// Pure C# 6-face analytic spherified-cube heightmap builder (zero GodotSharp dependency).
/// Displaces along the 3D unit-sphere normal n so all 12 cube-face boundaries share
/// bit-identical radii with zero seam cracks.
/// </summary>
public static class SpherifiedCubeMath
{
	// Six orthonormal face frames: (Normal, AxisU, AxisV).
	private static readonly (Vector3 N, Vector3 U, Vector3 V)[] FaceFrames =
	{
		(new Vector3( 1,  0,  0), new Vector3( 0,  0, -1), new Vector3(0, 1,  0)), // +X
		(new Vector3(-1,  0,  0), new Vector3( 0,  0,  1), new Vector3(0, 1,  0)), // -X
		(new Vector3( 0,  1,  0), new Vector3( 1,  0,  0), new Vector3(0, 0, -1)), // +Y
		(new Vector3( 0, -1,  0), new Vector3( 1,  0,  0), new Vector3(0, 0,  1)), // -Y
		(new Vector3( 0,  0,  1), new Vector3( 1,  0,  0), new Vector3(0, 1,  0)), // +Z
		(new Vector3( 0,  0, -1), new Vector3(-1,  0,  0), new Vector3(0, 1,  0)), // -Z
	};

	/// <summary>
	/// Analytic cube-to-sphere projection avoiding naive normalization corner pinching.
	/// </summary>
	public static Vector3 CubeToUnitSphere(Vector3 c)
	{
		float x = c.X, y = c.Y, z = c.Z;
		float x2 = x * x, y2 = y * y, z2 = z * z;
		float sx = x * MathF.Sqrt(Math.Max(0f, 1f - y2 * 0.5f - z2 * 0.5f + (y2 * z2) / 3f));
		float sy = y * MathF.Sqrt(Math.Max(0f, 1f - z2 * 0.5f - x2 * 0.5f + (z2 * x2) / 3f));
		float sz = z * MathF.Sqrt(Math.Max(0f, 1f - x2 * 0.5f - y2 * 0.5f + (x2 * y2) / 3f));
		return Vector3.Normalize(new Vector3(sx, sy, sz));
	}

	/// <summary>
	/// Deterministic 3D displacement evaluated strictly from the 3D unit sphere direction n.
	/// Guarantees zero seam gaps along all 12 cube-face edges.
	/// </summary>
	public static float SampleDisplacement(Vector3 unitDir, int seed, in SpherifiedBodyProfile profile)
	{
		if (profile.NoiseAmplitude <= 0f)
			return profile.BaseRadius;

		float f = profile.NoiseFrequency;
		float n01 = Sample3DFbm01(unitDir.X * f, unitDir.Y * f, unitDir.Z * f, seed, 3);

		if (profile.TerraceSteps >= 2)
		{
			float stepped = MathF.Floor(n01 * profile.TerraceSteps) / profile.TerraceSteps;
			n01 = n01 * 0.35f + stepped * 0.65f;
		}

		// Monoliths get crisp vertical shelf banding in addition to 3D noise.
		if (profile.Kind == SpherifiedBodyKind.FloatingMonolith)
		{
			float band = MathF.Abs(MathF.Sin(unitDir.Y * MathF.PI * 3.0f));
			n01 = n01 * 0.72f + band * 0.28f;
		}

		return profile.BaseRadius * (1f + (n01 - 0.5f) * 2f * profile.NoiseAmplitude);
	}

	public static RawSpherifiedMesh BuildRawMesh(int seed, in SpherifiedBodyProfile profile)
	{
		int sub = Math.Clamp(profile.Subdivisions, 4, 20);
		int gridVerts = (sub + 1) * (sub + 1);
		int faceQuads = sub * sub;
		int totalTris = 6 * faceQuads * 2;

		var vertices = new List<Vector3>(profile.FlatShaded ? totalTris * 3 : 6 * gridVerts);
		var normals = new List<Vector3>(profile.FlatShaded ? totalTris * 3 : 6 * gridVerts);
		var uvs = new List<Vector2>(profile.FlatShaded ? totalTris * 3 : 6 * gridVerts);
		var indices = new List<int>(totalTris * 3);
		var sampleCandidates = new List<SurfaceAnchor>(12);

		var facePos = new Vector3[gridVerts];
		var faceUv = new Vector2[gridVerts];
		var faceDir = new Vector3[gridVerts];

		for (int f = 0; f < 6; f++)
		{
			var (fn, fu, fv) = FaceFrames[f];

			for (int iy = 0; iy <= sub; iy++)
			{
				float v = iy / (float)sub;
				float cv = v * 2f - 1f;
				for (int ix = 0; ix <= sub; ix++)
				{
					float u = ix / (float)sub;
					float cu = u * 2f - 1f;

					Vector3 cubePt = fn + fu * cu + fv * cv;
					Vector3 dir = CubeToUnitSphere(cubePt);
					float radius = SampleDisplacement(dir, seed, profile);
					Vector3 p = dir * radius;
					p = new Vector3(p.X * profile.ScaleXYZ.X, p.Y * profile.ScaleXYZ.Y, p.Z * profile.ScaleXYZ.Z);

					int vi = iy * (sub + 1) + ix;
					facePos[vi] = p;
					faceUv[vi] = new Vector2(u, v);
					faceDir[vi] = dir;
				}
			}

			// Collect a couple of outward-facing hull anchors per face for optional crystal sprouts.
			int mid = (sub / 2) * (sub + 1) + (sub / 2);
			if (faceDir[mid].Y > -0.25f)
				sampleCandidates.Add(new SurfaceAnchor(facePos[mid], Vector3.Normalize(facePos[mid])));

			if (!profile.FlatShaded)
			{
				int baseIdx = vertices.Count;
				for (int i = 0; i < gridVerts; i++)
				{
					vertices.Add(facePos[i]);
					normals.Add(Vector3.Normalize(facePos[i]));
					uvs.Add(faceUv[i]);
				}

				for (int iy = 0; iy < sub; iy++)
				{
					for (int ix = 0; ix < sub; ix++)
					{
						int a = baseIdx + iy * (sub + 1) + ix;
						int b = a + 1;
						int c = a + (sub + 1);
						int d = c + 1;

						EmitTriangleOutward(vertices, indices, a, b, d, fn);
						EmitTriangleOutward(vertices, indices, a, d, c, fn);
					}
				}
			}
			else
			{
				for (int iy = 0; iy < sub; iy++)
				{
					for (int ix = 0; ix < sub; ix++)
					{
						int a = iy * (sub + 1) + ix;
						int b = a + 1;
						int c = a + (sub + 1);
						int d = c + 1;

						EmitFlatTriangleOutward(vertices, normals, uvs, indices, facePos[a], facePos[b], facePos[d], faceUv[a], faceUv[b], faceUv[d]);
						EmitFlatTriangleOutward(vertices, normals, uvs, indices, facePos[a], facePos[d], facePos[c], faceUv[a], faceUv[d], faceUv[c]);
					}
				}
			}
		}

		// Pick 2..5 deterministic surface samples for optional radial crystal sprouts.
		int sampleCount = Math.Min(sampleCandidates.Count, 2 + (Math.Abs(seed) % 4));
		var samples = new SurfaceAnchor[sampleCount];
		for (int i = 0; i < sampleCount; i++)
			samples[i] = sampleCandidates[i];

		return new RawSpherifiedMesh
		{
			Vertices = vertices.ToArray(),
			Normals = normals.ToArray(),
			Uvs = uvs.ToArray(),
			Indices = indices.ToArray(),
			SurfaceSamples = samples
		};
	}

	private static void EmitTriangleOutward(List<Vector3> verts, List<int> indices, int i0, int i1, int i2, Vector3 faceHint)
	{
		Vector3 v0 = verts[i0];
		Vector3 v1 = verts[i1];
		Vector3 v2 = verts[i2];
		Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
		Vector3 center = (v0 + v1 + v2) / 3f;
		float d = n.LengthSquared() > 1e-8f ? Vector3.Dot(n, center) : Vector3.Dot(n, faceHint);

		if (d >= 0f)
		{
			indices.Add(i0);
			indices.Add(i1);
			indices.Add(i2);
		}
		else
		{
			indices.Add(i0);
			indices.Add(i2);
			indices.Add(i1);
		}
	}

	private static void EmitFlatTriangleOutward(
		List<Vector3> verts,
		List<Vector3> norms,
		List<Vector2> uvs,
		List<int> indices,
		Vector3 v0, Vector3 v1, Vector3 v2,
		Vector2 uv0, Vector2 uv1, Vector2 uv2)
	{
		Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
		Vector3 center = (v0 + v1 + v2) / 3f;
		if (Vector3.Dot(n, center) < 0f)
		{
			(v1, v2) = (v2, v1);
			(uv1, uv2) = (uv2, uv1);
			n = -n;
		}
		n = n.LengthSquared() > 1e-8f ? Vector3.Normalize(n) : Vector3.Normalize(center);

		int b = verts.Count;
		verts.Add(v0); verts.Add(v1); verts.Add(v2);
		norms.Add(n); norms.Add(n); norms.Add(n);
		uvs.Add(uv0); uvs.Add(uv1); uvs.Add(uv2);
		indices.Add(b); indices.Add(b + 1); indices.Add(b + 2);
	}

	private static float Sample3DFbm01(float x, float y, float z, int seed, int octaves)
	{
		float sum = 0f;
		float amp = 0.5f;
		float norm = 0f;
		float freq = 1f;

		for (int o = 0; o < octaves; o++)
		{
			sum += ValueNoise3D(x * freq, y * freq, z * freq, seed + o * 1013) * amp;
			norm += amp;
			amp *= 0.5f;
			freq *= 2.02f;
		}
		return Math.Clamp(sum / Math.Max(norm, 1e-5f), 0f, 1f);
	}

	private static float ValueNoise3D(float x, float y, float z, int seed)
	{
		int xi = (int)MathF.Floor(x);
		int yi = (int)MathF.Floor(y);
		int zi = (int)MathF.Floor(z);
		float xf = x - xi;
		float yf = y - yi;
		float zf = z - zi;
		float u = xf * xf * (3f - 2f * xf);
		float v = yf * yf * (3f - 2f * yf);
		float w = zf * zf * (3f - 2f * zf);

		float c000 = Hash01(xi, yi, zi, seed);
		float c100 = Hash01(xi + 1, yi, zi, seed);
		float c010 = Hash01(xi, yi + 1, zi, seed);
		float c110 = Hash01(xi + 1, yi + 1, zi, seed);
		float c001 = Hash01(xi, yi, zi + 1, seed);
		float c101 = Hash01(xi + 1, yi, zi + 1, seed);
		float c011 = Hash01(xi, yi + 1, zi + 1, seed);
		float c111 = Hash01(xi + 1, yi + 1, zi + 1, seed);

		float x00 = c000 + (c100 - c000) * u;
		float x10 = c010 + (c110 - c010) * u;
		float x01 = c001 + (c101 - c001) * u;
		float x11 = c011 + (c111 - c011) * u;
		float y0 = x00 + (x10 - x00) * v;
		float y1 = x01 + (x11 - x01) * v;
		return y0 + (y1 - y0) * w;
	}

	private static float Hash01(int x, int y, int z, int seed)
	{
		unchecked
		{
			ulong h = (ulong)(uint)seed;
			h ^= (ulong)(uint)x * 0x9E3779B97F4A7C15UL;
			h ^= (ulong)(uint)y * 0xBF58476D1CE4E5B9UL;
			h ^= (ulong)(uint)z * 0x94D049BB133111EBUL;
			h = (h ^ (h >> 30)) * 0xBF58476D1CE4E5B9UL;
			h = (h ^ (h >> 27)) * 0x94D049BB133111EBUL;
			h ^= h >> 31;
			return (h & 0xFFFFFFUL) / (float)0x1000000;
		}
	}
}
