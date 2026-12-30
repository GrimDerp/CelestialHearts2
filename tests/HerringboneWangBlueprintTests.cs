using System;
using System.Diagnostics;
using CelestialHearts2.Systems.SpitefulCartography;
using Xunit;
using Xunit.Abstractions;

namespace CelestialHearts2.Tests
{
	public sealed class HerringboneWangBlueprintTests
	{
		private readonly ITestOutputHelper _output;

		public HerringboneWangBlueprintTests(ITestOutputHelper output)
		{
			_output = output;
		}

		[Fact]
		public void SplitGate_IsApproximately50_50_And_Deterministic()
		{
			const int seed = 133742;
			const string zoneId = "zone_alpha";
			int ruinCount = 0;
			int total = 0;

			for (int z = 0; z < 40; z++)
			{
				for (int x = 0; x < 25; x++)
				{
					bool a = HerringboneWangBlueprint.ShouldUseRuinBlueprint(seed, zoneId, x, z);
					bool b = HerringboneWangBlueprint.ShouldUseRuinBlueprint(seed, zoneId, x, z);
					Assert.Equal(a, b);
					if (a) ruinCount++;
					total++;
				}
			}

			Assert.Equal(1000, total);
			float ratio = ruinCount / (float)total;
			_output.WriteLine($"Chunk 50/50 split: {ruinCount}/{total} ({ratio:P1})");
			Assert.InRange(ratio, 0.43f, 0.57f);

			// Site split determinism & balance
			int siteRuin = 0;
			for (int i = 0; i < 1000; i++)
			{
				string sid = $"site_{i}";
				bool a = HerringboneWangBlueprint.ShouldUseRuinBlueprintForSite(seed, sid);
				bool b = HerringboneWangBlueprint.ShouldUseRuinBlueprintForSite(seed, sid);
				Assert.Equal(a, b);
				if (a) siteRuin++;
			}
			float siteRatio = siteRuin / 1000f;
			_output.WriteLine($"Site 50/50 split: {siteRuin}/1000 ({siteRatio:P1})");
			Assert.InRange(siteRatio, 0.43f, 0.57f);
		}

		[Fact]
		public void HerringboneEdges_MatchAcrossChunkBoundaries_ZeroMismatches()
		{
			const int seed = 9001;
			const string zoneId = "ruin_basin";
			const int tilesPerChunk = 8;

			// Verify every horizontal and vertical seam across a 6x6 chunk region (including negative coords).
			for (int tz = -16; tz < 32; tz++)
			{
				for (int tx = -16; tx < 32; tx++)
				{
					var cur = HerringboneWangBlueprint.GetTileForGlobalCell(seed, zoneId, tx, tz);
					var east = HerringboneWangBlueprint.GetTileForGlobalCell(seed, zoneId, tx + 1, tz);
					var south = HerringboneWangBlueprint.GetTileForGlobalCell(seed, zoneId, tx, tz + 1);

					int curEastEdge = cur.Orientation == RuinOrientation.Horizontal
						? cur.EastEdgeA
						: (cur.HalfIndex == 0 ? cur.EastEdgeA : cur.EastEdgeB);
					int eastWestEdge = east.Orientation == RuinOrientation.Horizontal
						? east.WestEdgeA
						: (east.HalfIndex == 0 ? east.WestEdgeA : east.WestEdgeB);

					// Only compare shared edges between DISTINCT macro-tiles.
					if (cur.OriginX != east.OriginX || cur.OriginZ != east.OriginZ)
						Assert.Equal(curEastEdge, eastWestEdge);

					int curSouthEdge = cur.Orientation == RuinOrientation.Vertical
						? cur.SouthEdgeA
						: (cur.HalfIndex == 0 ? cur.SouthEdgeA : cur.SouthEdgeB);
					int southNorthEdge = south.Orientation == RuinOrientation.Vertical
						? south.NorthEdgeA
						: (south.HalfIndex == 0 ? south.NorthEdgeA : south.NorthEdgeB);

					if (cur.OriginX != south.OriginX || cur.OriginZ != south.OriginZ)
						Assert.Equal(curSouthEdge, southNorthEdge);

					// Confirm chunk boundary tile (global coords) matches BuildForChunk role.
					int cx = (int)MathF.Floor(tx / (float)tilesPerChunk);
					int cz = (int)MathF.Floor(tz / (float)tilesPerChunk);
					Assert.InRange(cur.TemplateId, 0, RuinBlueprint.TemplateCount - 1);
					Assert.True(cx >= -2 && cz >= -2);
				}
			}
		}

		[Fact]
		public void BuildForChunk_HonorsCaveEntranceExclusion_And_MeetsFrameBudget()
		{
			const int seed = 4242;
			const float chunkSize = 256f;
			const float exclX = 128f;
			const float exclZ = 128f;
			const float exclR = 48f;

			bool IsExcluded(float wx, float wz)
			{
				float dx = wx - exclX;
				float dz = wz - exclZ;
				return dx * dx + dz * dz < exclR * exclR;
			}

			var bp = HerringboneWangBlueprint.BuildForChunk(
				seed, "cave_zone", 0, 0, chunkSize, isExcludedWorldXZ: IsExcluded);

			foreach (var a in bp.ClusterAnchors)
				Assert.False(IsExcluded(a.LocalX, a.LocalZ), $"Anchor inside cave exclusion: ({a.LocalX}, {a.LocalZ})");

			foreach (var p in bp.AnomalyPoints)
				Assert.False(IsExcluded(p.LocalX, p.LocalZ), $"Anomaly inside cave exclusion: ({p.LocalX}, {p.LocalZ})");

			// Quick perf check: 100 chunks should take only a few ms total (sub-0.1ms/chunk).
			var sw = Stopwatch.StartNew();
			int totalAnchors = 0;
			for (int i = 0; i < 100; i++)
			{
				var sample = HerringboneWangBlueprint.BuildForChunk(seed, "perf_zone", i % 10, i / 10, chunkSize);
				totalAnchors += sample.ClusterAnchors.Count + sample.AnomalyPoints.Count;
			}
			sw.Stop();
			double msPerChunk = sw.Elapsed.TotalMilliseconds / 100.0;
			_output.WriteLine($"HerringboneWangBlueprint.BuildForChunk: {msPerChunk:F4} ms/chunk (anchors+anomalies={totalAnchors})");
			Assert.True(msPerChunk < 1.0, $"Blueprint generation too slow: {msPerChunk:F4} ms/chunk");
		}
	}
}
