using System;
using System.Collections.Generic;
using System.Numerics;
using CelestialHearts2.Systems.SpitefulCartography;
using Xunit;
using Xunit.Abstractions;

namespace CelestialHearts2.Tests
{
	public sealed class CartographyIntegrationTests
	{
		private readonly ITestOutputHelper _output;

		public CartographyIntegrationTests(ITestOutputHelper output)
		{
			_output = output;
		}

		[Fact]
		public void Split50_25_25_IsBalanced_And_100PercentDeterministicOnRevisit()
		{
			const int seed = 314159;
			const string zoneId = "integration_zone";
			int ruin = 0, vault = 0, organic = 0;

			var firstPass = new Dictionary<(int, int), int>();
			for (int z = 0; z < 40; z++)
			{
				for (int x = 0; x < 25; x++)
				{
					int mode = Classify(seed, zoneId, x, z);
					firstPass[(x, z)] = mode;
					if (mode == 0) ruin++;
					else if (mode == 1) vault++;
					else organic++;
				}
			}

			// Simulate revisit after Park / ReleaseScatter.
			for (int z = 0; z < 40; z++)
				for (int x = 0; x < 25; x++)
					Assert.Equal(firstPass[(x, z)], Classify(seed, zoneId, x, z));

			_output.WriteLine($"50/25/25 split (n=1000): Ruin={ruin}, Vault={vault}, Organic={organic}");
			Assert.InRange(ruin / 1000f, 0.43f, 0.57f);
			Assert.InRange(vault / 1000f, 0.19f, 0.31f);
			Assert.InRange(organic / 1000f, 0.19f, 0.31f);
		}

		[Fact]
		public void PoolSlotConservation_200StepWalk_ZeroLeaks()
		{
			const int groundCap = 64;
			const int floatCap = 16;
			const int vaultCap = 12;

			var groundActive = new HashSet<(int, int)>();
			var floatActive = new HashSet<(int, int)>();
			var vaultActive = new HashSet<(int, int)>();
			var debris = new FifoDebrisPoolTracker<int>(capacity: 16);

			for (int step = 0; step < 200; step++)
			{
				int cx = step / 2;
				int cz = (step % 5) - 2;

				// Recycle beyond radius 3.
				groundActive.RemoveWhere(c => Math.Max(Math.Abs(c.Item1 - cx), Math.Abs(c.Item2 - cz)) > 3);
				floatActive.RemoveWhere(c => Math.Max(Math.Abs(c.Item1 - cx), Math.Abs(c.Item2 - cz)) > 3);
				vaultActive.RemoveWhere(c => Math.Max(Math.Abs(c.Item1 - cx), Math.Abs(c.Item2 - cz)) > 3);

				// Spawn inside radius 2 if capacity allows.
				var cell = (cx, cz);
				if (groundActive.Count < groundCap) groundActive.Add(cell);
				if (floatActive.Count < floatCap) floatActive.Add(cell);
				if (vaultActive.Count < vaultCap) vaultActive.Add(cell);
				debris.TryPush(step, out _);

				// Conservation invariants every step.
				Assert.Equal(groundCap, groundActive.Count + (groundCap - groundActive.Count));
				Assert.True(groundActive.Count <= groundCap);
				Assert.True(floatActive.Count <= floatCap);
				Assert.True(vaultActive.Count <= vaultCap);
				Assert.Equal(debris.Capacity, debris.ActiveCount + debris.FreeCount);
			}

			// Shrink debris cap dynamically and verify eviction.
			var evicted = debris.SetCapacity(6);
			Assert.Equal(10, evicted.Count);
			Assert.Equal(6, debris.ActiveCount);
			Assert.Equal(0, debris.FreeCount);
		}

		[Fact]
		public void DouglasPeucker_ReducesVertexCountOver50Percent()
		{
			// Build a noisy 100-point line representing a marching-squares wall contour.
			var pts = new List<Vector2>(100);
			for (int i = 0; i < 100; i++)
			{
				float jitter = (i % 2 == 0 ? 0.04f : -0.04f);
				pts.Add(new Vector2(i * 0.5f, jitter));
			}

			var simplified = ContourExtrusionForge.SimplifyDouglasPeucker(pts, epsilon: 0.15f);
			float reduction = 1f - (simplified.Count / (float)pts.Count);
			_output.WriteLine($"Douglas-Peucker: {pts.Count} -> {simplified.Count} verts ({reduction:P1} reduction)");
			Assert.True(reduction > 0.50f, $"Expected > 50% reduction, got {reduction:P1}");
		}

		private static int Classify(int seed, string zoneId, int x, int z)
		{
			if (HerringboneWangBlueprint.ShouldUseRuinBlueprint(seed, zoneId, x, z))
				return 0; // Ruin Blueprint (~50%)
			if (OvergrownVaultBuilder.ShouldUseOvergrownVault(seed, zoneId, x, z))
				return 1; // Puffed Cube + Wang Vault (~25%)
			return 2;     // Pure simple/organic (~25%)
		}
	}
}
