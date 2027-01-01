using Godot;
using System.Collections.Generic;
using CelestialHearts2.Systems.SpitefulCartography;

namespace CelestialHearts.Combat
{
    /// <summary>
    /// Object pool for OverworldMonsterNpc instances.
    /// Eliminates Instantiate()/QueueFree() churn and GC spikes during chunk streaming
    /// and dungeon room transitions.
    /// </summary>
    public partial class MonsterNpcPool : Node
    {
        [Export] public PackedScene? MonsterNpcScene { get; set; }
        [Export] public int InitialPoolSize { get; set; } = 16;

        private readonly Stack<OverworldMonsterNpc> _inactive = new();
        private readonly HashSet<OverworldMonsterNpc> _active = new();
        public int ActiveCount => _active.Count;
        public IReadOnlyCollection<OverworldMonsterNpc> ActiveNpcs => _active;
        // Dual-evolution cache: one duplicated PainterAdeptRydia biome material per (archetypeId, zoneSeed).
        private readonly Dictionary<(string ArchetypeId, int ZoneSeed), ShaderMaterial> _evolutionMaterials = new();

        /// <summary>
        /// Returns a cached duplicated PainterAdeptRydia biome ShaderMaterial keyed by (archetypeId, zoneSeed).
        /// </summary>
        public ShaderMaterial GetOrCreateEvolutionMaterial(string archetypeId, ZoneVisualContext zoneCtx)
        {
            var key = (archetypeId ?? string.Empty, zoneCtx.Seed);
            if (_evolutionMaterials.TryGetValue(key, out var cached) && IsInstanceValid(cached))
                return cached;

            var baseMat = PainterAdeptRydia.CreateBiomeMaterial(zoneCtx);
            var mat = (ShaderMaterial)baseMat.Duplicate();
            _evolutionMaterials[key] = mat;
            return mat;
        }

        public override void _Ready()
        {
            Prewarm(InitialPoolSize);
        }

        /// <summary>
        /// Pre-instantiates a batch of disabled OverworldMonsterNpc nodes during load time.
        /// </summary>
        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var npc = CreateNewInstance();
                ParkNode(npc);
                _inactive.Push(npc);
            }
        }

        /// <summary>
        /// Retrieves a clean, active OverworldMonsterNpc positioned at worldPos and bound to the bridge.
        /// </summary>
        public OverworldMonsterNpc Acquire(
            EncounterTriggerBridge bridge,
            Vector3 worldPos,
            string archetypeId,
            string dungeonInstanceId = "",
            string roomId = "",
            string persistentSpawnKey = "",
            OverworldMonsterNpc.AiBehaviorMode behavior = OverworldMonsterNpc.AiBehaviorMode.Wander)
        {
            OverworldMonsterNpc npc = _inactive.Count > 0 ? _inactive.Pop() : CreateNewInstance();
            _active.Add(npc);

            npc.GlobalPosition = worldPos;
            npc.Rotation = Vector3.Zero;
            npc.Velocity = Vector3.Zero;
            npc.BehaviorMode = behavior;
            npc.CollisionLayer = 1;
            npc.CollisionMask = 1;
            npc.Visible = true;
            npc.ProcessMode = ProcessModeEnum.Inherit;

            npc.InitializeSpawn(bridge, archetypeId, dungeonInstanceId, roomId, persistentSpawnKey);
            npc.GroundToY(worldPos.Y);
            npc.SetRoomActive(true);
            npc.ResetAfterRetreat(0.05f); // Ensure encounter lock is cleared

            return npc;
        }

        /// <summary>
        /// Returns an OverworldMonsterNpc to the pool (called on battle victory or chunk unload).
        /// </summary>
        public void Release(OverworldMonsterNpc npc)
        {
            if (npc == null || !IsInstanceValid(npc)) return;

            _active.Remove(npc);
            if (!_inactive.Contains(npc))
            {
                ParkNode(npc);
                _inactive.Push(npc);
            }
        }

        /// <summary>
        /// Releases all active NPCs belonging to a specific unloaded chunk or dungeon instance.
        /// </summary>
        /// <summary>Recycles every active roaming NPC back into the pool (e.g., on zone transition).</summary>
        public void ReleaseAll()
        {
            var toRelease = new List<OverworldMonsterNpc>(_active);
            foreach (var npc in toRelease)
                Release(npc);
        }

        public void ReleaseAllForDungeon(string dungeonInstanceId)
        {
            var toRelease = new List<OverworldMonsterNpc>();
            foreach (var npc in _active)
            {
                if (npc.DungeonInstanceId == dungeonInstanceId)
                    toRelease.Add(npc);
            }

            foreach (var npc in toRelease)
            {
                Release(npc);
            }
        }

        private void ParkNode(OverworldMonsterNpc npc)
        {
            npc.SetRoomActive(false);
            npc.Velocity = Vector3.Zero;
            npc.CollisionLayer = 0;
            npc.CollisionMask = 0;
            npc.Visible = false;
            npc.ProcessMode = ProcessModeEnum.Disabled;
            npc.GlobalPosition = new Vector3(0f, -500f, 0f);
        }

        private OverworldMonsterNpc CreateNewInstance()
        {
            OverworldMonsterNpc npc;
            if (MonsterNpcScene != null)
            {
                npc = MonsterNpcScene.Instantiate<OverworldMonsterNpc>();
            }
            else
            {
                // Fallback procedural capsule body: BOTH collider and mesh bottom-anchored at local Y = 0.
                npc = new OverworldMonsterNpc();
                var col = new CollisionShape3D
                {
                    Shape = new CapsuleShape3D { Radius = 0.45f, Height = 1.6f },
                    Position = new Vector3(0f, 0.8f, 0f)
                };
                var mesh = new MeshInstance3D
                {
                    Mesh = new CapsuleMesh { Radius = 0.45f, Height = 1.6f },
                    Position = new Vector3(0f, 0.8f, 0f),
                    MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.25f, 0.35f) }
                };
                npc.AddChild(col);
                npc.AddChild(mesh);
            }

            AddChild(npc);
            return npc;
        }
    }
}
