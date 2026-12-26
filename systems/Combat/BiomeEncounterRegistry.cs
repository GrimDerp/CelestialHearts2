using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CelestialHearts2.Systems.Encounters
{
    public partial class BiomeEncounterRegistry : Node
    {
        [Export(PropertyHint.File, "*.json")]
        public string EncounterDataPath { get; set; } = "res://data/encounters/biomes_and_archetypes.json";

        private readonly Dictionary<string, MonsterArchetypeDef> _archetypes = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<BiomeSpawnEntry>> _biomeTables = new(StringComparer.OrdinalIgnoreCase);
        private readonly RandomNumberGenerator _rng = new();

        public bool IsLoaded { get; private set; }

        public override void _Ready()
        {
            _rng.Randomize();
            LoadRegistry(EncounterDataPath);
        }

        public void LoadRegistry(string resPath)
        {
            if (!FileAccess.FileExists(resPath))
            {
                GD.PushError($"[BiomeEncounterRegistry] File not found: {resPath}");
                return;
            }

            using var file = FileAccess.Open(resPath, FileAccess.ModeFlags.Read);
            if (file == null)
            {
                GD.PushError($"[BiomeEncounterRegistry] Failed to open {resPath}: {FileAccess.GetOpenError()}");
                return;
            }

            string jsonText = file.GetAsText();
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };

            try
            {
                var root = JsonSerializer.Deserialize<EncounterDatabaseDto>(jsonText, options);
                if (root == null)
                {
                    GD.PushError("[BiomeEncounterRegistry] Deserialized root was null.");
                    return;
                }

                _archetypes.Clear();
                _biomeTables.Clear();

                if (root.Archetypes != null)
                {
                    foreach (var arch in root.Archetypes)
                    {
                        if (!string.IsNullOrWhiteSpace(arch.Id))
                        {
                            _archetypes[arch.Id] = arch;
                        }
                    }
                }

                if (root.BiomeTables != null)
                {
                    foreach (var kvp in root.BiomeTables)
                    {
                        _biomeTables[kvp.Key] = kvp.Value ?? new List<BiomeSpawnEntry>();
                    }
                }

                IsLoaded = true;
                GD.Print($"[BiomeEncounterRegistry] Loaded {_archetypes.Count} archetypes and {_biomeTables.Count} biome tables.");
            }
            catch (Exception ex)
            {
                GD.PushError($"[BiomeEncounterRegistry] JSON parse error: {ex.Message}");
            }
        }

        public bool TryGetArchetype(string archetypeId, out MonsterArchetypeDef archetype)
        {
            return _archetypes.TryGetValue(archetypeId, out archetype);
        }

        /// <summary>
        /// Rolls a single weighted spawn entry from a biome or dungeon tag and returns
        /// the rolled archetype definitions (duplicated by rolled count).
        /// </summary>
        public List<MonsterArchetypeDef> RollEncounterGroup(string biomeId)
        {
            var result = new List<MonsterArchetypeDef>();

            if (!_biomeTables.TryGetValue(biomeId, out var entries) || entries.Count == 0)
            {
                GD.PushWarning($"[BiomeEncounterRegistry] No biome table found for '{biomeId}'.");
                return result;
            }

            int totalWeight = 0;
            foreach (var entry in entries)
            {
                if (entry.Weight > 0)
                    totalWeight += entry.Weight;
            }

            if (totalWeight <= 0)
                return result;

            int roll = _rng.RandiRange(1, totalWeight);
            int cumulative = 0;
            BiomeSpawnEntry selected = null;

            foreach (var entry in entries)
            {
                if (entry.Weight <= 0) continue;
                cumulative += entry.Weight;
                if (roll <= cumulative)
                {
                    selected = entry;
                    break;
                }
            }

            if (selected == null)
                return result;

            if (!_archetypes.TryGetValue(selected.ArchetypeId, out var archetype))
            {
                GD.PushWarning($"[BiomeEncounterRegistry] Missing archetype '{selected.ArchetypeId}' referenced in biome '{biomeId}'.");
                return result;
            }

            int min = Mathf.Max(1, selected.MinCount);
            int max = Mathf.Max(min, selected.MaxCount);
            int count = _rng.RandiRange(min, max);

            for (int i = 0; i < count; i++)
            {
                result.Add(archetype);
            }

            return result;
        }

        /// <summary>
        /// Convenience helper that rolls a biome group and feeds it directly to MonsterFactory.
        /// </summary>
        public List<TMonster> SpawnRolledEncounter<TMonster>(
            string biomeId,
            Func<MonsterArchetypeDef, int, TMonster> factoryBuilder)
        {
            var defs = RollEncounterGroup(biomeId);
            var spawned = new List<TMonster>(defs.Count);

            for (int i = 0; i < defs.Count; i++)
            {
                spawned.Add(factoryBuilder(defs[i], i));
            }

            return spawned;
        }
    }

    #region JSON DTOs

    public sealed class EncounterDatabaseDto
    {
        [JsonPropertyName("archetypes")]
        public List<MonsterArchetypeDef> Archetypes { get; set; } = new();

        [JsonPropertyName("biome_tables")]
        public Dictionary<string, List<BiomeSpawnEntry>> BiomeTables { get; set; } = new();
    }

    public sealed class MonsterArchetypeDef
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("speed")]
        public int Speed { get; set; } = 10;

        [JsonPropertyName("hp")]
        public int Hp { get; set; } = 100;

        [JsonPropertyName("active_tags")]
        public List<string> ActiveTags { get; set; } = new();

        [JsonPropertyName("zones")]
        public List<MonsterZoneDef> Zones { get; set; } = new();
    }

    public sealed class MonsterZoneDef
    {
        [JsonPropertyName("zone_id")]
        public string ZoneId { get; set; } = string.Empty;

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("mesh_type")]
        public string MeshType { get; set; } = "cube";

        [JsonPropertyName("offset")]
        public float[] Offset { get; set; } = new float[] { 0f, 1f, 0f };

        [JsonPropertyName("scale")]
        public float[] Scale { get; set; } = new float[] { 1f, 1f, 1f };

        [JsonPropertyName("color_rgb")]
        public int[] ColorRgb { get; set; } = new int[] { 255, 255, 255 };

        [JsonPropertyName("base_hit")]
        public int BaseHit { get; set; } = 80;

        [JsonPropertyName("dmg_mult")]
        public float DmgMult { get; set; } = 1.0f;

        [JsonPropertyName("zone_hp")]
        public int ZoneHp { get; set; } = 50;

        [JsonPropertyName("zone_tags")]
        public List<string> ZoneTags { get; set; } = new();

        [JsonPropertyName("on_break_tag")]
        public string OnBreakTag { get; set; } = string.Empty;

        [JsonPropertyName("spirit_hint")]
        public string SpiritHint { get; set; } = string.Empty;

        public Vector3 GetOffsetVector() =>
            Offset is { Length: >= 3 } ? new Vector3(Offset[0], Offset[1], Offset[2]) : Vector3.Zero;

        public Vector3 GetScaleVector() =>
            Scale is { Length: >= 3 } ? new Vector3(Scale[0], Scale[1], Scale[2]) : Vector3.One;

        public Color GetGodotColor() =>
            ColorRgb is { Length: >= 3 }
                ? Color.Color8((byte)Mathf.Clamp(ColorRgb[0], 0, 255),
                               (byte)Mathf.Clamp(ColorRgb[1], 0, 255),
                               (byte)Mathf.Clamp(ColorRgb[2], 0, 255))
                : Colors.White;
    }

    public sealed class BiomeSpawnEntry
    {
        [JsonPropertyName("archetype_id")]
        public string ArchetypeId { get; set; } = string.Empty;

        [JsonPropertyName("weight")]
        public int Weight { get; set; } = 10;

        [JsonPropertyName("min_count")]
        public int MinCount { get; set; } = 1;

        [JsonPropertyName("max_count")]
        public int MaxCount { get; set; } = 1;
    }

    #endregion
}
