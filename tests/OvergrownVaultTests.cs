using System;
using System.Diagnostics;
using System.Numerics;
using CelestialHearts2.Systems.SpitefulCartography;
using Xunit;
using Xunit.Abstractions;

namespace CelestialHearts2.Tests
{
	public sealed class OvergrownVaultTests
	{
		private readonly ITestOutputHelper _output;

		public OvergrownVaultTests(ITestOutputHelper output)
		{
			_output = output;
		}

		[Fact]
		public void RemainingFeatureGate_IsApproximately50_50_And_Deterministic()
		{
			const int seed = 202612;
			const string zoneId = "vault_zone";
			int vaultCount = 0;
			int checkedCount = 0;

			for (int i = 0; checkedCount < 1000; i++)
			{
				int cx = i % 50;
				int cz = i / 50;
				// Only evaluate remaining features NOT already claimed by full Wang Ruin Blueprints.
				if (HerringboneWangBlueprint.ShouldUseRuinBlueprint(seed, zoneId, cx, cz))
					continue;

				bool a = OvergrownVaultBuilder.ShouldUseOvergrownVault(seed, zoneId, cx, cz);
				bool b = OvergrownVaultBuilder.ShouldUseOvergrownVault(seed, zoneId, cx, cz);
				Assert.Equal(a, b);
				if (a) vaultCount++;
				checkedCount++;
			}

			float ratio = vaultCount / (float)checkedCount;
			_output.WriteLine($"OvergrownVault split of remaining 1000 cells: {vaultCount}/{checkedCount} ({ratio:P1})");
			Assert.InRange(ratio, 0.43f, 0.57f);
		}

		[Fact]
		public void VaultLayout_And_Dome_KeepDoorwayCorridorClear()
		{
			const int seed = 7771;
			const float entranceRadius = 3.5f;
			const float domeRadius = 6.5f;

			var layout = OvergrownVaultBuilder.BuildVaultLayout(seed, "cave_01", entranceRadius, domeRadius);
			Assert.True(layout.RimPillars.Length > 0);
			Assert.InRange(layout.ThresholdCrystals.Length, 3, 8);

			foreach (var p in layout.RimPillars)
				Assert.False(OvergrownVaultBuilder.IsInsideDoorwayCorridor(p.X, p.Z, layout.DoorwayHalfWidth, entranceRadius));

			foreach (var c in layout.ThresholdCrystals)
				Assert.False(OvergrownVaultBuilder.IsInsideDoorwayCorridor(c.X, c.Z, layout.DoorwayHalfWidth, entranceRadius));

			var sw = Stopwatch.StartNew();
			var dome = OvergrownVaultBuilder.BuildVaultDomeRawMesh(seed, domeRadius, 8, layout.DoorwayHalfWidth, layout.DoorwayHeight);
			sw.Stop();

			Assert.True(dome.Vertices.Length > 0);
			Assert.True(dome.Indices.Length > 0 && dome.Indices.Length % 3 == 0);

			for (int i = 0; i < dome.Indices.Length; i += 3)
			{
				Vector3 v0 = dome.Vertices[dome.Indices[i]];
				Vector3 v1 = dome.Vertices[dome.Indices[i + 1]];
				Vector3 v2 = dome.Vertices[dome.Indices[i + 2]];
				Vector3 center = (v0 + v1 + v2) / 3f;

				Assert.True(center.Y >= -0.35f, $"Dome bottom triangle below clip plane: Y={center.Y}");
				bool insideNotch = center.Z < 0f && MathF.Abs(center.X) < layout.DoorwayHalfWidth && center.Y < layout.DoorwayHeight;
				Assert.False(insideNotch, $"Dome triangle blocks -Z doorway notch: {center}");
			}

			_output.WriteLine($"Vault dome bake (sub=8): {sw.Elapsed.TotalMilliseconds:F2} ms | " +
				$"verts={dome.Vertices.Length}, tris={dome.Indices.Length / 3}");
		}
	}
}
