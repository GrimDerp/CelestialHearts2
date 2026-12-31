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
	private MeshInstance3D _bodyMesh;
	private CollisionShape3D _collider;
	private Node3D _shipVisualRoot;
	private Node3D _cubeVisual;
	private float _altFireCooldown;
	private float _grenadeCooldown;
	private float _shootHoldSeconds;
	private float _shootFlashTimer;
	private int _lastRow7ActionState = -1;
	private ShaderMaterial _playerRydiaMat;

	public ControlProfile ActiveProfile { get; private set; } = ControlProfile.HumanoidPreset();
	public MmoPlayerCameraRig CameraRig => _cameraRig;
	public BusterEmitter Buster => _buster;

	// Mouselook-to-move: Game pushes a wish direction (camera-forward + strafe bias)
	// while right-mouse is held. Blended with WASD, so both schemes coexist.
	public Vector3 MouseWish { get; set; }

	public override void _Ready()
	{
		_bodyMesh = new MeshInstance3D { Name = "HumanoidVisual", Position = new Vector3(0f, 0.9f, 0f) };
		var capsule = new CapsuleMesh { Radius = 0.5f, Height = 1.8f };
		_bodyMesh.Mesh = capsule;
		AddChild(_bodyMesh);

		_shipVisualRoot = new Node3D { Name = "ShipVisualRoot", Visible = false, Position = new Vector3(0f, 0.9f, 0f) };
		AddChild(_shipVisualRoot);

		_cubeVisual = new MeshInstance3D
		{
			Name = "CubeVisual",
			Visible = false,
			Position = new Vector3(0f, 0.55f, 0f),
			Mesh = new BoxMesh { Size = new Vector3(1.1f, 1.1f, 1.1f) }
		};
		AddChild(_cubeVisual);

		EnsurePlayerRydiaMaterial(Game.ActiveControlMode.Humanoid);

		_collider = new CollisionShape3D { Name = "CollisionShape3D" };
		var capsuleShape = new CapsuleShape3D { Radius = 0.5f, Height = 1.8f };
		_collider.Shape = capsuleShape;
		_collider.Position = new Vector3(0f, 0.9f, 0f);
		AddChild(_collider);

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
		_buster.ShotFired += evt =>
		{
			_shootFlashTimer = 0.18f;
			ShotFired?.Invoke(evt);
		};

		// Pull mobility stats from CharacterSheet/Constellation so paper-doll gear & XP scale movement.
		SyncStatsFromSheet();
		if (CharacterSheetManager.Instance != null)
			CharacterSheetManager.Instance.Changed += SyncStatsFromSheet;
	}

	/// <summary>
	/// Applies a ControlProfile (Humanoid, ShipCapsule, or Cube) directly onto this unified MMO body
	/// so every hull and control mode shares one CharacterBody3D, camera rig, collider, and input path.
	/// </summary>
	public void ApplyControlProfile(ControlProfile profile, Node3D shipHull = null, Node3D parkedShipNode = null)
	{
		if (profile == null) return;
		ActiveProfile = profile;

		MoveSpeed = profile.RunSpeed;
		JumpVelocity = profile.JumpVelocity;

		if (_collider != null && IsInstanceValid(_collider))
		{
			float radius = Mathf.Max(0.25f, profile.ColliderRadius);
			float height = Mathf.Max(radius * 2f, profile.ColliderHalfHeight * 2f);
			if (_collider.Shape is CapsuleShape3D cap)
			{
				cap.Radius = radius;
				cap.Height = height;
			}
			_collider.Position = new Vector3(0f, profile.ColliderHalfHeight, 0f);
		}
		if (_bodyMesh != null && IsInstanceValid(_bodyMesh))
			_bodyMesh.Position = new Vector3(0f, 0.9f, 0f);
		if (_shipVisualRoot != null && IsInstanceValid(_shipVisualRoot))
			_shipVisualRoot.Position = new Vector3(0f, profile.ColliderHalfHeight, 0f);
		if (_cubeVisual != null && IsInstanceValid(_cubeVisual))
			_cubeVisual.Position = new Vector3(0f, 0.55f, 0f);

		bool isHumanoid = profile.Mode == Game.ActiveControlMode.Humanoid;
		bool isShip = profile.Mode == Game.ActiveControlMode.ShipCapsule;
		bool isCube = profile.Mode == Game.ActiveControlMode.Cube;

		if (_bodyMesh != null && IsInstanceValid(_bodyMesh))
			_bodyMesh.Visible = isHumanoid || (isShip && shipHull == null);
		if (_cubeVisual != null && IsInstanceValid(_cubeVisual))
			_cubeVisual.Visible = isCube;
		if (_shipVisualRoot != null && IsInstanceValid(_shipVisualRoot))
			_shipVisualRoot.Visible = isShip && shipHull != null;

		// Attach/detach the live ship hull cleanly between _shipVisualRoot and parkedShipNode.
		if (shipHull != null && IsInstanceValid(shipHull))
		{
			Node desiredParent = isShip ? _shipVisualRoot : parkedShipNode;
			if (desiredParent != null && IsInstanceValid(desiredParent) && shipHull.GetParent() != desiredParent)
			{
				shipHull.GetParent()?.RemoveChild(shipHull);
				desiredParent.AddChild(shipHull);
				shipHull.Position = Vector3.Zero;
				shipHull.Rotation = Vector3.Zero;
			}
		}

		if (_buster != null && IsInstanceValid(_buster))
		{
			_buster.MuzzleForwardOffset = profile.MuzzleForwardOffset;
			_buster.MuzzleHeightOffset = profile.MuzzleHeightOffset;
		}

		_cameraRig?.ApplyProfileLimits(
			profile.MinZoom,
			profile.MaxZoom,
			profile.DefaultZoom,
			profile.TargetOffsetY,
			profile.MinPitchDegrees,
			profile.MaxPitchDegrees);

		EnsurePlayerRydiaMaterial(profile.Mode);
		_lastRow7ActionState = -1;
		SyncStatsFromSheet();
	}

	private void EnsurePlayerRydiaMaterial(Game.ActiveControlMode mode)
	{
		try
		{
			string codename = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
			int seed = (codename.GetHashCode() ^ ((int)mode * 7919));
			var tags = new System.Collections.Generic.List<string> { "defender", mode.ToString().ToLowerInvariant(), codename.ToLowerInvariant() };
			var ctx = new ZoneVisualContext(seed, $"player_{mode}", tags, System.Array.Empty<string>());
			float gridRes = mode == Game.ActiveControlMode.Cube ? 6.0f : (mode == Game.ActiveControlMode.ShipCapsule ? 10.0f : 8.0f);
			var baseMat = PainterAdeptRydia.CreateVoxelSurfaceMaterial(ctx, useObjectSpace: true, gridRes: gridRes, cycleFps: 6.0f);
			if (baseMat != null)
			{
				_playerRydiaMat = baseMat.Duplicate() as ShaderMaterial ?? baseMat;
				_playerRydiaMat.SetShaderParameter("animate_row7", true);
				if (_bodyMesh != null && IsInstanceValid(_bodyMesh))
					_bodyMesh.MaterialOverride = _playerRydiaMat;
				if (_cubeVisual is MeshInstance3D cubeMi && IsInstanceValid(cubeMi))
					cubeMi.MaterialOverride = _playerRydiaMat;
			}
		}
		catch (System.Exception ex)
		{
			GD.PrintErr($"[PlayerAvatar] Rydia material init fallback: {ex.Message}");
		}
	}

	private void UpdateRow7ActionState(float horizSpeed, bool onFloor, bool isSliding)
	{
		if (_playerRydiaMat == null || !IsInstanceValid(_playerRydiaMat))
			return;

		int state;
		Color tint;
		float boost;

		if (_shootHoldSeconds >= 5.0f)
		{
			state = 6; // Defender beam overdrive
			tint = new Color(1.0f, 0.28f, 0.62f);
			boost = 3.0f;
		}
		else if (_shootHoldSeconds >= 1.7f)
		{
			state = 6; // Rapid-fire charge
			tint = new Color(1.0f, 0.78f, 0.22f);
			boost = 2.65f;
		}
		else if (_shootFlashTimer > 0f)
		{
			state = 5; // Shooting
			tint = new Color(1.0f, 0.90f, 0.35f);
			boost = 2.45f;
		}
		else if (!onFloor)
		{
			state = 3; // Jumping / airborne
			tint = new Color(0.28f, 0.92f, 1.0f);
			boost = 2.15f;
		}
		else if (isSliding)
		{
			state = 4; // Sliding
			tint = new Color(0.35f, 1.0f, 0.85f);
			boost = 1.95f;
		}
		else if (horizSpeed > MoveSpeed * 0.72f)
		{
			state = 2; // Running
			tint = new Color(0.42f, 0.98f, 0.56f);
			boost = 1.85f;
		}
		else if (horizSpeed > 0.5f)
		{
			state = 1; // Moving
			tint = new Color(0.40f, 0.82f, 1.0f);
			boost = 1.55f;
		}
		else
		{
			state = 0; // Idle
			tint = Colors.White;
			boost = 1.25f;
		}

		if (state == _lastRow7ActionState)
			return;
		_lastRow7ActionState = state;
		_playerRydiaMat.SetShaderParameter("row7_action_state", state);
		_playerRydiaMat.SetShaderParameter("row7_action_tint", tint);
		_playerRydiaMat.SetShaderParameter("row7_emissive_boost", boost);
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
		if (ActiveProfile?.Mode == Game.ActiveControlMode.ShipCapsule)
			JumpVelocity = (sheetJump > 0f ? sheetJump : 17.0f) * 1.5f;
		else if (sheetJump > 0f)
			JumpVelocity = sheetJump;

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

		bool shiftHeld = Input.IsKeyPressed(Key.Shift) ||
			(InputMap.HasAction("sprint") && Input.IsActionPressed("sprint"));
		bool isShipMode = ActiveProfile?.Mode == Game.ActiveControlMode.ShipCapsule;
		bool isHumanoidMode = ActiveProfile?.Mode == Game.ActiveControlMode.Humanoid;

		// Industry-standard walk-base calculation:
		// Humanoid walk = MoveSpeed (base 6.9, 20.7 with 3x boots); Shift sprint = 2x walk (13.8 / 41.4).
		float activeMoveSpeed = (isHumanoidMode && shiftHeld)
			? MoveSpeed * (ActiveProfile?.BoostMultiplier ?? 2.0f)
			: MoveSpeed;

		var velocity = Velocity;
		if (wish != Vector3.Zero)
			velocity = wish.Normalized() * activeMoveSpeed;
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

		// Ship mode: holding Shift hovers (arrests downward fall while keeping upward lift).
		if (isShipMode && shiftHeld && velocity.Y < 0f)
			velocity.Y = 0f;

		SetVelocity(velocity);
		_previousVerticalSpeed = System.MathF.Abs(Velocity.Y);
		MoveAndSlide();
		Game.RecordObstacleHit(this);

		if (_altFireCooldown > 0f) _altFireCooldown -= dt;
		if (_grenadeCooldown > 0f) _grenadeCooldown -= dt;
		if (_shootFlashTimer > 0f) _shootFlashTimer -= dt;

		// Prologue relic "Defender Beam Coil": hold LMB 1.7s -> rapid auto-fire, 5s -> long Defender laser bolts.
		if (!InputLocked && Input.IsActionPressed("shoot") &&
			(CharacterSheetManager.Instance?.HasRelicTag("relic:defender_beam_coil") ?? false))
		{
			_shootHoldSeconds += dt;
			if (_shootHoldSeconds >= 5.0f)
				PlayerShoot(configOverride: ShotConfig.DefenderBolt);
			else if (_shootHoldSeconds >= 1.7f)
				PlayerShoot(configOverride: ShotConfig.RapidBuster);
		}
		else
		{
			_shootHoldSeconds = 0f;
		}

		float horizSpeed = new Vector2(Velocity.X, Velocity.Z).Length();
		bool isSliding = IsOnFloor() && horizSpeed > 1.5f && wish == Vector3.Zero;
		UpdateRow7ActionState(horizSpeed, IsOnFloor(), isSliding);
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

	/// <summary>Alternate fire mode (F): piercing heavy energy bolt via BusterEmitter.</summary>
	public bool PlayerAltFire()
	{
		AltFirePressed?.Invoke();
		if (_buster == null || _altFireCooldown > 0f)
			return false;
		if (!_buster.TryShoot(ShotConfig.AltFireBolt))
			return false;
		_altFireCooldown = ShotConfig.AltFireBolt.Cooldown;
		StarLight.Instance?.EmitAction("alt_fire_fired", "player_avatar", new System.Collections.Generic.Dictionary<string, string>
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
		if (_buster == null || _grenadeCooldown > 0f)
			return false;
		var cam = GetViewport()?.GetCamera3D();
		Vector3 baseDir = cam != null ? (-cam.GlobalBasis.Z).Normalized() : (-GlobalBasis.Z).Normalized();
		Vector3 lobDir = (baseDir + Vector3.Up * 0.42f).Normalized();
		if (!_buster.TryShoot(ShotConfig.GrenadeLob, lobDir))
			return false;
		_grenadeCooldown = ShotConfig.GrenadeLob.Cooldown;
		StarLight.Instance?.EmitAction("grenade_fired", "player_avatar", new System.Collections.Generic.Dictionary<string, string>
		{
			["mode"] = ActiveProfile?.Mode.ToString() ?? "Humanoid",
			["shot_id"] = ShotConfig.GrenadeLob.Id
		});
		return true;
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
