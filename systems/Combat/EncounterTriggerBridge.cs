using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;

namespace CelestialHearts.Combat
{
    /// <summary>
    /// Overworld-to-Combat orchestrator for Celestial Hearts.
    /// Demonstrates two encounter entry flows:
    ///   1. Step-based random encounters (AccumulateSteps -> biome encounter table).
    ///   2. Roaming monster NPC triggers (TriggerNpcEncounter -> tracks Node3D for post-victory despawn).
    /// Both flows pack overworld EntityStats/rosters into an EncounterRequest and process EncounterResult
    /// via CtbEncounterPrototype.OnEncounterFinished.
    /// </summary>
    public partial class EncounterTriggerBridge : Node
    {
        // ==========================================
        // 1. EXPORTED REFERENCES & TUNING
        // ==========================================

        [Export] public NodePath BattleSystemPath { get; set; } = new();

        /// <summary>Danger threshold required to trigger a step-based random encounter.</summary>
        [Export] public float EncounterStepThreshold { get; set; } = 100.0f;

        // ==========================================
        // 2. INTERNAL RUNTIME STATE
        // ==========================================

        private CtbEncounterPrototype _battleSystem = null!;

        // Accumulates movement distance * biome danger multiplier until EncounterStepThreshold is reached
        private float _currentStepDanger = 0f;

        // Prevents double-triggering encounters while a transition or battle is already running
        private bool _encounterInProgress = false;

        // Maps active NPC EncounterIds to their overworld Node3D so victorious battles can QueueFree() them
        private readonly Dictionary<string, Node3D> _activeNpcTargets = new();

        // ==========================================
        // 3. OVERWORLD INTEGRATION HOOKS (DELEGATES)
        // ==========================================
        // Wire these from Game.cs or your Party/EntityManager so EncounterTriggerBridge stays decoupled
        // from specific scene-tree paths.

        /// <summary>
        /// Supplies the active party roster converted from your overworld GameEntity / EntityStats blocks.
        /// Expected tuple: (EntityId, DisplayName, SpeedStat, CurrentHp, ActiveTags).
        /// </summary>
        public Func<List<(string Id, string DisplayName, int Speed, int CurrentHp, IEnumerable<string> Tags)>>? FetchPartyFromEntityStats;

        /// <summary>Supplies the party's currently unlocked/equipped unified SkillData list.</summary>
        public Func<List<SkillData>>? FetchEquippedPartySkills;

        /// <summary>
        /// Calls your Monster/Entity Factory to build EnemyData definitions (including 3D body zones)
        /// for a given biome table ID (e.g., "ruins_tier_1") or specific NPC archetype ID (e.g., "iron_sentinel").
        /// </summary>
        public Func<string, List<CtbEncounterPrototype.EnemyData>>? CreateEnemiesFromFactory;

        /// <summary>Supplies current world/knowledge flags (e.g., "HAS_SPIRIT_LENS", "STUDIED_CONSTRUCTS").</summary>
        public Func<HashSet<string>>? FetchActiveWorldFlags;

        /// <summary>Persists surviving HP from EncounterResult back onto your overworld GameEntity.EntityStats.</summary>
        public Action<string, int>? ApplyRemainingHpToEntityStats;

        /// <summary>Forwards emitted magic reaction tags (e.g., "reaction_tempest") into AetherWeave & Tracery.</summary>
        public Action<HashSet<string>>? RecordTagsInAetherWeave;

        /// <summary>Handles party wipe consequences (e.g., respawn at last shrine, gold penalty, or game over screen).</summary>
        public Action<string>? HandlePartyDefeat;

        // ==========================================
        // 4. LIFECYCLE & SIGNAL SUBSCRIPTION
        // ==========================================

        public override void _Ready()
        {
            if (BattleSystemPath.IsEmpty)
            {
                GD.PushWarning("[EncounterTriggerBridge] BattleSystemPath is not assigned in Inspector.");
                return;
            }

            _battleSystem = GetNode<CtbEncounterPrototype>(BattleSystemPath);

            // Subscribe once to receive EncounterResult whenever ExitBattle() runs
            _battleSystem.OnEncounterFinished += OnEncounterFinished;
        }

        public override void _ExitTree()
        {
            if (_battleSystem != null)
            {
                _battleSystem.OnEncounterFinished -= OnEncounterFinished;
            }
        }

        // ==========================================
        // 5. FLOW A: STEP-BASED RANDOM ENCOUNTERS
        // ==========================================

        /// <summary>
        /// Call from Player movement (_PhysicsProcess) whenever the player moves across a dangerous terrain cell.
        /// Example: _bridge.AccumulateSteps(velocity.Length() * (float)delta, currentTileDangerRate, "sunken_ruins");
        /// </summary>
        public void AccumulateSteps(float distanceMoved, float biomeDangerMultiplier, string biomeEncounterTableId)
        {
            if (_encounterInProgress || _battleSystem == null || CreateEnemiesFromFactory == null)
                return;

            if (distanceMoved <= 0f || biomeDangerMultiplier <= 0f)
                return;

            _currentStepDanger += distanceMoved * biomeDangerMultiplier;

            if (_currentStepDanger >= EncounterStepThreshold)
            {
                // Reset step meter and roll a random enemy group from the factory
                _currentStepDanger = 0f;

                var enemies = CreateEnemiesFromFactory(biomeEncounterTableId);
                string encounterId = $"random_{biomeEncounterTableId}_{Time.GetTicksMsec()}";

                BuildAndLaunchRequest(encounterId, enemies, isAmbush: false);
            }
        }

