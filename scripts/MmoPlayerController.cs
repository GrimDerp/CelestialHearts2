using Godot;
using CelestialHearts2.Systems.Audio;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Systems.Combat;
using CelestialHearts2.Systems.SpitefulCartography;
using CelestialHearts2.Systems.Visuals;

public partial class MmoPlayerController : CharacterBody3D
{
    [Export] public MmoPlayerCameraRig CameraRig;

    [ExportGroup("Movement")]
    [Export] public float RunSpeed = 15.0f;
    [Export] public float BackpedalMultiplier = 0.69f;
    [Export] public float KeyboardTurnSpeed = 2.6f; // Radians/sec when turning with A/D
    [Export] public float JumpVelocity = 25.0f;
    [Export] public float CoyoteTime = 0.16f;
    [Export] public int MaxAirJumps = 0;

    [ExportGroup("Control Profile Visuals & Colliders")]
    [Export] public NodePath HumanoidVisualPath { get; set; } = new();
    [Export] public NodePath ShipVisualPath { get; set; } = new();
    [Export] public NodePath CubeVisualPath { get; set; } = new();
    [Export] public NodePath HumanoidColliderPath { get; set; } = new();
    [Export] public NodePath ShipColliderPath { get; set; } = new();
    [Export] public NodePath CubeColliderPath { get; set; } = new();

    public ControlProfile ActiveProfile { get; private set; } = ControlProfile.HumanoidPreset();

    private float _gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();
    private float _coyoteTimer;
    private int _airJumpsRemaining;
    private bool _wasOnFloor;
    private float _previousVerticalSpeed;
    private float _pulsePhase;
    private float _altFireCooldownRemaining;
    private float _grenadeCooldownRemaining;
    private RetroSpriteAnimator3D _retroSprite;
    private BusterEmitter _buster;
    private Node3D _humanoidVisual;
    private Node3D _shipVisual;
    private Node3D _cubeVisual;
    private CollisionShape3D _humanoidCollider;
    private CollisionShape3D _shipCollider;
    private CollisionShape3D _cubeCollider;
    private CollisionShape3D _singleCollider;

    public BusterEmitter Buster => _buster;
    public System.Action<ShotFiredEvent> ShotFired;
    public System.Action AltFirePressed;
    public System.Action GrenadePressed;

    public override void _Ready()
    {
        _buster = GetNodeOrNull<BusterEmitter>("BusterEmitter");
        if (_buster == null)
        {
            _buster = new BusterEmitter { Name = "BusterEmitter" };
            AddChild(_buster);
        }
        _buster.ShotFired += evt => ShotFired?.Invoke(evt);

        _humanoidVisual = ResolveOptional<Node3D>(HumanoidVisualPath);
        _shipVisual = ResolveOptional<Node3D>(ShipVisualPath);
        _cubeVisual = ResolveOptional<Node3D>(CubeVisualPath);
        _humanoidCollider = ResolveOptional<CollisionShape3D>(HumanoidColliderPath);
        _shipCollider = ResolveOptional<CollisionShape3D>(ShipColliderPath);
        _cubeCollider = ResolveOptional<CollisionShape3D>(CubeColliderPath);
        _retroSprite = GetNodeOrNull<RetroSpriteAnimator3D>("RetroSpriteAnimator3D");
        if (_humanoidCollider == null && _shipCollider == null && _cubeCollider == null)
            _singleCollider = GetNodeOrNull<CollisionShape3D>("CollisionShape3D");

        SyncStatsFromSheet();
        if (CharacterSheetManager.Instance != null)
            CharacterSheetManager.Instance.Changed += SyncStatsFromSheet;
    }

    private T ResolveOptional<T>(NodePath path) where T : Node =>
        !path.IsEmpty ? GetNodeOrNull<T>(path) : null;

