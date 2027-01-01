using Godot;
using System;
using CelestialHearts2.Systems.Combat;
using CelestialHearts2.Systems.Entities;
using CelestialHearts2.Systems.SpitefulCartography;

namespace CelestialHearts.Combat
{
    /// <summary>
    /// Extensible 3D roaming monster NPC for both open overworld zones and instanced dungeons.
    /// Handles patrol/wander/aggro movement, back-attack ambush detection, dungeon room scoping,
    /// and triggers CtbEncounterPrototype via EncounterTriggerBridge on player contact.
    /// </summary>
    public partial class OverworldMonsterNpc : CharacterBody3D, IBusterTarget, ITargetable
    {
        private GameEntity? _entityIdentity;

        public GameEntity Identity
        {
            get
            {
                if (_entityIdentity == null)
                {
                    string display = string.IsNullOrWhiteSpace(ArchetypeId) ? Name : ArchetypeId.Replace('_', ' ');
                    _entityIdentity = new GameEntity($"npc:{ArchetypeId}:{GetInstanceId()}", display, EntityKind.Npc);
                }
                return _entityIdentity;
            }
        }

        public Node3D WorldNode => this;
        public bool IsFriendly => false;
        public bool IsTargetableActive => _isRoomActive && Visible && !_isEncounterLocked && IsInsideTree();
        public enum AiBehaviorMode
        {
            Guard,      // Stands post until player enters AggroRadius
            Patrol,     // Walks between PatrolOffsets relative to spawn position
            Wander,     // Picks random points within WanderRadius
            Stalk       // Slow constant pursuit once alerted, ignores leash until room exit
        }

        // ==========================================
        // 1. EXPORTED CONFIGURATION (INSPECTOR / FACTORY)
        // ==========================================

        [ExportGroup("Encounter Identity")]
        /// <summary>Archetype key passed to MonsterFactory (e.g., "iron_sentinel", "abyssal_lich").</summary>
        [Export] public string ArchetypeId { get; set; } = "iron_sentinel";

        /// <summary>Optional pack/encounter table ID if this NPC leads a multi-monster group.</summary>
        [Export] public string EncounterGroupOverride { get; set; } = string.Empty;

        [ExportGroup("Dungeon & Instance Scoping")]
        /// <summary>Optional dungeon instance ID (empty when spawned in the open overworld).</summary>
        [Export] public string DungeonInstanceId { get; set; } = string.Empty;

        /// <summary>Optional room ID so dungeon controllers can pause/wake NPCs per room.</summary>
        [Export] public string RoomId { get; set; } = string.Empty;

        /// <summary>If true, victory emits OnDungeonMonsterDefeated so dungeon state persists across reloads.</summary>
        [Export] public bool PersistDefeat { get; set; } = true;

        /// <summary>Optional unique spawn key for saving defeated dungeon monsters or mini-bosses.</summary>
        [Export] public string PersistentSpawnKey { get; set; } = string.Empty;

        [ExportGroup("Movement & AI Detection")]
        [Export] public AiBehaviorMode BehaviorMode { get; set; } = AiBehaviorMode.Wander;
        [Export] public float PatrolSpeed { get; set; } = 2.4f;
        [Export] public float ChaseSpeed { get; set; } = 4.6f;
        [Export] public float AggroRadius { get; set; } = 8.5f;
        [Export] public float LeashRadius { get; set; } = 18.0f;
        [Export] public float WanderRadius { get; set; } = 5.0f;
        [Export] public float ContactTriggerRadius { get; set; } = 1.85f;
        [Export] public Vector3[] PatrolOffsets { get; set; } = Array.Empty<Vector3>();

        [ExportGroup("References")]
        [Export] public NodePath EncounterBridgePath { get; set; } = new();
        [Export] public string PlayerGroupName { get; set; } = "player";

        // ==========================================
        // 2. EVENTS & RUNTIME STATE
        // ==========================================

        /// <summary>
        /// Fired right before battle starts. Allows dungeon managers to lock doors, play roar SFX, or pause room timers.
        /// Args: (OverworldMonsterNpc npc, bool isAmbush)
        /// </summary>
        public event Action<OverworldMonsterNpc, bool>? OnEncounterTriggered;

