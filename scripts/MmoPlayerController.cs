using Godot;
using CelestialHearts2.Systems.Audio;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Systems.Combat;
using CelestialHearts2.Systems.SpitefulCartography;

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

    private float _gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();
    private float _coyoteTimer;
    private int _airJumpsRemaining;
    private bool _wasOnFloor;
    private float _previousVerticalSpeed;
    private BusterEmitter _buster;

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

        SyncStatsFromSheet();
        if (CharacterSheetManager.Instance != null)
            CharacterSheetManager.Instance.Changed += SyncStatsFromSheet;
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

        float sheetSpeed = bus.Request<string, float>(Constellation.TopicSheetStat, "Move Speed", 0f);
        if (sheetSpeed > 0f) RunSpeed = sheetSpeed;

        float sheetJump = bus.Request<string, float>(Constellation.TopicSheetStat, "Jump Velocity", 0f);
        if (sheetJump > 0f) JumpVelocity = sheetJump;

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
            velocity.Y -= _gravity * dt;
            if (_coyoteTimer > 0f)
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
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

        Vector3 moveDir = (forwardDir * forwardInput + rightDir * strafeInput).Normalized();
        float currentSpeed = (forwardInput < 0f && Mathf.Abs(strafeInput) < 0.01f)
            ? RunSpeed * BackpedalMultiplier
            : RunSpeed;

        velocity.X = moveDir.X * currentSpeed;
        velocity.Z = moveDir.Z * currentSpeed;

        Velocity = velocity;
        _previousVerticalSpeed = System.MathF.Abs(Velocity.Y);
        MoveAndSlide();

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

    /// <summary>Stub hook for alternate fire mode (F).</summary>
    public bool PlayerAltFire()
    {
        AltFirePressed?.Invoke();
        return false;
    }

    /// <summary>Stub hook for grenade (G).</summary>
    public bool PlayerGrenade()
    {
        GrenadePressed?.Invoke();
        return false;
    }
}