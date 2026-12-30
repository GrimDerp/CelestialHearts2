//ShipAiFactoryTests.cs
using System;
using CelestialHearts2.ShipAi;
using Xunit;

namespace CelestialHearts2.Tests
{
    public sealed class ShipAiFactoryTests
    {
        private const string ValidKeel0Json = """
        {
          "schema_version": "1.0.0",
          "asset_pack_id": "core_v1",
          "origin_tag": "core",
          "codename": "KEEL-0",
          "display_name": "Keel-0",
          "role_archetype": "Aegis Vanguard",
          "canon_book_ref": "Heliotrope Enterprise V7 :: Volume 1 Command & Vanguard :: KEEL-0",
          "stage_1_primitive": {
            "geometry_type": "capsule",
            "wireframe_hex": "#4FD1E8",
            "accent_hex": "#4FD1E8"
          },
          "stage_2_pixel": {
            "sprite_sheet_path": "res://assets/ships/keel_0/keel_0_pixel_sheet.png",
            "deterministic_seed": 20261200,
            "palette_lock": ["#10223B", "#E86F74", "#4FD1E8", "#F5B971", "#23262E"]
          },
          "stage_3_anime": {
            "portrait_resource_path": "res://assets/portraits/keel_0/keel_0_anime_highres.png",
            "framing_anchor_offset": { "x": 0.0, "y": -0.08 }
          },
          "base_stats": {
            "str": 14, "dex": 9, "con": 16, "int": 10, "wis": 11, "cha": 10,
            "presence": 60, "luck": 4, "bravery": 40, "faith": 35
          },
          "starter_shader_id": "lunar_flux",
          "dialogue_bank_id": "dlg_keel_0_core"
        }
        """;

        [Fact]
        public void ParseAndValidate_AcceptsCanonicalKeel0()
        {
            var result = ShipAiFactory.ParseAndValidate(ValidKeel0Json);
            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
            Assert.NotNull(result.Definition);
            Assert.Equal("KEEL-0", result.Definition!.Codename);
            Assert.Equal(5, result.Definition.ToZoneVisualContext().Palette5.Count);
        }

        [Fact]
        public void ParseAndValidate_RejectsUnknownProperty()
        {
            string bad = ValidKeel0Json.Replace("\"dialogue_bank_id\": \"dlg_keel_0_core\"",
                "\"dialogue_bank_id\": \"dlg_keel_0_core\", \"unexpected_field\": true");
            var result = ShipAiFactory.ParseAndValidate(bad);
            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.Code == "JSON_PARSE_ERROR");
        }

        [Fact]
        public void ResolveOrFallback_ReturnsKeel0WhenAdditivePackMissing()
        {
            var factory = new ShipAiFactory();
            Assert.True(factory.TryRegisterFromJson(ValidKeel0Json, out _));

            var resolved = factory.ResolveOrFallback("SOLSTICE-01", out bool usedFallback);
            Assert.True(usedFallback);
            Assert.Equal("KEEL-0", resolved.Codename);
            Assert.Contains(factory.LoadErrors, e => e.Code == "MISSING_PACK_FALLBACK");
        }
    }
}