        private EncounterTriggerBridge? _bridge;
        private Node3D? _playerTarget;
        private Vector3 _spawnOrigin;
        private Vector3 _currentMoveTarget;
        private int _patrolIndex = 0;
        private float _idlePauseTimer = 0f;
        private float _gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();

        private bool _isAggroed = false;
        private bool _isEncounterLocked = false;
        private bool _isRoomActive = true; // Toggled by dungeon room managers to sleep off-screen rooms

        // ==========================================
        // 3. LIFECYCLE & INITIALIZATION
        // ==========================================

        public override void _Ready()
        {
            _spawnOrigin = GlobalPosition;
            _currentMoveTarget = _spawnOrigin;

            if (!EncounterBridgePath.IsEmpty)
            {
                _bridge = GetNodeOrNull<EncounterTriggerBridge>(EncounterBridgePath);
            }

            // Auto-locate player if tagged in the "player" group
            var players = GetTree().GetNodesInGroup(PlayerGroupName);
            if (players.Count > 0 && players[0] is Node3D pNode)
            {
                _playerTarget = pNode;
            }

            if (BehaviorMode == AiBehaviorMode.Wander)
            {
                PickNextWanderPoint();
            }
        }

        /// <summary>
        /// Programmatic initializer for MonsterFactory / DungeonRoomSpawner when instantiating NPCs from code.
        /// </summary>
        public void GroundToY(float terrainY)
        {
            // Capsule collider & mesh are both bottom-anchored at local Y = 0.
            GlobalPosition = new Vector3(GlobalPosition.X, terrainY, GlobalPosition.Z);
            _spawnOrigin = GlobalPosition;
            Velocity = Vector3.Zero;
        }

        public void InitializeSpawn(
            EncounterTriggerBridge bridge,
            string archetypeId,
            string dungeonInstanceId = "",
            string roomId = "",
            string persistentSpawnKey = "")
        {
            _bridge = bridge;
            ArchetypeId = archetypeId;
            DungeonInstanceId = dungeonInstanceId;
            RoomId = roomId;
            PersistentSpawnKey = persistentSpawnKey;
            _spawnOrigin = GlobalPosition;
        }

        /// <summary>
        /// Applies dual-evolution visuals synced with the PainterAdeptRydia biome shader.
        /// Maps dangerTier (0..2+) to evolution_t (0.0..2.0) and sets flux_accent rim emission.
        /// </summary>
        public void ApplyEvolutionVisuals(
            ZoneVisualContext zoneCtx,
            int dangerTier,
            MeshInstance3D? bodyMesh = null,
            string fluxTag = "VoidFlux",
            ShaderMaterial? sharedMaterial = null)
        {
            MeshInstance3D? mesh = bodyMesh ?? FindFirstMesh(this);
            if (mesh == null) return;

            ShaderMaterial mat = sharedMaterial
                ?? (ShaderMaterial)PainterAdeptRydia.CreateBiomeMaterial(zoneCtx).Duplicate();

            float evolutionT = Mathf.Clamp((float)dangerTier, 0.0f, 2.0f);
            mat.SetShaderParameter("evolution_t", evolutionT);
            mat.SetShaderParameter("flux_accent", StarShipEvolutionDriver.ResolveFluxAccent(fluxTag));

            mesh.MaterialOverride = mat;
        }

        /// <summary>
        /// Reacts to player buster shots (IBusterTarget): aggros on shooter, applies knockback,
        /// and pulses scale briefly for crisp hit feedback.
        /// </summary>
        public void OnBusterHit(BusterHitContext hit)
        {
            if (_isEncounterLocked) return;

            if (hit.Shooter != null && IsInstanceValid(hit.Shooter))
            {
                _playerTarget = hit.Shooter;
                _isAggroed = true;
            }

            Vector3 knockDir = -hit.Normal;
            knockDir.Y = 0f;
            if (knockDir.LengthSquared() > 0.0001f)
            {
                GlobalPosition += knockDir.Normalized() * 0.65f;
            }

            // Quick squash/pop feedback on hit.
            var mesh = FindFirstMesh(this);
            if (mesh != null)
            {
                var baseScale = Vector3.One;
                mesh.Scale = baseScale * 1.22f;
                var tween = CreateTween();
                tween.TweenProperty(mesh, "scale", baseScale, 0.14f)
                    .SetTrans(Tween.TransitionType.Back)
                    .SetEase(Tween.EaseType.Out);
            }

            bool isHeavy = hit.Config.IsDefenderBolt || hit.Config.Kind == ShotKind.ChargedBuster || hit.Config.BlastRadius > 0f;
            HitVfxSystem.Instance?.SpawnNumber(
                hit.Point,
                $"{(int)hit.Config.Damage}",
                isHeavy ? HitPopupKind.Crit : HitPopupKind.Normal);
            HitVfxSystem.Instance?.SpawnHitSparks(
                hit.Point,
                hit.Normal,
                isHeavy ? new Color("#FFBE3B") : new Color("#38F2FF"),
                count: isHeavy ? 9 : 6,
                heavy: isHeavy);

            GD.Print($"[OverworldMonsterNpc] {ArchetypeId} hit by {hit.Config.Id} (dmg={hit.Config.Damage}, mining={hit.Config.MiningPower})");
        }

