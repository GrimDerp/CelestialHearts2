using CelestialHearts2.Systems.SpitefulCartography;
using Xunit;

namespace CelestialHearts2.Tests
{
	public sealed class TerrainGuardrailsTests
	{
		[Fact]
		public void Guardrails_BlockProtectedAnchor_Indestructible_And_UnderTier()
		{
			var core = new TerrainGuardrailCore();
			core.RegisterProtectedAnchor(new ProtectedAnchorVolume("shrine_01", 10f, 0f, 10f, 6f, "shrine"));

			var lush = PaletteMaterialTable.BuildForTheme("lush");

			// 1. Inside protected anchor volume -> BlockedProtectedAnchor
			var anchorRes = core.EvaluateEdit(12f, 0f, 10f, 2f, 5f, toolTier: 3, lush[0], isCarve: true);
			Assert.Equal(DeltaResult.BlockedProtectedAnchor, anchorRes.Result);
			Assert.Equal("shrine_01", anchorRes.BlockedById);

			// 2. Indestructible bedrock index 15 -> BlockedIndestructible
			var indRes = core.EvaluateEdit(100f, 0f, 100f, 2f, 5f, toolTier: 3, lush[15], isCarve: true);
			Assert.Equal(DeltaResult.BlockedIndestructible, indRes.Result);

			// 3. Reinforced masonry (tier 2) with starter tool (tier 0) -> InsufficientTier
			var tierRes = core.EvaluateEdit(100f, 0f, 100f, 2f, 5f, toolTier: 0, lush[12], isCarve: true);
			Assert.Equal(DeltaResult.InsufficientTier, tierRes.Result);
			Assert.Equal((int)DestructibilityTier.Reinforced, tierRes.RequiredTier);

			// 4. Same reinforced masonry with tier 2 tool -> Applied
			var okRes = core.EvaluateEdit(100f, 0f, 100f, 2f, 5f, toolTier: 2, lush[12], isCarve: true);
			Assert.Equal(DeltaResult.Applied, okRes.Result);
			Assert.True(okRes.EffectiveStrength > 0f);
		}

		[Fact]
		public void Guardrails_EmitHazardFlags_ForVolcanicAndAether()
		{
			var core = new TerrainGuardrailCore();
			var volcanic = PaletteMaterialTable.BuildForTheme("volcanic");
			var res = core.EvaluateEdit(50f, 0f, 50f, 2f, 2f, toolTier: 1, volcanic[8], isCarve: true);

			Assert.Equal(DeltaResult.Applied, res.Result);
			Assert.True(res.TriggeredHazard.HasFlag(TerrainStatusFlags.HeatHazard));
			Assert.True(res.TriggeredHazard.HasFlag(TerrainStatusFlags.UnstableGround));
		}

		[Fact]
		public void TimedSiteEncounter_PreservesPrep_And_ResetsOnFailure()
		{
			var enc = new TimedSiteEncounter("vault_01", totalTargets: 2);
			Assert.Equal(SiteEncounterPhase.Prep, enc.Phase);

			enc.RecordPrepCarve();
			enc.RecordPrepCarve();
			Assert.Equal(2, enc.PrepCarvesCount);

			enc.CollectTarget(); // First pickup starts countdown
			Assert.Equal(SiteEncounterPhase.ActiveTimer, enc.Phase);
			Assert.Equal(2, enc.PrepCarvesCount); // Carved prep routes preserved

			enc.Tick(120f); // Timeout -> ResolvedFailed + NeedsDeltaFlush
			Assert.Equal(SiteEncounterPhase.ResolvedFailed, enc.Phase);
			Assert.True(enc.NeedsDeltaFlush);

			enc.Reset();
			Assert.Equal(SiteEncounterPhase.Prep, enc.Phase);
			Assert.Equal(0, enc.CollectedTargets);
			Assert.True(enc.NeedsDeltaFlush);
			enc.AcknowledgeDeltaFlush();
			Assert.False(enc.NeedsDeltaFlush);
		}
	}
}
