// ShipAiDefinition.cs
// <copyright file="ShipAiDefinition.cs" company="Heliotrope / CelestialHearts2">
// Zero-external-dependency DTOs for StarShipAI agents targeting .NET 8/9 and Godot 4.7.2 C#.
// Uses custom snake_case JsonConverters so it compiles identically on both .NET 8 and .NET 9.
// </copyright>

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CelestialHearts2.ShipAi
{
    /// <summary>
    /// Provenance tag governing registry validation and UI badges.
    /// </summary>
    [JsonConverter(typeof(ShipAiOriginTagConverter))]
    public enum ShipAiOriginTag
    {
        Core,
        ContestWinner,
        FoundingAgent
    }

    /// <summary>
    /// Stage 1 primitive hull geometry types supported by StarShipEvolutionDriver.
    /// </summary>
    [JsonConverter(typeof(PrimitiveGeometryTypeConverter))]
    public enum PrimitiveGeometryType
    {
        Cube,
        Capsule,
        Tetrahedron,
        Octahedron,
        Dodecahedron
    }

    /// <summary>
    /// Structured validation error emitted when a ShipAI JSON record fails schema or semantic checks.
    /// </summary>
    public sealed record ShipAiValidationError(
        string FieldPath,
        string Code,
        string Message);

    /// <summary>
    /// Root DTO matching ShipAiSchema.json (Draft 2020-12).
    /// Unknown JSON properties are rejected during deserialization.
    /// </summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed class ShipAiDefinition
    {
        [JsonPropertyName("schema_version")]
        public string SchemaVersion { get; init; } = string.Empty;

        [JsonPropertyName("asset_pack_id")]
        public string AssetPackId { get; init; } = string.Empty;

        [JsonPropertyName("origin_tag")]
        public ShipAiOriginTag OriginTag { get; init; }

        [JsonPropertyName("codename")]
        public string Codename { get; init; } = string.Empty;

        [JsonPropertyName("display_name")]
        public string DisplayName { get; init; } = string.Empty;

        [JsonPropertyName("role_archetype")]
        public string RoleArchetype { get; init; } = string.Empty;

        [JsonPropertyName("canon_book_ref")]
        public string? CanonBookRef { get; init; }

        [JsonPropertyName("stage_1_primitive")]
        public Stage1PrimitiveSpec Stage1Primitive { get; init; } = new();

        [JsonPropertyName("stage_2_pixel")]
        public Stage2PixelSpec Stage2Pixel { get; init; } = new();

        [JsonPropertyName("stage_3_anime")]
        public Stage3AnimeSpec Stage3Anime { get; init; } = new();

        [JsonPropertyName("base_stats")]
        public ShipAiBaseStats BaseStats { get; init; } = new();

        [JsonPropertyName("starter_shader_id")]
        public string StarterShaderId { get; init; } = string.Empty;

        [JsonPropertyName("dialogue_bank_id")]
        public string DialogueBankId { get; init; } = string.Empty;

        /// <summary>
        /// Projects this definition into a deterministic CreativeSeedDescriptor / FrioFusionSeed input
        /// without mutating existing save schemas.
        /// </summary>
        public CreativeSeedDescriptor ToCreativeSeedDescriptor() => new(
            SeedId: Stage2Pixel.DeterministicSeed ?? ComputeStableSeed(Codename, AssetPackId),
            NamespaceTag: AssetPackId,
            PrimaryHex: Stage1Primitive.AccentHex,
            PaletteLock: Stage2Pixel.PaletteLock);

        /// <summary>
        /// Projects Stage 1–2 visual data into a ZoneVisualContext / PixelPaletteForge payload.
        /// </summary>
        public ZoneVisualContext ToZoneVisualContext() => new(
            Codename: Codename,
            ShaderId: StarterShaderId,
            WireframeHex: Stage1Primitive.WireframeHex,
            AccentHex: Stage1Primitive.AccentHex,
            Palette5: Stage2Pixel.PaletteLock);

        private static uint ComputeStableSeed(string codename, string assetPackId)
        {
            // FNV-1a 32-bit hash for cross-platform determinism (never use string.GetHashCode).
            unchecked
            {
                const uint offsetBasis = 2166136261u;
                const uint prime = 16777619u;
                uint hash = offsetBasis;
                string input = $"{codename}|{assetPackId}";
                foreach (char c in input)
                {
                    hash ^= c;
                    hash *= prime;
                }
                return hash;
            }
        }
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed class Stage1PrimitiveSpec
    {
        [JsonPropertyName("geometry_type")]
        public PrimitiveGeometryType GeometryType { get; init; }

        [JsonPropertyName("wireframe_hex")]
        public string WireframeHex { get; init; } = string.Empty;

        [JsonPropertyName("accent_hex")]
        public string AccentHex { get; init; } = string.Empty;
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed class Stage2PixelSpec
    {
        [JsonPropertyName("sprite_sheet_path")]
        public string? SpriteSheetPath { get; init; }

        [JsonPropertyName("deterministic_seed")]
        public uint? DeterministicSeed { get; init; }

        [JsonPropertyName("palette_lock")]
        public List<string> PaletteLock { get; init; } = new();
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed class Stage3AnimeSpec
    {
        [JsonPropertyName("portrait_resource_path")]
        public string PortraitResourcePath { get; init; } = string.Empty;

        [JsonPropertyName("framing_anchor_offset")]
        public AnchorOffset2D FramingAnchorOffset { get; init; } = new();
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed class AnchorOffset2D
    {
        [JsonPropertyName("x")]
        public float X { get; init; }

        [JsonPropertyName("y")]
        public float Y { get; init; }
    }

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed class ShipAiBaseStats
    {
        [JsonPropertyName("str")] public int Str { get; init; }
        [JsonPropertyName("dex")] public int Dex { get; init; }
        [JsonPropertyName("con")] public int Con { get; init; }
        [JsonPropertyName("int")] public int Int { get; init; }
        [JsonPropertyName("wis")] public int Wis { get; init; }
        [JsonPropertyName("cha")] public int Cha { get; init; }
        [JsonPropertyName("presence")] public int Presence { get; init; }
        [JsonPropertyName("luck")] public int Luck { get; init; }
        [JsonPropertyName("bravery")] public int Bravery { get; init; }
        [JsonPropertyName("faith")] public int Faith { get; init; }
    }

    /// <summary>
    /// Lightweight adapter record matching FrioFusionSeed / CreativeSeedDescriptor contracts.
    /// </summary>
    public sealed record CreativeSeedDescriptor(
        uint SeedId,
        string NamespaceTag,
        string PrimaryHex,
        IReadOnlyList<string> PaletteLock);

    /// <summary>
    /// Lightweight adapter record matching ZoneVisualContext / PixelPaletteForge contracts.
    /// </summary>
    public sealed record ZoneVisualContext(
        string Codename,
        string ShaderId,
        string WireframeHex,
        string AccentHex,
        IReadOnlyList<string> Palette5);

    internal sealed class ShipAiOriginTagConverter : JsonConverter<ShipAiOriginTag>
    {
        public override ShipAiOriginTag Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            string? value = reader.GetString();
            return value switch
            {
                "core" => ShipAiOriginTag.Core,
                "contest_winner" => ShipAiOriginTag.ContestWinner,
                "founding_agent" => ShipAiOriginTag.FoundingAgent,
                _ => throw new JsonException($"Invalid origin_tag '{value}'. Expected 'core', 'contest_winner', or 'founding_agent'.")
            };
        }

        public override void Write(Utf8JsonWriter writer, ShipAiOriginTag value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value switch
            {
                ShipAiOriginTag.Core => "core",
                ShipAiOriginTag.ContestWinner => "contest_winner",
                ShipAiOriginTag.FoundingAgent => "founding_agent",
                _ => throw new JsonException($"Unsupported origin_tag '{value}'.")
            });
    }

    internal sealed class PrimitiveGeometryTypeConverter : JsonConverter<PrimitiveGeometryType>
    {
        public override PrimitiveGeometryType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            string? value = reader.GetString();
            return value switch
            {
                "cube" => PrimitiveGeometryType.Cube,
                "capsule" => PrimitiveGeometryType.Capsule,
                "tetrahedron" => PrimitiveGeometryType.Tetrahedron,
                "octahedron" => PrimitiveGeometryType.Octahedron,
                "dodecahedron" => PrimitiveGeometryType.Dodecahedron,
                _ => throw new JsonException($"Invalid geometry_type '{value}'.")
            };
        }

        public override void Write(Utf8JsonWriter writer, PrimitiveGeometryType value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value switch
            {
                PrimitiveGeometryType.Cube => "cube",
                PrimitiveGeometryType.Capsule => "capsule",
                PrimitiveGeometryType.Tetrahedron => "tetrahedron",
                PrimitiveGeometryType.Octahedron => "octahedron",
                PrimitiveGeometryType.Dodecahedron => "dodecahedron",
                _ => throw new JsonException($"Unsupported geometry_type '{value}'.")
            });
    }
}