        private static MeshInstance3D? FindFirstMesh(Node root)
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is MeshInstance3D mi) return mi;
                MeshInstance3D? nested = FindFirstMesh(child);
                if (nested != null) return nested;
            }
            return null;
        }

        /// <summary>
        /// Called by dungeon room controllers to freeze AI when the player is in another room.
        /// </summary>
        public void SetRoomActive(bool active)
        {
            _isRoomActive = active;
            if (!active)
            {
                _isAggroed = false;
                Velocity = Vector3.Zero;
            }
        }

        // ==========================================
        // 4. PHYSICS & AI LOOP
        // ==========================================

        public override void _PhysicsProcess(double delta)
        {
            if (!_isRoomActive || _isEncounterLocked)
                return;

            float dt = (float)delta;

            // Apply gravity so NPC stays grounded on terrain or dungeon floors
            Vector3 vel = Velocity;
            if (!IsOnFloor())
                vel.Y -= _gravity * dt;
            else
                vel.Y = 0f;

            // Lazy-resolve player reference if spawned after NPC
            if (_playerTarget == null || !IsInstanceValid(_playerTarget))
            {
                var players = GetTree().GetNodesInGroup(PlayerGroupName);
                if (players.Count > 0 && players[0] is Node3D pNode)
                    _playerTarget = pNode;
            }

            if (_playerTarget != null && IsInstanceValid(_playerTarget))
            {
                Vector3 toPlayer = _playerTarget.GlobalPosition - GlobalPosition;
                float horizDist = new Vector2(toPlayer.X, toPlayer.Z).Length();
                float vertDist = Mathf.Abs(toPlayer.Y);
                float distToPlayer = GlobalPosition.DistanceTo(_playerTarget.GlobalPosition);
                float distFromSpawn = GlobalPosition.DistanceTo(_spawnOrigin);

                // Horizontal contact trigger with generous vertical tolerance so grounded players
                // never have to jump to engage an enemy on uneven terrain.
                if (horizDist <= ContactTriggerRadius && vertDist <= 2.4f)
                {
                    BeginEncounterWithPlayer(_playerTarget);
                    return;
                }

                // Evaluate Aggro vs. Leash
                if (!_isAggroed && distToPlayer <= AggroRadius)
                {
                    _isAggroed = true;
                }
                else if (_isAggroed && BehaviorMode != AiBehaviorMode.Stalk && distFromSpawn > LeashRadius)
                {
                    // Return to spawn post if pulled too far outside leash radius
                    _isAggroed = false;
                    _currentMoveTarget = _spawnOrigin;
                }
            }

            // Compute horizontal movement vector
            Vector3 horizontalMove = _isAggroed && _playerTarget != null
                ? ComputeChaseVelocity(_playerTarget.GlobalPosition)
                : ComputeIdleOrPatrolVelocity(dt);

            vel.X = horizontalMove.X;
            vel.Z = horizontalMove.Z;
            Velocity = vel;
            MoveAndSlide();

            // Smoothly rotate NPC to face movement direction
            Vector3 flatDir = new Vector3(vel.X, 0f, vel.Z);
            if (flatDir.LengthSquared() > 0.01f)
            {
                float targetYaw = Mathf.Atan2(-flatDir.X, -flatDir.Z);
                Rotation = new Vector3(Rotation.X, Mathf.LerpAngle(Rotation.Y, targetYaw, dt * 8.0f), Rotation.Z);
            }
        }

        private Vector3 ComputeChaseVelocity(Vector3 playerPos)
        {
            Vector3 toPlayer = playerPos - GlobalPosition;
            toPlayer.Y = 0f;
            return toPlayer.Normalized() * ChaseSpeed;
        }

        private Vector3 ComputeIdleOrPatrolVelocity(float dt)
        {
            if (BehaviorMode == AiBehaviorMode.Guard)
                return Vector3.Zero;

            if (_idlePauseTimer > 0f)
            {
                _idlePauseTimer -= dt;
                return Vector3.Zero;
            }

            if (BehaviorMode == AiBehaviorMode.Patrol && PatrolOffsets.Length > 0)
            {
                _currentMoveTarget = _spawnOrigin + PatrolOffsets[_patrolIndex % PatrolOffsets.Length];
            }

            Vector3 toTarget = _currentMoveTarget - GlobalPosition;
            toTarget.Y = 0f;

            if (toTarget.Length() <= 0.4f)
            {
                _idlePauseTimer = (float)GD.RandRange(1.0, 2.5);
                if (BehaviorMode == AiBehaviorMode.Patrol && PatrolOffsets.Length > 0)
                    _patrolIndex = (_patrolIndex + 1) % PatrolOffsets.Length;
                else if (BehaviorMode == AiBehaviorMode.Wander)
                    PickNextWanderPoint();

                return Vector3.Zero;
            }

            return toTarget.Normalized() * PatrolSpeed;
        }

        private void PickNextWanderPoint()
        {
            float angle = (float)GD.RandRange(0.0, Math.PI * 2.0);
            float dist = (float)GD.RandRange(1.5, WanderRadius);
            _currentMoveTarget = _spawnOrigin + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
        }

        // ==========================================
        // 5. ENCOUNTER HANDOFF & AMBUSH DETECTION
        // ==========================================

        /// <summary>
        /// Evaluates facing angles to determine if the monster ambushed the player from behind,
        /// locks AI movement, notifies dungeon/scene listeners, and triggers EncounterTriggerBridge.
        /// </summary>
        private void BeginEncounterWithPlayer(Node3D player)
        {
            if (_isEncounterLocked) return;
            _isEncounterLocked = true;
            Velocity = Vector3.Zero;

            // In Godot, -Basis.Z is forward. If the monster approaches from behind the player's facing vector,
            // dot product between player forward and vector-to-monster is negative (< -0.35).
            Vector3 playerForward = -player.GlobalTransform.Basis.Z;
            playerForward.Y = 0f;
            Vector3 playerToMonster = (GlobalPosition - player.GlobalPosition);
            playerToMonster.Y = 0f;

            bool isAmbush = false;
            if (playerForward.LengthSquared() > 0.001f && playerToMonster.LengthSquared() > 0.001f)
            {
                float facingDot = playerForward.Normalized().Dot(playerToMonster.Normalized());
                isAmbush = facingDot < -0.35f; // Monster struck player's back arc
            }

            OnEncounterTriggered?.Invoke(this, isAmbush);

            if (_bridge != null)
            {
                string factoryKey = string.IsNullOrWhiteSpace(EncounterGroupOverride)
                    ? ArchetypeId
                    : EncounterGroupOverride;

                // EncounterTriggerBridge tracks this Node3D and automatically calls QueueFree() if Victory == true
                _bridge.TriggerNpcEncounter(this, factoryKey, isAmbush);
            }
            else
            {
                GD.PushWarning($"[OverworldMonsterNpc] '{Name}' contacted player but EncounterBridge is null.");
            }
        }

        /// <summary>
        /// Called if the player retreats or loses and this NPC survives in the overworld/dungeon.
        /// Gives a brief grace period before the NPC can re-aggro.
        /// </summary>
        public async void ResetAfterRetreat(float graceSeconds = 2.5f)
        {
            _isAggroed = false;
            await ToSignal(GetTree().CreateTimer(graceSeconds, true, false, true), SceneTreeTimer.SignalName.Timeout);
            if (IsInstanceValid(this))
            {
                _isEncounterLocked = false;
            }
        }
    }
}
