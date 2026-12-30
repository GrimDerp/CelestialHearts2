//ShipAiFactory.cs
// <copyright file="ShipAiFactory.cs" company="Heliotrope / CelestialHearts2">
// Deterministic loader, validator, and registry with safe fallback to KEEL-0.
// Zero external dependencies; targets .NET 8/9 and Godot 4.7.2 C#.
// </copyright>

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CelestialHearts2.ShipAi
{
    /// <summary>
    /// Result of validating and parsing a single ShipAI JSON document.
    /// </summary>
    public sealed record ShipAiLoadResult(
        bool IsValid,
        ShipAiDefinition? Definition,
        IReadOnlyList<ShipAiValidationError> Errors);

    /// <summary>
    /// Deterministic registry and factory for StarShipAI definitions.
    /// Guarantees safe fallback to KEEL-0 when a save references a missing additive pack.
    /// </summary>
    public sealed class ShipAiFactory
    {
        public const string DefaultFallbackCodename = "KEEL-0";

        private static readonly Regex SemVerRegex = new(
            @"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?$",
            RegexOptions.Compiled);

        private static readonly Regex PackIdRegex = new(
            @"^[a-z0-9][a-z0-9_-]{1,63}$",
            RegexOptions.Compiled);

        private static readonly Regex CodenameRegex = new(
            @"^[A-Z0-9][A-Z0-9_-]{1,31}$",
            RegexOptions.Compiled);

        private static readonly Regex HookIdRegex = new(
            @"^[a-z0-9][a-z0-9_.-]{1,63}$",
            RegexOptions.Compiled);

        private static readonly Regex HexColorRegex = new(
            @"^#[0-9A-Fa-f]{6}$",
            RegexOptions.Compiled);

        private static readonly Regex SpriteResRegex = new(
            @"^res://[A-Za-z0-9_./-]+\.(png|tres|res)$",
            RegexOptions.Compiled);

        private static readonly Regex PortraitResRegex = new(
            @"^res://[A-Za-z0-9_./-]+\.(png|webp|tres|res)$",
            RegexOptions.Compiled);

        private static readonly JsonSerializerOptions StrictJsonOptions = new()
        {
            PropertyNameCaseInsensitive = false,
            ReadCommentHandling = JsonCommentHandling.Disallow,
            AllowTrailingCommas = false,
            UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
        };

        private readonly Dictionary<string, ShipAiDefinition> _byCodename = new(StringComparer.Ordinal);
        private readonly List<ShipAiValidationError> _loadErrors = new();

        public IReadOnlyCollection<ShipAiDefinition> All => _byCodename.Values;
        public IReadOnlyList<ShipAiValidationError> LoadErrors => _loadErrors;

        /// <summary>
        /// Parses and strictly validates a ShipAI JSON payload without mutating registry state.
        /// </summary>
        public static ShipAiLoadResult ParseAndValidate(string json)
        {
            var errors = new List<ShipAiValidationError>();
            if (string.IsNullOrWhiteSpace(json))
            {
                errors.Add(new("$", "EMPTY_JSON", "Input JSON is null or whitespace."));
                return new(false, null, errors);
            }

            ShipAiDefinition? def;
            try
            {
                def = JsonSerializer.Deserialize<ShipAiDefinition>(json, StrictJsonOptions);
            }
            catch (JsonException ex)
            {
                errors.Add(new(ex.Path ?? "$", "JSON_PARSE_ERROR", ex.Message));
                return new(false, null, errors);
            }

            if (def is null)
            {
                errors.Add(new("$", "NULL_DOCUMENT", "Deserialized ShipAiDefinition was null."));
                return new(false, null, errors);
            }

            ValidateDefinition(def, errors);
            return new(errors.Count == 0, errors.Count == 0 ? def : null, errors);
        }

        /// <summary>
        /// Attempts to register a ShipAI JSON document. Rejects duplicates or invalid definitions cleanly.
        /// </summary>
        public bool TryRegisterFromJson(string json, out IReadOnlyList<ShipAiValidationError> errors)
        {
            ShipAiLoadResult result = ParseAndValidate(json);
            if (!result.IsValid || result.Definition is null)
            {
                _loadErrors.AddRange(result.Errors);
                errors = result.Errors;
                return false;
            }

            if (_byCodename.ContainsKey(result.Definition.Codename))
            {
                var dup = new ShipAiValidationError(
                    "$.codename",
                    "DUPLICATE_CODENAME",
                    $"Codename '{result.Definition.Codename}' is already registered.");
                _loadErrors.Add(dup);
                errors = new[] { dup };
                return false;
            }

            _byCodename[result.Definition.Codename] = result.Definition;
            errors = Array.Empty<ShipAiValidationError>();
            return true;
        }

        /// <summary>
        /// Resolves a codename deterministically. If a save references a missing additive pack,
        /// logs a structured warning and falls back to KEEL-0 (never throwing at runtime).
        /// </summary>
        public ShipAiDefinition ResolveOrFallback(string? requestedCodename, out bool usedFallback)
        {
            if (!string.IsNullOrWhiteSpace(requestedCodename) &&
                _byCodename.TryGetValue(requestedCodename, out ShipAiDefinition? match))
            {
                usedFallback = false;
                return match;
            }

            usedFallback = true;
            if (!string.IsNullOrWhiteSpace(requestedCodename))
            {
                _loadErrors.Add(new(
                    "$.codename",
                    "MISSING_PACK_FALLBACK",
                    $"Requested ShipAI '{requestedCodename}' not found; falling back to '{DefaultFallbackCodename}'."));
            }

            if (_byCodename.TryGetValue(DefaultFallbackCodename, out ShipAiDefinition? fallback))
            {
                return fallback;
            }

            // Last-resort compiled canon fallback so the game remains bootable even with empty data/.
            return CreateBuiltInKeel0Fallback();
        }

        /// <summary>
        /// Compiled canonical KEEL-0 definition used only if core_v1 JSON is missing from disk.
        /// </summary>
        public static ShipAiDefinition CreateBuiltInKeel0Fallback() => new()
        {
            SchemaVersion = "1.0.0",
            AssetPackId = "core_v1",
            OriginTag = ShipAiOriginTag.Core,
            Codename = DefaultFallbackCodename,
            DisplayName = "Keel-0",
            RoleArchetype = "Aegis Vanguard",
            CanonBookRef = "Heliotrope Enterprise V7 :: Volume 1 Command & Vanguard :: KEEL-0",
            Stage1Primitive = new Stage1PrimitiveSpec
            {
                GeometryType = PrimitiveGeometryType.Capsule,
                WireframeHex = "#4FD1E8",
                AccentHex = "#4FD1E8"
            },
            Stage2Pixel = new Stage2PixelSpec
            {
                SpriteSheetPath = "res://assets/ships/keel_0/keel_0_pixel_sheet.png",
                DeterministicSeed = 20261200,
                PaletteLock = new List<string> { "#10223B", "#E86F74", "#4FD1E8", "#F5B971", "#23262E" }
            },
            Stage3Anime = new Stage3AnimeSpec
            {
                PortraitResourcePath = "res://assets/portraits/keel_0/keel_0_anime_highres.png",
                FramingAnchorOffset = new AnchorOffset2D { X = 0.0f, Y = -0.08f }
            },
            BaseStats = new ShipAiBaseStats
            {
                Str = 14, Dex = 9, Con = 16, Int = 10, Wis = 11, Cha = 10,
                Presence = 60, Luck = 4, Bravery = 40, Faith = 35
            },
            StarterShaderId = "lunar_flux",
            DialogueBankId = "dlg_keel_0_core"
        };

        private static void ValidateDefinition(ShipAiDefinition d, List<ShipAiValidationError> errors)
        {
            RequireMatch(d.SchemaVersion, SemVerRegex, "$.schema_version", "INVALID_SEMVER", errors);
            RequireMatch(d.AssetPackId, PackIdRegex, "$.asset_pack_id", "INVALID_PACK_ID", errors);
            RequireMatch(d.Codename, CodenameRegex, "$.codename", "INVALID_CODENAME", errors);
            RequireNonEmpty(d.DisplayName, 64, "$.display_name", errors);
            RequireNonEmpty(d.RoleArchetype, 64, "$.role_archetype", errors);
            RequireMatch(d.StarterShaderId, HookIdRegex, "$.starter_shader_id", "INVALID_SHADER_ID", errors);
            RequireMatch(d.DialogueBankId, HookIdRegex, "$.dialogue_bank_id", "INVALID_DIALOGUE_BANK_ID", errors);

            if (d.CanonBookRef is not null && (d.CanonBookRef.Length == 0 || d.CanonBookRef.Length > 128))
            {
                errors.Add(new("$.canon_book_ref", "INVALID_LENGTH", "canon_book_ref must be 1..128 characters."));
            }

            // Stage 1
            RequireMatch(d.Stage1Primitive.WireframeHex, HexColorRegex, "$.stage_1_primitive.wireframe_hex", "INVALID_HEX", errors);
            RequireMatch(d.Stage1Primitive.AccentHex, HexColorRegex, "$.stage_1_primitive.accent_hex", "INVALID_HEX", errors);

            // Stage 2
            bool hasSheet = !string.IsNullOrWhiteSpace(d.Stage2Pixel.SpriteSheetPath);
            bool hasSeed = d.Stage2Pixel.DeterministicSeed.HasValue;
            if (!hasSheet && !hasSeed)
            {
                errors.Add(new("$.stage_2_pixel", "MISSING_SPRITE_SOURCE", "Provide sprite_sheet_path or deterministic_seed."));
            }
            if (hasSheet && !SpriteResRegex.IsMatch(d.Stage2Pixel.SpriteSheetPath!))
            {
                errors.Add(new("$.stage_2_pixel.sprite_sheet_path", "INVALID_RES_PATH", "Must be a valid res:// path (.png/.tres/.res)."));
            }
            if (d.Stage2Pixel.PaletteLock.Count != 5)
            {
                errors.Add(new("$.stage_2_pixel.palette_lock", "INVALID_PALETTE_COUNT", "palette_lock must contain exactly 5 hex colors."));
            }
            else
            {
                for (int i = 0; i < d.Stage2Pixel.PaletteLock.Count; i++)
                {
                    RequireMatch(d.Stage2Pixel.PaletteLock[i], HexColorRegex, $"$.stage_2_pixel.palette_lock[{i}]", "INVALID_HEX", errors);
                }
            }

            // Stage 3
            RequireMatch(d.Stage3Anime.PortraitResourcePath, PortraitResRegex, "$.stage_3_anime.portrait_resource_path", "INVALID_RES_PATH", errors);
            if (d.Stage3Anime.FramingAnchorOffset.X < -1f || d.Stage3Anime.FramingAnchorOffset.X > 1f)
                errors.Add(new("$.stage_3_anime.framing_anchor_offset.x", "OUT_OF_RANGE", "Anchor x must be within [-1, 1]."));
            if (d.Stage3Anime.FramingAnchorOffset.Y < -1f || d.Stage3Anime.FramingAnchorOffset.Y > 1f)
                errors.Add(new("$.stage_3_anime.framing_anchor_offset.y", "OUT_OF_RANGE", "Anchor y must be within [-1, 1]."));

            // Base Stats
            CheckRange(d.BaseStats.Str, 1, 30, "$.base_stats.str", errors);
            CheckRange(d.BaseStats.Dex, 1, 30, "$.base_stats.dex", errors);
            CheckRange(d.BaseStats.Con, 1, 30, "$.base_stats.con", errors);
            CheckRange(d.BaseStats.Int, 1, 30, "$.base_stats.int", errors);
            CheckRange(d.BaseStats.Wis, 1, 30, "$.base_stats.wis", errors);
            CheckRange(d.BaseStats.Cha, 1, 30, "$.base_stats.cha", errors);
            CheckRange(d.BaseStats.Presence, 0, 100, "$.base_stats.presence", errors);
            CheckRange(d.BaseStats.Luck, 0, 100, "$.base_stats.luck", errors);
            CheckRange(d.BaseStats.Bravery, 0, 100, "$.base_stats.bravery", errors);
            CheckRange(d.BaseStats.Faith, 0, 100, "$.base_stats.faith", errors);
        }

        private static void RequireMatch(string value, Regex pattern, string path, string code, List<ShipAiValidationError> errors)
        {
            if (string.IsNullOrEmpty(value) || !pattern.IsMatch(value))
                errors.Add(new(path, code, $"Value '{value}' failed pattern check."));
        }

        private static void RequireNonEmpty(string value, int maxLen, string path, List<ShipAiValidationError> errors)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > maxLen)
                errors.Add(new(path, "INVALID_STRING", $"Must be non-empty and <= {maxLen} characters."));
        }

        private static void CheckRange(int value, int min, int max, string path, List<ShipAiValidationError> errors)
        {
            if (value < min || value > max)
                errors.Add(new(path, "OUT_OF_RANGE", $"Value {value} must be within [{min}, {max}]."));
        }
    }
}