    /// <summary>
    /// Applies a ControlProfile preset onto this single controller: motion, hover/spin feel,
    /// bottom-anchored collider, visual visibility, Buster muzzle offsets, and camera limits.
    /// </summary>
    public void ApplyProfile(ControlProfile profile, float partScaleBonus = 0f)
    {
        if (profile == null)
            return;

        if (profile.Mode == Game.ActiveControlMode.ShipCapsule && partScaleBonus > 0f)
            profile = ControlProfile.ShipCapsulePreset(partScaleBonus);

        ActiveProfile = profile;
        RunSpeed = profile.RunSpeed;
        BackpedalMultiplier = profile.BackpedalMultiplier;
        KeyboardTurnSpeed = profile.KeyboardTurnSpeed;
        JumpVelocity = profile.JumpVelocity;

        if (_humanoidVisual != null && IsInstanceValid(_humanoidVisual))
            _humanoidVisual.Visible = profile.Mode == Game.ActiveControlMode.Humanoid;
        if (_shipVisual != null && IsInstanceValid(_shipVisual))
            _shipVisual.Visible = profile.Mode == Game.ActiveControlMode.ShipCapsule;
        if (_cubeVisual != null && IsInstanceValid(_cubeVisual))
            _cubeVisual.Visible = profile.Mode == Game.ActiveControlMode.Cube;

        // Toggle dedicated colliders if wired, otherwise resize & bottom-anchor the single collider at Y=0.
        bool hasMultiColliders = _humanoidCollider != null || _shipCollider != null || _cubeCollider != null;
        if (hasMultiColliders)
        {
            if (_humanoidCollider != null) _humanoidCollider.Disabled = profile.Mode != Game.ActiveControlMode.Humanoid;
            if (_shipCollider != null) _shipCollider.Disabled = profile.Mode != Game.ActiveControlMode.ShipCapsule;
            if (_cubeCollider != null) _cubeCollider.Disabled = profile.Mode != Game.ActiveControlMode.Cube;
        }
        else if (_singleCollider != null && IsInstanceValid(_singleCollider))
        {
            float height = Mathf.Max(0.4f, profile.ColliderHalfHeight * 2.0f);
            float radius = Mathf.Max(0.2f, profile.ColliderRadius);
            if (_singleCollider.Shape is CapsuleShape3D cap)
            {
                cap.Radius = radius;
                cap.Height = height;
            }
            else if (_singleCollider.Shape is BoxShape3D box)
            {
                box.Size = new Vector3(radius * 2f, height, radius * 2f);
            }
            // Anchor bottom cleanly at local Y = 0 so swapping rigs never clips into terrain.
            _singleCollider.Position = new Vector3(0f, profile.ColliderHalfHeight, 0f);
        }

        if (_buster != null && IsInstanceValid(_buster))
        {
            _buster.MuzzleForwardOffset = profile.MuzzleForwardOffset;
            _buster.MuzzleHeightOffset = profile.MuzzleHeightOffset;
        }

        CameraRig?.ApplyProfileLimits(
            profile.MinZoom,
            profile.MaxZoom,
            profile.DefaultZoom,
            profile.TargetOffsetY,
            profile.MinPitchDegrees,
            profile.MaxPitchDegrees);

        SyncStatsFromSheet();

        if (_retroSprite != null && IsInstanceValid(_retroSprite))
        {
            string codename = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
            _retroSprite.Configure(codename, profile.Mode == Game.ActiveControlMode.ShipCapsule, profile.VisualScale);
        }

        GetNodeOrNull<StarLight>("/root/StarLight")?.EmitAction(
            "control_profile_changed",
            nameof(MmoPlayerController),
            new System.Collections.Generic.Dictionary<string, string>
            {
                ["mode"] = profile.Mode.ToString(),
                ["display_name"] = profile.DisplayName
            });
    }

    public override void _ExitTree()
    {
        if (CharacterSheetManager.Instance != null)
            CharacterSheetManager.Instance.Changed -= SyncStatsFromSheet;
    }