        // ==========================================
        // 6. FLOW B: ROAMING MONSTER NPC ENCOUNTERS
        // ==========================================

        /// <summary>
        /// Call when the player interacts with or enters the Area3D hitbox of a roaming Monster NPC.
        /// Registers the NPC node so it is automatically removed from the overworld if the player wins.
        /// </summary>
        /// <param name="monsterNpcNode">The overworld Node3D representing the monster entity.</param>
        /// <param name="enemyArchetypeId">Factory key used to generate EnemyData and 3D body zones.</param>
        /// <param name="isAmbush">True if the monster struck the player from behind (delays party opening turn).</param>
        public void TriggerNpcEncounter(Node3D monsterNpcNode, string enemyArchetypeId, bool isAmbush = false)
        {
            if (_encounterInProgress || _battleSystem == null || CreateEnemiesFromFactory == null)
                return;

            if (!IsInstanceValid(monsterNpcNode))
                return;

            // Create a deterministic ID tied to this specific NPC instance
            string encounterId = $"npc_{monsterNpcNode.GetInstanceId()}";
            _activeNpcTargets[encounterId] = monsterNpcNode;

            var enemies = CreateEnemiesFromFactory(enemyArchetypeId);
            BuildAndLaunchRequest(encounterId, enemies, isAmbush);
        }

        // ==========================================
        // 7. REQUEST BUILDER & RESULT PROCESSOR
        // ==========================================

        /// <summary>
        /// Assembles party EntityStats, unified SkillData, world flags, and EnemyData into an EncounterRequest
        /// and hands control over to CtbEncounterPrototype.StartEncounter().
        /// </summary>
        private void BuildAndLaunchRequest(
            string encounterId,
            List<CtbEncounterPrototype.EnemyData> enemies,
            bool isAmbush)
        {
            if (enemies == null || enemies.Count == 0)
            {
                GD.PushWarning($"[EncounterTriggerBridge] Factory returned 0 enemies for '{encounterId}'. Aborting.");
                _activeNpcTargets.Remove(encounterId);
                return;
            }

            // Convert overworld EntityStats snapshots into CTB Combatant instances
            var partyCombatants = new List<CtbEncounterPrototype.Combatant>();
            if (FetchPartyFromEntityStats != null)
            {
                foreach (var member in FetchPartyFromEntityStats())
                {
                    // Skip incapacitated members with 0 HP so they don't enter battle already dead
                    if (member.CurrentHp <= 0) continue;

                    partyCombatants.Add(new CtbEncounterPrototype.Combatant(
                        id: member.Id,
                        name: member.DisplayName,
                        team: "party",
                        speed: member.Speed,
                        hp: member.CurrentHp,
                        tags: member.Tags
                    ));
                }
            }

            var request = new EncounterRequest
            {
                EncounterId = encounterId,
                IsAmbush = isAmbush,
                Party = partyCombatants,
                PartySkills = FetchEquippedPartySkills?.Invoke() ?? new List<SkillData>(),
                Enemies = enemies,
                WorldFlags = FetchActiveWorldFlags?.Invoke() ?? new HashSet<string>()
            };

            _encounterInProgress = true;
            _battleSystem.StartEncounter(request);
        }

        /// <summary>
        /// Processes the EncounterResult emitted by CtbEncounterPrototype.ExitBattle().
        /// Syncs surviving party HP, cleans up defeated roaming monster NPCs, records narrative tags,
        /// and triggers defeat handling if the party was wiped.
        /// </summary>
        public void OnEncounterFinished(EncounterResult result)
        {
            _encounterInProgress = false;

            // 1. Persist surviving party HP back onto overworld EntityStats
            if (ApplyRemainingHpToEntityStats != null)
            {
                foreach (var kvp in result.RemainingPartyHp)
                {
                    ApplyRemainingHpToEntityStats(kvp.Key, kvp.Value);
                }
            }

            // 2. Forward all triggered ElementalReactionSystem tags to AetherWeave / Tracery
            if (result.EmittedNarrativeTags.Count > 0)
            {
                RecordTagsInAetherWeave?.Invoke(result.EmittedNarrativeTags);
            }

            // 3. Resolve NPC cleanup & Victory/Defeat branching
            if (_activeNpcTargets.TryGetValue(result.EncounterId, out var npcNode))
            {
                _activeNpcTargets.Remove(result.EncounterId);

                if (result.Victory && IsInstanceValid(npcNode))
                {
                    // Defeated roaming monster is removed from the overworld scene
                    npcNode.QueueFree();
                }
            }

            if (!result.Victory)
            {
                // Reset step danger so the player isn't immediately ambushed again upon respawning
                _currentStepDanger = 0f;
                HandlePartyDefeat?.Invoke(result.EncounterId);
            }
        }
    }
}
