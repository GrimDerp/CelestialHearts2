using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using CelestialHearts2.Systems.SpitefulCartography;
using Xunit;
using Xunit.Abstractions;

namespace CelestialHearts2.Tests
{
	public sealed class SpherifiedCubeMeshTests
	{
		private readonly ITestOutputHelper _output;

		public SpherifiedCubeMeshTests(ITestOutputHelper output)
		{
			_output = output;
		}

		[Fact]
		public void BothPresets_ProduceOutwardNormals_And_ValidIndices()
		{
			var sw = Stopwatch.StartNew();
			var asteroid = SpherifiedCubeMath.BuildRawMesh(12345, SpherifiedBodyProfile.DefaultAsteroid(10));
			var monolith = SpherifiedCubeMath.BuildRawMesh(67890, SpherifiedBodyProfile.DefaultMonolith(10));
			sw.Stop();

			AssertMeshValid(asteroid, "Asteroid");
			AssertMeshValid(monolith, "FloatingMonolith");

			_output.WriteLine($"Bake 2x spherified meshes (sub=10): {sw.Elapsed.TotalMilliseconds:F2} ms | " +
				$"verts={asteroid.Vertices.Length}, tris={asteroid.Indices.Length / 3} each");
		}

		[Fact]
		public void CubeEdges_HaveZeroSeamGaps_AcrossAll6Faces()
		{
			// Quantize cube-edge vertex coordinates on a smooth displaced mesh: every boundary vertex
			// must have exact matching displaced positions across adjacent faces (distSq < 1e-6).
			var profile = SpherifiedBodyProfile.DefaultAsteroid(8) with { FlatShaded = false };
			var mesh = SpherifiedCubeMath.BuildRawMesh(4242, profile);

			// Group vertices by their unit direction quantized to 1e-4; positions in the same bucket must match identically.
			var buckets = new Dictionary<(int, int, int), Vector3>();
			int sharedVerified = 0;

			for (int i = 0; i < mesh.Vertices.Length; i++)
			{
				Vector3 dir = Vector3.Normalize(mesh.Vertices[i]);
				var key = ((int)MathF.Round(dir.X * 1000f), (int)MathF.Round(dir.Y * 1000f), (int)MathF.Round(dir.Z * 1000f));
				if (buckets.TryGetValue(key, out Vector3 existing))
				{
					float distSq = Vector3.DistanceSquared(existing, mesh.Vertices[i]);
					Assert.True(distSq < 1e-6f, $"Seam gap detected: distSq={distSq}");
					sharedVerified++;
				}
				else
				{
					buckets[key] = mesh.Vertices[i];
				}
			}

			Assert.True(sharedVerified > 0, "Expected shared edge/corner vertices across 6 cube faces.");
			_output.WriteLine($"Verified {sharedVerified} shared cube-edge/corner vertices with zero seam gaps.");
		}

		private static void AssertMeshValid(RawSpherifiedMesh mesh, string label)
		{
			Assert.True(mesh.Vertices.Length > 0, $"{label}: no vertices");
			Assert.Equal(mesh.Vertices.Length, mesh.Normals.Length);
			Assert.Equal(mesh.Vertices.Length, mesh.Uvs.Length);
			Assert.True(mesh.Indices.Length > 0 && mesh.Indices.Length % 3 == 0, $"{label}: invalid index count");
			Assert.InRange(mesh.SurfaceSamples.Length, 2, 5);

			int outwardTris = 0;
			for (int i = 0; i < mesh.Indices.Length; i += 3)
			{
				Vector3 v0 = mesh.Vertices[mesh.Indices[i]];
				Vector3 v1 = mesh.Vertices[mesh.Indices[i + 1]];
				Vector3 v2 = mesh.Vertices[mesh.Indices[i + 2]];
				Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
				Vector3 center = (v0 + v1 + v2) / 3f;
				Assert.True(Vector3.Dot(n, center) >= -1e-5f, $"{label}: inward-facing triangle at {i}");
				outwardTris++;
			}
			Assert.Equal(mesh.Indices.Length / 3, outwardTris);
		}
	}
}
