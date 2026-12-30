using System;
using System.Numerics;
using CelestialHearts2.Systems.SpitefulCartography;
using Xunit;

namespace CelestialHearts2.Tests
{
	public sealed class PaletteMaterialTableTests
	{
		[Theory]
		[InlineData("lush")]
		[InlineData("volcanic")]
		[InlineData("frost")]
		[InlineData("arid")]
		[InlineData("aether")]
		[InlineData("ruin")]
		public void BuildForTheme_AlwaysProduces16AlignedEntries(string theme)
		{
			var table = PaletteMaterialTable.BuildForTheme(theme);
			Assert.Equal(PaletteMaterialTable.EntryCount, table.Length);

			foreach (var e in table)
			{
				Assert.InRange(e.Roughness, 0f, 1f);
				Assert.InRange(e.Emissiveness, 0f, 1f);
				Assert.InRange(e.Reflectivity, 0f, 1f);
				Assert.InRange(e.BumpHeight, 0f, 1f);
				Assert.True(e.Friction > 0f);
			}
		}

		[Fact]
		public void ThemeOverrides_MatchExpectedPhysicsAndReactivity()
		{
			var volcanic = PaletteMaterialTable.BuildForTheme("volcanic");
			Assert.True(volcanic[8].Emissiveness >= 0.9f);
			Assert.True(volcanic[8].ReactiveFlags.HasFlag(MaterialReactiveFlags.HeatHazard));

			var frost = PaletteMaterialTable.BuildForTheme("frost");
			Assert.True(frost[4].Friction < 0.25f);
			Assert.True(frost[4].ReactiveFlags.HasFlag(MaterialReactiveFlags.Slippery));

			var ruin = PaletteMaterialTable.BuildForTheme("ruin");
			Assert.Equal(DestructibilityTier.Reinforced, ruin[0].Destructibility);
			Assert.True(ruin[0].Hardness >= 2.5f);
		}

		[Fact]
		public void CanBreak_BlocksIndestructible_And_ScalesByHardness()
		{
			var lush = PaletteMaterialTable.BuildForTheme("lush");

			// Bedrock index 15 is indestructible
			Assert.False(PaletteMaterialTable.CanBreak(PaletteMaterialTable.GetSafe(lush, 15), 10f, out float dmgBedrock));
			Assert.Equal(0f, dmgBedrock);

			// Out-of-range index clamps safely instead of throwing
			var clampedHigh = PaletteMaterialTable.GetSafe(lush, 999);
			Assert.Equal(lush[15], clampedHigh);
			var clampedLow = PaletteMaterialTable.GetSafe(lush, -5);
			Assert.Equal(lush[0], clampedLow);

			// High hardness reduces effective damage vs brittle cap
			Assert.True(PaletteMaterialTable.CanBreak(lush[0], 1.0f, out float dmgCap));
			Assert.True(PaletteMaterialTable.CanBreak(lush[12], 1.0f, out float dmgStone));
			Assert.True(dmgCap > dmgStone);
		}

		[Fact]
		public void NormalFromBumpHeights_ProducesUnitLengthVectors()
		{
			var lush = PaletteMaterialTable.BuildForTheme("lush");
			int[,] grid = { { 0, 8 }, { 4, 12 } };
			int w = 2, h = 2;
			const float bump = 2.2f;

			for (int y = 0; y < h; y++)
			{
				int ym = (y - 1 + h) % h, yp = (y + 1) % h;
				for (int x = 0; x < w; x++)
				{
					int xm = (x - 1 + w) % w, xp = (x + 1) % w;
					float dx = (PaletteMaterialTable.GetSafe(lush, grid[xp, ym]).BumpHeight + 2f * PaletteMaterialTable.GetSafe(lush, grid[xp, y]).BumpHeight + PaletteMaterialTable.GetSafe(lush, grid[xp, yp]).BumpHeight)
							 - (PaletteMaterialTable.GetSafe(lush, grid[xm, ym]).BumpHeight + 2f * PaletteMaterialTable.GetSafe(lush, grid[xm, y]).BumpHeight + PaletteMaterialTable.GetSafe(lush, grid[xm, yp]).BumpHeight);
					float dy = (PaletteMaterialTable.GetSafe(lush, grid[xm, yp]).BumpHeight + 2f * PaletteMaterialTable.GetSafe(lush, grid[x, yp]).BumpHeight + PaletteMaterialTable.GetSafe(lush, grid[xp, yp]).BumpHeight)
							 - (PaletteMaterialTable.GetSafe(lush, grid[xm, ym]).BumpHeight + 2f * PaletteMaterialTable.GetSafe(lush, grid[x, ym]).BumpHeight + PaletteMaterialTable.GetSafe(lush, grid[xp, ym]).BumpHeight);
					Vector3 n = Vector3.Normalize(new Vector3(-dx * bump, -dy * bump, 1.0f));
					Assert.InRange(n.Length(), 0.999f, 1.001f);
					Assert.True(n.Z > 0f);
				}
			}
		}

		[Theory]
		[InlineData("lush")]
		[InlineData("volcanic")]
		[InlineData("frost")]
		[InlineData("arid")]
		[InlineData("aether")]
		[InlineData("ruin")]
		public void BuildForTheme8x8_Produces64Entries_AlignedWith4x4Base(string theme)
		{
			var table4 = PaletteMaterialTable.BuildForTheme(theme);
			var table8 = PaletteMaterialTable.BuildForTheme8x8(theme);
			Assert.Equal(PaletteMaterialTable.EntryCount8x8, table8.Length);

			// Rows 0–3, cols 0–3 match the 4x4 table identically.
			for (int row = 0; row < 4; row++)
				for (int col = 0; col < 4; col++)
					Assert.Equal(table4[row * 4 + col], table8[row * 8 + col]);

			foreach (var e in table8)
			{
				Assert.InRange(e.Roughness, 0f, 1f);
				Assert.InRange(e.Emissiveness, 0f, 1f);
				Assert.InRange(e.Reflectivity, 0f, 1f);
				Assert.InRange(e.BumpHeight, 0f, 1f);
				Assert.True(e.Friction > 0f);
			}

			// Row 6 hull bands: visor is glossy, emissive strip glows.
			Assert.True(table8[6 * 8 + 4].Reflectivity >= 0.85f);
			Assert.True(table8[6 * 8 + 6].Emissiveness >= 0.90f);

			// Row 7 cycling ramp is emissive and clamps safely at 63.
			Assert.True(table8[7 * 8 + 2].Emissiveness >= 0.95f);
			Assert.Equal(table8[63], PaletteMaterialTable.GetSafe(table8, 999));
		}
	}
}
