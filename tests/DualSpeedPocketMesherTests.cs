using System;
using System.Diagnostics;
using System.Numerics;
using CelestialHearts2.Systems.SpitefulCartography;
using Xunit;
using Xunit.Abstractions;

namespace CelestialHearts2.Tests
{
	public sealed class DualSpeedPocketMesherTests
	{
		private readonly ITestOutputHelper _output;

		public DualSpeedPocketMesherTests(ITestOutputHelper output) => _output = output;

		private static VoxelPocketVolume BuildTestPocket48()
		{
			var vol = new VoxelPocketVolume(48, 1.0f);
			// Fill solid shell with carved interior room + floor + pillar
			for (int y = 0; y < 48; y++)
				for (int z = 0; z < 48; z++)
					for (int x = 0; x < 48; x++)
					{
						bool isWall = x < 4 || x >= 44 || y < 4 || y >= 44 || z < 4 || z >= 44;
						bool isPillar = x >= 22 && x < 26 && z >= 22 && z < 26 && y < 38;
						if (isWall || isPillar)
							vol.Set(x, y, z, 1);
					}
			return vol;
		}

		[Fact]
		public void TierA_And_TierB_MatchBounds_And_GreedyReducesTriangles()
		{
			var vol = BuildTestPocket48();

			var swA = Stopwatch.StartNew();
			var culled = DualSpeedPocketMesher.BuildCulledMesh(vol);
			swA.Stop();

			var snap = vol.CreateSnapshot();
			var swB = Stopwatch.StartNew();
			var greedy = DualSpeedPocketMesher.BuildGreedyMesh(snap.Copy, snap.Dim, snap.VoxelSize, snap.Version);
			swB.Stop();

			Assert.True(culled.TriangleCount > 0);
			Assert.True(greedy.TriangleCount > 0);
			Assert.True(greedy.TriangleCount < culled.TriangleCount);

			static (Vector3 Min, Vector3 Max) Bounds(Vector3[] verts)
			{
				Vector3 min = verts[0], max = verts[0];
				foreach (var v in verts) { min = Vector3.Min(min, v); max = Vector3.Max(max, v); }
				return (min, max);
			}

			var bA = Bounds(culled.Vertices);
			var bB = Bounds(greedy.Vertices);
			Assert.Equal(bA.Min, bB.Min);
			Assert.Equal(bA.Max, bB.Max);

			// Benchmark partitioned 16³ sub-volume collision cost
			vol.Set(24, 24, 24, 0);
			var swSub = Stopwatch.StartNew();
			var subFaces = DualSpeedPocketMesher.BuildSubVolumeCollisionFaces(vol, 1, 1, 1);
			swSub.Stop();
			Assert.NotNull(subFaces);

			double ratio = (double)culled.TriangleCount / greedy.TriangleCount;
			_output.WriteLine($"Tier A Culled:  {culled.TriangleCount} tris in {swA.Elapsed.TotalMilliseconds:F2} ms");
			_output.WriteLine($"Tier B Greedy:  {greedy.TriangleCount} tris in {swB.Elapsed.TotalMilliseconds:F2} ms ({ratio:F1}x reduction)");
			_output.WriteLine($"16³ Sub-Col:    {subFaces.Length / 3} tris in {swSub.Elapsed.TotalMilliseconds:F2} ms");
		}

		[Fact]
		public void BoundsSafety_Full48Cube_NoOutOfBounds()
		{
			var vol = new VoxelPocketVolume(48, 1.0f);
			for (int y = 0; y < 48; y++)
				for (int z = 0; z < 48; z++)
					for (int x = 0; x < 48; x++)
						vol.Set(x, y, z, 1);

			var snap = vol.CreateSnapshot();
			var greedy = DualSpeedPocketMesher.BuildGreedyMesh(snap.Copy, snap.Dim, snap.VoxelSize, snap.Version);

			// A completely solid 48³ cube has exactly 6 outer faces = 12 triangles.
			Assert.Equal(12, greedy.TriangleCount);
			Assert.Equal(36, greedy.CollisionFaces.Length);
		}

		[Fact]
		public void CollisionSyncBound_And_VersionSafety()
		{
			var vol = BuildTestPocket48();
			var staleSnap = vol.CreateSnapshot();

			// Carve floor voxel at (10, 3, 10)
			vol.Set(10, 3, 10, 0);
			Assert.True(vol.CollisionDirty);
			Assert.Equal(PocketMeshState.DirtyFast, vol.State);

			// Stale greedy build from before the carve must be rejected
			var staleGreedy = DualSpeedPocketMesher.BuildGreedyMesh(staleSnap.Copy, staleSnap.Dim, staleSnap.VoxelSize, staleSnap.Version);
			Assert.False(vol.TryApplyGreedyResult(staleGreedy));

			// Sync bound flushes collision within MaxCollisionDeferFrames
			for (int f = 0; f < VoxelPocketVolume.MaxCollisionDeferFrames; f++)
				vol.Tick(0.016f, inPlayerProximity: false);
			Assert.True(vol.ShouldFlushCollisionNow(inPlayerProximity: false));

			vol.ClearCollisionDirty();
			Assert.False(vol.CollisionDirty);
		}
	}
}