    /// <summary>
    /// Pulls effective Move Speed and Jump Velocity from Constellation / CharacterSheet stats.
    /// </summary>
    public void SyncStatsFromSheet()
    {
        var bus = Constellation.Instance;
        if (bus == null) return;

        float baseSpeed = ActiveProfile?.RunSpeed ?? 15.0f;
        float sheetSpeed = bus.Request<string, float>(Constellation.TopicSheetStat, "Move Speed", 0f);
        if (sheetSpeed > 0f && ActiveProfile?.Mode == Game.ActiveControlMode.Humanoid)
            RunSpeed = sheetSpeed;
        else
            RunSpeed = baseSpeed;

        float baseJump = ActiveProfile?.JumpVelocity ?? 25.0f;
        float sheetJump = bus.Request<string, float>(Constellation.TopicSheetStat, "Jump Velocity", 0f);
        if (sheetJump > 0f && ActiveProfile?.Mode == Game.ActiveControlMode.Humanoid)
            JumpVelocity = sheetJump;
        else
            JumpVelocity = baseJump;

        if (CharacterSheetManager.Instance != null)
        {
            MaxAirJumps = CharacterSheetManager.Instance.MaxAirJumps;
            if (_airJumpsRemaining > MaxAirJumps)
                _airJumpsRemaining = MaxAirJumps;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (CameraRig == null || !CameraRig.IsGameplayActive) return;

        float dt = (float)delta;
        if (_altFireCooldownRemaining > 0f) _altFireCooldownRemaining -= dt;
        if (_grenadeCooldownRemaining > 0f) _grenadeCooldownRemaining -= dt;
        Vector3 velocity = Velocity;

        // 1. Gravity, Coyote Jump & Air/Double Jump
        bool onFloor = IsOnFloor();
        if (onFloor && !_wasOnFloor)
        {
            GetNodeOrNull<StarLight>("/root/StarLight")?.Publish(
                "player.landed",
                new PlayerLandedEvent(GlobalPosition, _previousVerticalSpeed, PhysicalMaterialType.Stone));
        }
        _wasOnFloor = onFloor;

        if (onFloor)
        {
            _coyoteTimer = CoyoteTime;
            _airJumpsRemaining = MaxAirJumps;
        }
        else
        {
            velocity.Y -= _gravity * (ActiveProfile?.GravityScale ?? 1.0f) * dt;
            if (_coyoteTimer > 0f)
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
        }

        // Hover / fly support strictly gated by ActiveProfile.
        if (ActiveProfile != null && ActiveProfile.CanFly && InputMap.HasAction("sprint") && Input.IsActionPressed("sprint"))
        {
            velocity.Y = Mathf.Max(velocity.Y, 0.0f);
        }

        if (Input.IsActionJustPressed("jump")) // Map Spacebar to "jump" in Input Map
        {
            if (_coyoteTimer > 0f)
            {
                velocity.Y = JumpVelocity;
                _coyoteTimer = 0f;
                GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("player.jumped", GlobalPosition);
            }
            else if (_airJumpsRemaining > 0)
            {
                velocity.Y = JumpVelocity;
                _airJumpsRemaining--;
                GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("player.jumped", GlobalPosition);
            }
        }

        // 2. Read directional inputs (map these in Project Settings -> Input Map)
        bool moveForward = Input.IsActionPressed("move_forward") || CameraRig.IsMouseRunningForward();
        bool moveBack = Input.IsActionPressed("move_back");
        bool turnOrStrafeLeft = Input.IsActionPressed("move_left");   // A
        bool turnOrStrafeRight = Input.IsActionPressed("move_right"); // D
        bool pureStrafeLeft = Input.IsActionPressed("strafe_left");   // Q
        bool pureStrafeRight = Input.IsActionPressed("strafe_right"); // E

        bool rightMouseSteering = Input.IsMouseButtonPressed(MouseButton.Right);

        // 3. Keyboard Turning (only when RMB is NOT held)
        float strafeInput = 0f;
        if (rightMouseSteering)
        {
            if (turnOrStrafeLeft) strafeInput -= 1f;
            if (turnOrStrafeRight) strafeInput += 1f;
        }
        else
        {
            float turnDir = 0f;
            if (turnOrStrafeLeft) turnDir += 1f;
            if (turnOrStrafeRight) turnDir -= 1f;

            if (Mathf.Abs(turnDir) > 0.01f)
            {
                float deltaYaw = turnDir * KeyboardTurnSpeed * dt;
                RotateY(deltaYaw);
                CameraRig.AddYaw(deltaYaw);
            }
        }

        if (pureStrafeLeft) strafeInput -= 1f;
        if (pureStrafeRight) strafeInput += 1f;

        // 4. Forward / Backpedal Velocity
        float forwardInput = 0f;
        if (moveForward) forwardInput += 1f;
        if (moveBack) forwardInput -= 1f;

        Vector3 forwardDir = -GlobalTransform.Basis.Z;
        Vector3 rightDir = GlobalTransform.Basis.X;

        float boostMult = (ActiveProfile != null && ActiveProfile.BoostMultiplier > 1.01f &&
                           InputMap.HasAction("sprint") && Input.IsActionPressed("sprint"))
            ? ActiveProfile.BoostMultiplier
            : 1.0f;

        Vector3 moveDir = (forwardDir * forwardInput + rightDir * strafeInput).Normalized();
        float currentSpeed = ((forwardInput < 0f && Mathf.Abs(strafeInput) < 0.01f)
            ? RunSpeed * BackpedalMultiplier
            : RunSpeed) * boostMult;

        velocity.X = moveDir.X * currentSpeed;
        velocity.Z = moveDir.Z * currentSpeed;

        Velocity = velocity;
        _previousVerticalSpeed = System.MathF.Abs(Velocity.Y);
        MoveAndSlide();

        if (_retroSprite != null && IsInstanceValid(_retroSprite))
            _retroSprite.UpdateMotion(dt, Velocity, GetViewport()?.GetCamera3D());

        // Optional Cube pulse/spin visual feel strictly gated by ActiveProfile.
        if (ActiveProfile != null && ActiveProfile.PulseAmplitude > 0.001f && _cubeVisual != null && IsInstanceValid(_cubeVisual))
        {
            float hSpeed = new Vector2(Velocity.X, Velocity.Z).Length();
            if (hSpeed > 0.2f)
            {
                _pulsePhase += dt * ActiveProfile.PulseFrequencyHz * Mathf.Tau;
                float pulse = 1f + Mathf.Sin(_pulsePhase) * ActiveProfile.PulseAmplitude;
                _cubeVisual.Scale = new Vector3(pulse, 2f - pulse, pulse) * ActiveProfile.VisualScale;
                _cubeVisual.RotateY(ActiveProfile.SpinSpeedRadians * dt);
            }
            else
            {
                _cubeVisual.Scale = _cubeVisual.Scale.Lerp(Vector3.One * ActiveProfile.VisualScale, Mathf.Clamp(dt * 10f, 0f, 1f));
            }
        }

        float horizSpeed = new Vector2(Velocity.X, Velocity.Z).Length();
        bool isSliding = IsOnFloor() && horizSpeed > 1.5f && Mathf.Abs(forwardInput) < 0.01f && Mathf.Abs(strafeInput) < 0.01f;
        GetNodeOrNull<StarLight>("/root/StarLight")?.Publish(
            "player.ground_motion",
            new PlayerGroundMotionEvent(GlobalPosition, horizSpeed, IsOnFloor(), isSliding, PhysicalMaterialType.Stone));
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (CameraRig == null || !CameraRig.IsGameplayActive) return;

        if (@event.IsActionPressed("shoot"))
            PlayerShoot();
        else if (@event.IsActionPressed("alt_fire"))
            PlayerAltFire();
        else if (@event.IsActionPressed("grenade"))
            PlayerGrenade();
    }

    /// <summary>
    /// Extensible shoot entry point (basic buster MVP; swap Buster.ActiveConfig or pass an override).
    /// </summary>
    public bool PlayerShoot(Vector3? directionOverride = null, ShotConfig configOverride = null) =>
        _buster != null && _buster.TryShoot(configOverride ?? _buster.ActiveConfig, directionOverride);

    /// <summary>
    /// Updates visual fidelity tier (0=Primitive, 1=8-bit NES, 2=16-bit SNES, 3=32-bit)
    /// without touching collider shapes or swapping controllers.
    /// </summary>
    public void ApplyFidelityTier(int effectiveTier, bool isDamageRevert)
    {
        int tier = Mathf.Clamp(effectiveTier, 0, 3);
        float gridRes = StarShipEvolutionDriver.GridResForTier(tier);

        Node3D activeVisual = ActiveProfile?.Mode switch
        {
            Game.ActiveControlMode.ShipCapsule => _shipVisual,
            Game.ActiveControlMode.Cube => _cubeVisual,
            _ => _humanoidVisual
        };

        bool useRetroSprite = tier >= 1 && _retroSprite != null && IsInstanceValid(_retroSprite);
        if (_retroSprite != null && IsInstanceValid(_retroSprite))
        {
            _retroSprite.Visible = useRetroSprite;
            if (useRetroSprite)
            {
                string codename = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
                bool isShip = ActiveProfile?.Mode == Game.ActiveControlMode.ShipCapsule;
                float tierScale = tier switch
                {
                    2 => 1.08f, // Snes16 placeholder tint/scale until 16x16 sheets land
                    3 => 1.16f, // Bit32 placeholder tint/scale until 32x32 sheets land
                    _ => 1.0f
                };
                _retroSprite.Configure(codename, isShip, (ActiveProfile?.VisualScale ?? 1.0f) * tierScale);
                if (_retroSprite.Sprite != null && IsInstanceValid(_retroSprite.Sprite))
                {
                    _retroSprite.Sprite.Modulate = tier switch
                    {
                        2 => new Color(1.06f, 1.08f, 1.14f, 1.0f),
                        3 => new Color(1.12f, 1.12f, 1.22f, 1.0f),
                        _ => Colors.White
                    };
                }
                if (isDamageRevert)
                {
                    _retroSprite.TriggerHitFlash(0.14f);
                    _retroSprite.TriggerSquash(new Vector3(1.22f, 0.78f, 1.0f));
                }
            }
        }

        if (activeVisual != null && IsInstanceValid(activeVisual))
        {
            if (useRetroSprite)
            {
                activeVisual.Visible = false;
            }
            else
            {
                // Toggle optional per-tier sub-nodes (Tier0..Tier3) if authored.
                bool anyTierNode = false;
                for (int t = 0; t <= 3; t++)
                {
                    var node = activeVisual.GetNodeOrNull<Node3D>($"Tier{t}");
                    if (node != null)
                    {
                        anyTierNode = true;
                        node.Visible = t == tier;
                    }
                }
                if (!anyTierNode)
                    activeVisual.Visible = true;

                // Update shader grid_res on active meshes.
                ApplyGridResRecursive(activeVisual, gridRes);

                if (isDamageRevert)
                {
                    var tween = CreateTween();
                    Vector3 baseScale = Vector3.One * (ActiveProfile?.VisualScale ?? 1.0f);
                    tween.TweenProperty(activeVisual, "scale", baseScale * 1.12f, 0.08f);
                    tween.TweenProperty(activeVisual, "scale", baseScale, 0.16f);
                }
            }
        }
    }

    private static void ApplyGridResRecursive(Node node, float gridRes)
    {
        if (node is GeometryInstance3D gi && gi.MaterialOverride is ShaderMaterial sm &&
            sm.Shader?.ResourcePath?.Contains("rydia_surface") == true)
        {
            sm.SetShaderParameter("grid_res", gridRes);
        }
        for (int i = 0; i < node.GetChildCount(); i++)
            ApplyGridResRecursive(node.GetChild(i), gridRes);
    }

    /// <summary>Alternate fire mode (F): high-speed piercing heavy energy bolt via BusterEmitter.</summary>
    public bool PlayerAltFire()
    {
        AltFirePressed?.Invoke();
        if (_buster == null || _altFireCooldownRemaining > 0f)
            return false;

        if (!_buster.TryShoot(ShotConfig.AltFireBolt))
            return false;

        _altFireCooldownRemaining = ShotConfig.AltFireBolt.Cooldown;
        StarLight.Instance?.EmitAction("alt_fire_fired", "mmo_player", new System.Collections.Generic.Dictionary<string, string>
        {
            ["mode"] = ActiveProfile?.Mode.ToString() ?? "Humanoid",
            ["shot_id"] = ShotConfig.AltFireBolt.Id
        });
        return true;
    }

    /// <summary>Grenade (G): arcing timed AoE blast via BusterEmitter.</summary>
    public bool PlayerGrenade()
    {
        GrenadePressed?.Invoke();
        if (_buster == null || _grenadeCooldownRemaining > 0f)
            return false;

        var cam = GetViewport()?.GetCamera3D();
        Vector3 baseDir = cam != null ? (-cam.GlobalBasis.Z).Normalized() : (-GlobalBasis.Z).Normalized();
        Vector3 lobDir = (baseDir + Vector3.Up * 0.42f).Normalized();

        if (!_buster.TryShoot(ShotConfig.GrenadeLob, lobDir))
            return false;

        _grenadeCooldownRemaining = ShotConfig.GrenadeLob.Cooldown;
        StarLight.Instance?.EmitAction("grenade_fired", "mmo_player", new System.Collections.Generic.Dictionary<string, string>
        {
            ["mode"] = ActiveProfile?.Mode.ToString() ?? "Humanoid",
            ["shot_id"] = ShotConfig.GrenadeLob.Id
        });
        return true;
    }
}