using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CelestialHearts.Combat
{
    /// <summary>
    /// Data-driven factory for Celestial Hearts enemies and 3D destructible body zones.
    /// Loads archetype blueprints from res://Data/enemies.json (with built-in fallbacks)
    /// and resolves either single archetype IDs (for roaming NPCs) or biome encounter tables
    /// (for step-based random encounters).
    /// </summary>
    public class MonsterFactory
    {
        // ==========================================
        // 1. JSON SCHEMA MODELS
        // ==========================================

        public class EnemyDatabase
        {
            [JsonPropertyName("archetypes")]
            public List<CtbEncounterPrototype.EnemyData> Archetypes { get; set; } = new();

            [JsonPropertyName("biome_tables")]
            public Dictionary<string, List<BiomeSpawnEntry>> BiomeTables { get; set; } = new();
        }

        public class BiomeSpawnEntry
        {
            [JsonPropertyName("archetype_id")]
            public string ArchetypeId { get; set; } = string.Empty;

            [JsonPropertyName("weight")]
            public int Weight { get; set; } = 10;

            [JsonPropertyName("min_count")]
            public int MinCount { get; set; } = 1;

            [JsonPropertyName("max_count")]
            public int MaxCount { get; set; } = 2;
        }

        // ==========================================
        // 2. CACHED BLUEPRINTS & INITIALIZATION
        // ==========================================

        private readonly Dictionary<string, CtbEncounterPrototype.EnemyData> _archetypes = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<BiomeSpawnEntry>> _biomeTables = new(StringComparer.OrdinalIgnoreCase);

        public int ArchetypeCount => _archetypes.Count;
        public int BiomeTableCount => _biomeTables.Count;
        public IReadOnlyCollection<string> ArchetypeIds => _archetypes.Keys;

        public MonsterFactory(string jsonResPath = "res://data/enemies.json")
        {
            RegisterBuiltInFallbacks();
            LoadFromDisk(jsonResPath);
        }

        /// <summary>
        /// Loads enemy archetypes and biome spawn tables from Godot's res:// filesystem.
        /// Merges over built-in fallbacks so missing JSON files never crash encounter triggers.
        /// </summary>
        public void LoadFromDisk(string resPath)
        {
            if (!FileAccess.FileExists(resPath))
            {
                GD.PushWarning($"[MonsterFactory] {resPath} not found; using built-in enemy archetypes.");
                return;
            }

            using var file = FileAccess.Open(resPath, FileAccess.ModeFlags.Read);
            if (file == null)
            {
                GD.PushError($"[MonsterFactory] Failed to open {resPath}: {FileAccess.GetOpenError()}");
                return;
            }

            var db = JsonSerializer.Deserialize<EnemyDatabase>(file.GetAsText());
            if (db == null) return;

            foreach (var arch in db.Archetypes)
            {
                if (!string.IsNullOrWhiteSpace(arch.Id))
                    _archetypes[arch.Id] = arch;
            }

            foreach (var kvp in db.BiomeTables)
            {
                _biomeTables[kvp.Key] = kvp.Value;
            }

            GD.Print($"[MonsterFactory] Loaded {_archetypes.Count} archetypes and {_biomeTables.Count} biome tables from {resPath}.");
        }

        // ==========================================
        // 3. PUBLIC FACTORY METHODS (FOR BRIDGE)
        // ==========================================

        /// <summary>
        /// Primary entry point wired to EncounterTriggerBridge.CreateEnemiesFromFactory.
        /// Accepts either a biome table key (e.g., "sunken_ruins") OR a direct archetype ID (e.g., "abyssal_lich").
        /// </summary>
        public List<CtbEncounterPrototype.EnemyData> CreateEncounterGroup(string key, int dangerTier = 1)
        {
            // 1. Check if key matches a biome encounter table (used by step-based random encounters)
            if (_biomeTables.TryGetValue(key, out var entries) && entries.Count > 0)
            {
                return RollBiomeEncounter(entries, dangerTier);
            }

            // 2. Otherwise treat key as a specific monster archetype ID (used by roaming NPCs)
            if (_archetypes.TryGetValue(key, out var singleBlueprint))
            {
                return new List<CtbEncounterPrototype.EnemyData>
                {
                    CloneAndScaleEnemy(singleBlueprint, instanceIndex: 0, dangerTier)
                };
            }

            GD.PushWarning($"[MonsterFactory] Unknown biome or archetype '{key}'. Falling back to iron_sentinel.");
            return new List<CtbEncounterPrototype.EnemyData>
            {
                CloneAndScaleEnemy(_archetypes["iron_sentinel"], instanceIndex: 0, dangerTier)
            };
        }

        // ==========================================
        // 4. WEIGHTED ROLLING & DEEP CLONING
        // ==========================================

        private List<CtbEncounterPrototype.EnemyData> RollBiomeEncounter(List<BiomeSpawnEntry> entries, int dangerTier)
        {
            var result = new List<CtbEncounterPrototype.EnemyData>();
            int totalWeight = entries.Sum(e => Mathf.Max(1, e.Weight));
            int roll = GD.RandRange(1, totalWeight);

            BiomeSpawnEntry selected = entries[0];
            int cumulative = 0;
            foreach (var entry in entries)
            {
                cumulative += Mathf.Max(1, entry.Weight);
                if (roll <= cumulative)
                {
                    selected = entry;
                    break;
                }
            }

            if (!_archetypes.TryGetValue(selected.ArchetypeId, out var blueprint))
                return result;

            int count = GD.RandRange(Mathf.Max(1, selected.MinCount), Mathf.Max(1, selected.MaxCount));
            for (int i = 0; i < count; i++)
            {
                result.Add(CloneAndScaleEnemy(blueprint, instanceIndex: i, dangerTier));
            }

            return result;
        }

        /// <summary>
        /// Produces an independent copy of an EnemyData template so runtime modifications
        /// never corrupt the cached archetype definition.
        /// </summary>
        private static CtbEncounterPrototype.EnemyData CloneAndScaleEnemy(
            CtbEncounterPrototype.EnemyData template,
            int instanceIndex,
            int dangerTier)
        {
            float hpScale = 1.0f + (Mathf.Max(1, dangerTier) - 1) * 0.25f;
            string suffix = instanceIndex > 0 ? $" #{instanceIndex + 1}" : string.Empty;

            var clone = new CtbEncounterPrototype.EnemyData
            {
                Id = $"{template.Id}_{instanceIndex}",
                Name = $"{template.Name}{suffix}",
                Speed = template.Speed + (dangerTier - 1),
                Hp = Mathf.RoundToInt(template.Hp * hpScale),
                ActiveTags = new List<string>(template.ActiveTags),
                Zones = new List<CtbEncounterPrototype.ZoneData>()
            };

            foreach (var z in template.Zones)
            {
                clone.Zones.Add(new CtbEncounterPrototype.ZoneData
                {
                    ZoneId = z.ZoneId,
                    Label = z.Label,
                    MeshType = z.MeshType,
                    Offset = (float[])z.Offset.Clone(),
                    Scale = (float[])z.Scale.Clone(),
                    ColorRgb = (int[])z.ColorRgb.Clone(),
                    BaseHit = z.BaseHit,
                    DmgMult = z.DmgMult,
                    ZoneHp = Mathf.RoundToInt(z.ZoneHp * hpScale),
                    ZoneTags = new List<string>(z.ZoneTags),
                    OnBreakTag = z.OnBreakTag,
                    SpiritHint = z.SpiritHint
                });
            }

            return clone;
        }

        // ==========================================
        // 5. BUILT-IN ARCHETYPES (TESTING MAGIC MATRIX)
        // ==========================================

        private void RegisterBuiltInFallbacks()
        {
            // 1. Construct archetype (tests Aqua + Ventus -> Tempest on Conductive Blade)
            _archetypes["iron_sentinel"] = new CtbEncounterPrototype.EnemyData
            {
                Id = "iron_sentinel",
                Name = "Aegis Sentinel",
                Speed = 14,
                Hp = 120,
                ActiveTags = new List<string> { "ARMORED", "LIGHTNING_CONDUCTIVE" },
                Zones = new List<CtbEncounterPrototype.ZoneData>
                {
                    new()
                    {
                        ZoneId = "core_chassis", Label = "CORE CHASSIS", MeshType = "cube",
                        Offset = new[] { 0f, 1.4f, 0f }, Scale = new[] { 1.4f, 1.8f, 0.9f },
                        ColorRgb = new[] { 110, 120, 135 }, BaseHit = 85, DmgMult = 1.0f, ZoneHp = 60,
                        ZoneTags = new List<string> { "HEAVY_PLATE" }, OnBreakTag = "CHASSIS_CRACKED",
                        SpiritHint = "Heavy plating. Melt with Magma or Hellfire."
                    },
                    new()
                    {
                        ZoneId = "optic_head", Label = "OPTIC SENSOR", MeshType = "sphere",
                        Offset = new[] { 0f, 2.7f, 0f }, Scale = new[] { 0.7f, 0.7f, 0.7f },
                        ColorRgb = new[] { 255, 60, 60 }, BaseHit = 45, DmgMult = 2.2f, ZoneHp = 30,
                        ZoneTags = new List<string> { "WEAKPOINT" }, OnBreakTag = "BLINDED",
                        SpiritHint = "High crit! Delays enemy CTB turn on hit."
                    },
                    new()
                    {
                        ZoneId = "arc_blade", Label = "ARC CLEAVER", MeshType = "cube",
                        Offset = new[] { -1.1f, 1.5f, 0.3f }, Scale = new[] { 0.4f, 1.6f, 0.4f },
                        ColorRgb = new[] { 70, 190, 255 }, BaseHit = 60, DmgMult = 0.9f, ZoneHp = 40,
                        ZoneTags = new List<string> { "LIGHTNING_CONDUCTIVE" }, OnBreakTag = "DISARMED",
                        SpiritHint = "Conductive blade. Prime with Aqua then hit with Ventus."
                    }
                }
            };

            // 2. Undead / Abyssal archetype (tests FF Tactics Aether Phoenix Tear inversion!)
            _archetypes["abyssal_lich"] = new CtbEncounterPrototype.EnemyData
            {
                Id = "abyssal_lich",
                Name = "Trench Revenant",
                Speed = 16,
                Hp = 150,
                ActiveTags = new List<string> { "UNDEAD", "ABYSSAL_BOUND" },
                Zones = new List<CtbEncounterPrototype.ZoneData>
                {
                    new()
                    {
                        ZoneId = "ribcage_reliquary", Label = "SOUL RELIQUARY", MeshType = "cube",
                        Offset = new[] { 0f, 1.5f, 0f }, Scale = new[] { 1.1f, 1.6f, 0.8f },
                        ColorRgb = new[] { 65, 45, 95 }, BaseHit = 80, DmgMult = 1.2f, ZoneHp = 55,
                        ZoneTags = new List<string> { "UNDEAD", "PHYLACTERY" }, OnBreakTag = "SOUL_EXPOSED",
                        SpiritHint = "Undead vessel! Aether healing items invert into 2.0x purifying damage."
                    },
                    new()
                    {
                        ZoneId = "abyss_crown", Label = "BRINE CROWN", MeshType = "sphere",
                        Offset = new[] { 0f, 2.6f, 0f }, Scale = new[] { 0.8f, 0.6f, 0.8f },
                        ColorRgb = new[] { 30, 180, 170 }, BaseHit = 55, DmgMult = 1.8f, ZoneHp = 35,
                        ZoneTags = new List<string> { "WEAKPOINT", "UNDEAD" }, OnBreakTag = "SILENCED",
                        SpiritHint = "Channels Abyssal tides. Absorbs Abyssal attacks as healing!"
                    }
                }
            };

            // Default biome tables for immediate testing
            _biomeTables["sunken_ruins"] = new List<BiomeSpawnEntry>
            {
                new() { ArchetypeId = "iron_sentinel", Weight = 60, MinCount = 1, MaxCount = 1 },
                new() { ArchetypeId = "abyssal_lich", Weight = 40, MinCount = 1, MaxCount = 2 }
            };
        }
    }
}
