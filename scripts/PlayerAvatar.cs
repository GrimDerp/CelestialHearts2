using Godot;
using CelestialHearts2.Systems.Audio;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Systems.Combat;
using CelestialHearts2.Systems.Entities;
using CelestialHearts2.Systems.SpitefulCartography;

public partial class PlayerAvatar : CharacterBody3D
{
	[Export] public float MoveSpeed { get; set; } = 13.8f;
	[Export] public float JumpVelocity { get; set; } = 17.0f;
	[Export] public float CoyoteTime { get; set; } = 0.16f;
	[Export] public int MaxAirJumps { get; set; } = 0;

	private float _coyoteTimer;
	private int _airJumpsRemaining;
	private bool _wasOnFloor;
	private float _previousVerticalSpeed;

	public System.Action InteractPressed;
	public System.Action<ShotFiredEvent> ShotFired;
	public System.Action AltFirePressed;
	public System.Action GrenadePressed;

	// Modal UI (sheet panel) owns the pilot while it's open.
	public bool InputLocked { get; set; }

	// MmoPlayerCameraRig attached to this body for WoW/FFXIV-style over-the-shoulder framing.
	private MmoPlayerCameraRig _cameraRig;
	private BusterEmitter _buster;

	public MmoPlayerCameraRig CameraRig => _cameraRig;
	public BusterEmitter Buster => _buster;

	// Mouselook-to-move: Game pushes a wish direction (camera-forward + strafe bias)
	// while right-mouse is held. Blended with WASD, so both schemes coexist.
	public Vector3 MouseWish { get; set; }

	public override void _Ready()
	{
		var bodyMesh = new MeshInstance3D();
		var capsule = new CapsuleMesh();
		capsule.Radius = 0.5f;
		capsule.Height = 1.8f;
		bodyMesh.Mesh = capsule;
		AddChild(bodyMesh);

		var shapeNode = new CollisionShape3D();
		var capsuleShape = new CapsuleShape3D();
		capsuleShape.Radius = 0.5f;
		capsuleShape.Height = 1.8f;
		shapeNode.Shape = capsuleShape;
		AddChild(shapeNode);

		// Attach WoW/FFXIV-style camera rig for over-the-shoulder gameplay framing.
		_cameraRig = new MmoPlayerCameraRig { Name = "CameraRig" };
		_cameraRig.PlayerBody = this;
		_cameraRig.IsGameplayActive = true;
		AddChild(_cameraRig);

		// Initialize camera rig with shoulder-height pivot (CameraOffsetX comes from SettingsManager).
		_cameraRig.Position = new Vector3(_cameraRig.CameraOffsetX, 1.5f, 4.0f); // Upper-chest/shoulder height, pulled back
		_cameraRig.Pitch = -12f * (Mathf.Pi / 180f); // Initial downward angle (~-12°)

		// Attach reusable buster emitter (basic MegaMan-style shot; swap ShotConfig for mining/upgrades).
		_buster = GetNodeOrNull<BusterEmitter>("BusterEmitter");
		if (_buster == null)
		{
			_buster = new BusterEmitter { Name = "BusterEmitter" };
			AddChild(_buster);
		}
		_buster.ShotFired += evt => ShotFired?.Invoke(evt);

		// Pull mobility stats from CharacterSheet/Constellation so paper-doll gear & XP scale movement.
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
		if (sheetSpeed > 0f) MoveSpeed = sheetSpeed;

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
		if (InputLocked)
		{
			// Modal UI has the pilot: no input, but gravity still settles them to the floor.
			Velocity = new Vector3(0, Velocity.Y - 9.8f * (float)delta, 0);
			MoveAndSlide();
			return;
		}

		Vector3 wish = Vector3.Zero;
		if (Input.IsActionPressed("move_up")) wish -= CameraForward();
		if (Input.IsActionPressed("move_down")) wish += CameraForward();
		if (Input.IsActionPressed("strafe_right")) wish += CameraRight();
		if (Input.IsActionPressed("strafe_left")) wish -= CameraRight();
		wish += MouseWish;

		var velocity = Velocity;
		if (wish != Vector3.Zero)
			velocity = wish.Normalized() * MoveSpeed;
		else
			velocity = new Vector3(0, velocity.Y, 0);

		float dt = (float)delta;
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
		else if (_coyoteTimer > 0f)
		{
			_coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
		}

		if (Input.IsActionJustPressed("jump"))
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
		else
		{
			velocity.Y -= 9.8f * dt;
		}

		SetVelocity(velocity);
		_previousVerticalSpeed = System.MathF.Abs(Velocity.Y);
		MoveAndSlide();
		Game.RecordObstacleHit(this);

		float horizSpeed = new Vector2(Velocity.X, Velocity.Z).Length();
		bool isSliding = IsOnFloor() && horizSpeed > 1.5f && wish == Vector3.Zero;
		GetNodeOrNull<StarLight>("/root/StarLight")?.Publish(
			"player.ground_motion",
			new PlayerGroundMotionEvent(GlobalPosition, horizSpeed, IsOnFloor(), isSliding, PhysicalMaterialType.Stone));

		if (Input.IsActionJustPressed("interact"))
			InteractPressed?.Invoke();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (InputLocked) return;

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

	private Vector3 CameraForward()
	{
		var cam = GetViewport().GetCamera3D();
		return new Vector3(cam.GlobalBasis.Z.X, 0, cam.GlobalBasis.Z.Z).Normalized();
	}

	private Vector3 CameraRight()
	{
		var cam = GetViewport().GetCamera3D();
		return new Vector3(cam.GlobalBasis.X.X, 0, cam.GlobalBasis.X.Z).Normalized();
	}
}
