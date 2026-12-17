using Godot;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Systems.Entities;
using CelestialHearts2.Systems.SpitefulCartography;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Tracery;
using CelestialHearts2.Systems.Zones;
using CelestialHearts2.Systems.TerminalGui;
using CelestialHearts2.Systems.WorldBoot;
using System.Text;

public partial class Game : Node3D
{
	private CanvasLayer _pauseLayer;
	private PanelContainer _pausePanel;
	private float _playtimeSeconds;
	private MeshInstance3D _ship;
	private PlayerAvatar _avatar;
	private Label _statusLabel;
	private Camera3D _camera;
	private Camera3D _cinematicCamera;
	private int _storySeed;
	private bool _introDone;

	// Starfall state machine: Orbit → Intro (drop) → Handoff → Gameplay
	private enum StarfallState { Orbit, Intro, Handoff, Gameplay }
	private StarfallState _starfallState = StarfallState.Orbit;

	private CharacterSheetPanel _sheetPanel;
	private bool _lookOnly;   // middle-mouse held: camera rotates, pilot holds position
	private bool _lookMove;  // right-mouse held: look AND the pilot advances where you point
	private float _strafeAccum;
	private Node3D _orbitRig;
	private Node3D _orbitPitchNode;
	private SpringArm3D _springArm;
	private const float OrbitRadius = 6f;

	// Intro keyframes: ship drop start/end, camera anchor, arc waypoint, rig end pose.
	private static readonly Vector3 ShipDropStart = new(6f, 90f, -12f);
	private static readonly Vector3 ShipDropEndBase = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y
	private static readonly Vector3 IntroCamAnchorBase = new(4f, 0f, -18f);
	private static readonly Vector3 HandoffWaypointBase = new(9f, 0f, -6f);
	private static readonly Vector3 GameplayRigPosBase = new(4f, 0f, -13f);

	/// <summary>Mutable camera anchor positions (Y set dynamically from terrain).</summary>
	private Vector3 IntroCamAnchor = new(4f, 28.5f, -18f);
	private Vector3 HandoffWaypoint = new(9f, 36f, -6f);
	private Vector3 GameplayRigPos = new(4f, 31f, -13f);

	/// <summary>Terrain-aware ship landing position (Y set after world boot).</summary>
	private static Vector3 ShipDropEnd = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y

	/// <summary>Avatar spawn offset from ship position (head height above terrain).</summary>
	private static readonly Vector3 AvatarSpawnOffset = new(3f, 24.0f, 2f); // +2.5f clearance like intro camera

	/// <summary>Get terrain height at X/Z using a downward raycast from the camera rig position.</summary>
	private float GetTerrainHeightAt(float x, float z)
	{
		var spaceState = GetWorld3D().DirectSpaceState;
		var query = PhysicsRayQueryParameters3D.Create(
			new Vector3(x, 200f, z),
			new Vector3(x, -100f, z)
		);
		var result = spaceState.IntersectRay(query);
		if (result.Count > 0 && result.ContainsKey("position"))
			return ((Vector3)result["position"]).Y;
		return 24f;
	}

	/// <summary>Initialize camera anchors with terrain-aware heights after world boot.</summary>
	private void SetupCameraAnchors()
	{
		if (_cartographer == null || _scatter == null) return;

		// Query terrain height at anchor positions and set Y accordingly
		float introHeight = GetTerrainHeightAt(IntroCamAnchorBase.X, IntroCamAnchorBase.Z);
		IntroCamAnchor = new Vector3(IntroCamAnchorBase.X, introHeight + 2.5f, IntroCamAnchorBase.Z);

		float waypointHeight = GetTerrainHeightAt(HandoffWaypointBase.X, HandoffWaypointBase.Z);
		HandoffWaypoint = new Vector3(HandoffWaypointBase.X, waypointHeight + 12f, HandoffWaypointBase.Z);

		float rigHeight = GetTerrainHeightAt(GameplayRigPosBase.X, GameplayRigPosBase.Z);
		GameplayRigPos = new Vector3(GameplayRigPosBase.X, rigHeight + 7f, GameplayRigPosBase.Z);

		// Snap ship landing to terrain surface
		float groundY = GetTerrainHeightAt(ShipDropEndBase.X, ShipDropEndBase.Z);
		ShipDropEnd = new Vector3(ShipDropEndBase.X, groundY + 0.5f, ShipDropEndBase.Z);

		GD.Print($"[Camera Anchors] Intro: {IntroCamAnchor}, Handoff: {HandoffWaypoint}, Rig: {GameplayRigPos}");
		GD.Print($"[Ship Landing] Terrain-aware drop at Y={ShipDropEnd.Y:F1}");
	}

	// Starfall timing: 12s orbit → ship spawn at Y=400 → camera magnet on visible entry (Y=350)
	private const float OrbitDuration = 24.0f; // Slow, high vulture circle
	private const float IntroDuration = 5.0f;
	private const float HandoffDuration = 5.0f;
	private const float ShipSpawnHeight = 400.0f;
	private const float SkyboxEntryY = 350.0f;

	// GM status update timer: triggers cryptic hints every ~4s during Starfall
	private const float GmUpdateInterval = 4.0f;

	// Starfall sequence state tracking
	private float _starfallTimer;
	private bool _shipSpawned = false;
	private bool _cameraLockedToShip = false;

	// Camera timer for handoff arc
	private float _camTimer;

	// GM status messages for cryptic hints during Starfall
	private static readonly string[] GmStatusMessages = {
		"System integrity: nominal",
		"Navigation protocols engaged",
		"Target acquisition: pending",
		"Atmospheric entry imminent"
	};
	private float _gmUpdateTimer;
	private int _gmUpdateCount;

	private SpitefulCartographer _cartographer;

	/// <summary>Initialize world boot sequence: cartographer, scatter, zones</summary>
	public static void BootWorld()
	{
		// Placeholder for future world initialization logic
	}
	private SkylineScatter _scatter;
	private PlayerEntity _playerEntity;
	private YouEntity _youEntity;

	public override void _Ready()
	{
		_cartographer = new SpitefulCartographer();
		AddChild(_cartographer);

		TerminalUi.AddCrtOverlay(this);

		BootWorld();

		// Setup camera anchors with terrain-aware heights after world boot
		SetupCameraAnchors();

		_pauseLayer = GetNode<CanvasLayer>("PauseLayer");
		_pausePanel = GetNode<PanelContainer>("PauseLayer/VBox/PausePanel");
		_pausePanel.Visible = false;
		_pauseLayer.ProcessMode = Node.ProcessModeEnum.Always;
		TerminalUi.ApplyTheme(_pausePanel);

		Button resumeButton = GetNode<Button>("PauseLayer/VBox/PausePanel/VBox/ResumeButton");
		Button saveButton = GetNode<Button>("PauseLayer/VBox/PausePanel/VBox/SaveButton");
		Button optionsButton = GetNode<Button>("PauseLayer/VBox/PausePanel/VBox/PauseOptionsButton");
		Button mainMenuButton = GetNode<Button>("PauseLayer/VBox/PausePanel/VBox/MainMenuButton");
		Button quitButton = GetNode<Button>("PauseLayer/VBox/PausePanel/VBox/QuitButton");

		resumeButton.Pressed += OnResumePressed;
		saveButton.Pressed += OnSavePressed;
		optionsButton.Pressed += OnSettingsPressed;
		mainMenuButton.Pressed += OnMainMenuPressed;
		quitButton.Pressed += OnQuitPressed;

		// Get existing Camera3D from scene (for gameplay rig) BEFORE creating orbit rig
		_camera = GetNode<Camera3D>("Camera3D");
		if (_camera == null)
		{
			GD.Print("[Game] Camera3D node not found in scene tree!");
		}

		// Cinematic camera: sibling of the rig, Current from frame one. It watches the
		// drop from a low anchor so the look vector tilts up at the ship and tracks it
		// down; on landing it arcs past the ship into the rig's end pose.
		_cinematicCamera = new Camera3D { Name = "CinematicCamera", Current = true };
		AddChild(_cinematicCamera);
		_cinematicCamera.GlobalPosition = IntroCamAnchor;
		_cinematicCamera.LookAtFromPosition(IntroCamAnchor, ShipDropStart, Vector3.Up);

		// Orbit rig: yaw node > pitch node > spring arm > camera. The cinematic
		// camera owns the first ~10 seconds; after handoff this rig does the look.
		_orbitRig = new Node3D { Name = "OrbitRig" };
		_orbitPitchNode = new Node3D { Name = "OrbitPitch" };
		_springArm = new SpringArm3D
		{
			Name = "SpringArm",
			SpringLength = OrbitRadius,
			Margin = 0.5f,
			Shape = new SphereShape3D { Radius = 0.25f },
		};
		_orbitPitchNode.AddChild(_springArm);
		// The camera sits at the arm's full length; SpringArm pulls it in on geometry.
		_camera.Reparent(_springArm); // Use Reparent to avoid "already has a parent" error
		_camera.Position = new Vector3(0f, 0f, OrbitRadius);
		_orbitRig.AddChild(_orbitPitchNode);
		AddChild(_orbitRig);

		// Start the rig at the intro anchor so the orbit begins from there (for gameplay fallback)
		_orbitRig.Position = IntroCamAnchor;

		Ready_StarfallSetup();

		SpawnInitialChunks();
		StartOrbitSequence();

		LogCameraState();
	}

	private void Ready_StarfallSetup()
	{
		var shipBody = new BoxMesh();
		shipBody.Size = new Vector3(2f, 1f, 4f);
		_ship = new MeshInstance3D { Name = "PlayerShip", Mesh = shipBody };
		AddChild(_ship);

		_avatar = new PlayerAvatar { Name = "PlayerAvatar" };
		AddChild(_avatar);
		_avatar.InteractPressed += OnInteractPressed;

		// Pilot stays in the hatch until the handoff lands: no visuals, no physics.
		_avatar.Visible = false;
		_avatar.SetPhysicsProcess(false);
		_avatar.InputLocked = true;

		// The Player as an entity: identity + subsystem bridges. The avatar is the body,
		// the entity is the "who". Inventory/craft/music route through their sources of truth.
		_playerEntity = new PlayerEntity { Name = "PlayerEntity" };
		AddChild(_playerEntity);
		_playerEntity.Body = _avatar;

		// "You": the GM/AI presence, an in-world entity like any NPC. Stands near the dock
		// so the player can meet it; speaks through the blackboard, grants story tags.
		_youEntity = new YouEntity { Name = "YouEntity" };
		_youEntity.Position = new Vector3(2f, 1.5f, -4f);
		AddChild(_youEntity);
		_youEntity.Spoke += OnGmSpoke;

		// Sky and skyline: the starfield dome renders full of stars, the scatter pool
		// seeds beacons per grid cell around whoever is streaming.
		var skybox = StarfieldSkybox.Create(ZoneManager.Instance.WorldSeed, ZoneManager.Instance.CurrentZone.Id);
		AddChild(skybox);

		var scatter = new SkylineScatter { Name = "SkylineScatter" };
		AddChild(scatter);
		_scatter = scatter;

		// Setup camera anchors with terrain-aware heights after world boot
		SetupCameraAnchors();

		SetStreamTarget(_ship);

		var hudLayer = new CanvasLayer { Name = "HudLayer", Layer = 5 };

		// Pilot-and-ship sheet: one panel, three faces (Tab/I/C).
		var sheetLayer = new CanvasLayer { Name = "SheetLayer", Layer = 6 };
		_sheetPanel = CharacterSheetPanel.Create();
		sheetLayer.AddChild(_sheetPanel);
		AddChild(sheetLayer);
		// Modal ownership: while the sheet is open, the pilot sleeps (gravity still settles them).
		_sheetPanel.InputOwnershipChanged += locked => _avatar.InputLocked = locked;

		PlaceMarker("ShipDock", "ship_entry", new Vector3(4f, 4.5f, -6f));
		PlaceMarker("EastRidgeExit", "zone_exit", new Vector3(28f, 0.5f, 4f));
		PlaceMarker("NorthCragExit", "zone_exit", new Vector3(-10f, 0.5f, -24f));

		// Cinematic runs in UpdateCamera: ~5s watching the drop, ~5s passing it.
		_ship.Position = ShipDropStart;
	}

	private void PlaceMarker(string name, string kind, Vector3 position)
	{
		var marker = new ZoneMarker { Name = name, MarkerKind = kind };
		marker.Position = position;
		marker.Entered += OnMarkerEntered;
		AddChild(marker);
	}

	private void OnShipLanded()
	{
		if (_introDone)
			return;
		_introDone = true;

		var lines = LandingNarrative.ResolveLandingLines(_storySeed);
		string first = lines.Count > 0 ? lines[0] : "The outcrop is yours, for now.";
		if (_statusLabel != null)
			_statusLabel.Text = first + "  [WASD move / Space jump / E interact]";		// The pilot steps out where the ship came to rest; the ship stays put as a dock.
		// Ensure avatar is grounded at its actual spawn X/Z before enabling physics and showing it.
		float spawnX = _ship.Position.X + AvatarSpawnOffset.X;
		float spawnZ = _ship.Position.Z + AvatarSpawnOffset.Z;
		float landingHeight = GetTerrainHeightAt(spawnX, spawnZ);
		Vector3 spawnPos = new Vector3(spawnX, landingHeight + 1.5f, spawnZ);
		_avatar.GlobalPosition = spawnPos;
		_avatar.Velocity = Vector3.Zero;

		SetStreamTarget(_avatar);

		// The GM notices the landing: one line through the blackboard, shown on the HUD.
		_youEntity.Say("Touchdown clean. The outcrop is quiet, but it's watching.");
	}

	private void StartHandoffTween()
	{
		// Park the rig where the cinematic ends so the swap is seamless: behind the
		// pilot at head height, facing +Z toward the outcrop center.
		_orbitRig.Position = GameplayRigPos;
		_orbitRig.Rotation = new Vector3(0f, Mathf.Pi, 0f);
		_orbitPitchNode.Rotation = new Vector3(-0.25f, 0f, 0f);

		// Swing the cinematic camera into the rig camera's exact transform, then swap.
		var tween = CreateTween();
		tween.TweenProperty(_cinematicCamera, "global_transform", _camera.GlobalTransform, 1.0f)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
		tween.Chain().TweenCallback(Callable.From(FinishHandoff));
	}

	private void FinishHandoff()
	{
		if (_cinematicCamera == null || _camera == null)
			return;

		_cinematicCamera.Current = false;
		_camera.Current = true;

		// Hatch opens: pilot is visible, physics wakes, input unlocks.
		if (_avatar != null)
		{
			_avatar.Visible = true;
			_avatar.SetPhysicsProcess(true);
			_avatar.InputLocked = false;
			GD.Print($"[Handoff] Avatar: Visible={_avatar.Visible}, Physics={_avatar.IsPhysicsProcessing()}, InputLocked={_avatar.InputLocked}");

			// Snap rig to avatar head height with FF14-style over-the-shoulder offset
			_orbitRig.GlobalPosition = _avatar.GlobalPosition + new Vector3(0f, 1.6f, 0f);
			_orbitPitchNode.Position = new Vector3(0.75f, 0.25f, 0f);
			_springArm.SpringLength = OrbitRadius;
			_camera.Position = new Vector3(0f, 0f, OrbitRadius);
		}

		if (_statusLabel != null)
		{
			_statusLabel.Text = "[MMB hold: look / RMB hold: look+move / WASD move / Space jump]";
		}

		GD.Print($"[Handoff] Cinematic.Current=false, Gameplay.Current=true");
		_starfallState = StarfallState.Gameplay;
	}

	private void DeliverGmStatusMessage()
	{
		int idx = _gmUpdateCount % GmStatusMessages.Length;
		if (_statusLabel != null)
			_statusLabel.Text = "» " + GmStatusMessages[idx];
		_gmUpdateCount++;
	}

	private float SmoothStep(float t)
	{
		return t * (2f - t);
	}

	private void OnGmSpoke(string line)
	{
		if (WorldBlackboard.Instance != null)
			WorldBlackboard.Instance.SetFlag("gm_last_line", line);
		if (_statusLabel != null)
			_statusLabel.Text = "» " + line;
	}

	private void SetStreamTarget(Node3D target)
	{
		if (_cartographer != null)
			_cartographer.Target = target;
		if (_scatter != null)
			_scatter.Target = target;
	}

	private void OnInteractPressed()
	{
		// Nearest-entity interact: the GM is the only talkable presence so far.
		if (_youEntity != null && _avatar.GlobalPosition.DistanceTo(_youEntity.GlobalPosition) < 4f)
		{
			_youEntity.Say("Still here. Good. The ridge to the east has been asking about you.");
			return;
		}

		_statusLabel.Text = "Nothing to interact with here yet.";
	}

	private void OnMarkerEntered(Node3D body)
	{
		var marker = (ZoneMarker)body.GetParent();
		if (marker.MarkerKind == "ship_entry")
			_statusLabel.Text = "Ship dock reached. Boarding sequence lands in phase 2b.";
		else
			_statusLabel.Text = $"Approaching {marker.Name}. Zone transition lands in phase 2b.";
	}

	public override void _Process(double delta)
	{
		if (!GetTree().Paused)
			_playtimeSeconds += (float)delta;

		UpdateStarfallSequence((float)delta);
	}

	private void UpdateStarfallSequence(float delta)
	{
		switch (_starfallState)
		{
			case StarfallState.Orbit:
				UpdateOrbit(delta);
				break;
			case StarfallState.Intro:
				UpdateStarfallIntro(delta);
				break;
			case StarfallState.Handoff:
				UpdateStarfallHandoff(delta);
				break;
			case StarfallState.Gameplay:
				// Gameplay handled by existing camera logic
				UpdateGameplayCamera((float)delta);
				break;
		}

		// GM status updates: cryptic hints every ~4s during Starfall sequence
		_gmUpdateTimer += delta;
		if (_gmUpdateTimer >= GmUpdateInterval)
		{
			_gmUpdateTimer = 0.0f;
			DeliverGmStatusMessage();
		}
	}

	private void UpdateOrbit(float delta)
	{
		_starfallTimer += delta;

		// 6-second orbit around landing pad (centered on ShipDropEnd)
		if (_starfallTimer < OrbitDuration)
		{
			// Smooth, high vulture circle looking down at the landing pad
			float angle = _starfallTimer / OrbitDuration * Mathf.Pi * 2.0f;
			Vector3 orbitPos = new Vector3(
				ShipDropEnd.X + Mathf.Cos(angle) * 28f,
				ShipDropEnd.Y + 32f,
				ShipDropEnd.Z + Mathf.Sin(angle) * 28f
			);

			// Move cinematic camera along the orbit path
			if (_cinematicCamera != null)
			{
				_cinematicCamera.GlobalPosition = orbitPos;
				_cinematicCamera.LookAt(ShipDropEnd, Vector3.Up);
			}

			GD.Print($"[Starfall] Orbit pos: {orbitPos}, progress: {_starfallTimer:F1}s / {OrbitDuration}s");
		}
		else
		{
			// Transition to intro state
			_starfallState = StarfallState.Intro;
			_starfallTimer = 0.0f;
			GD.Print("[Starfall] Starting ship drop sequence");

			// Spawn ship at Y=400
			SpawnShip();
		}
	}

	private void UpdateStarfallIntro(float delta)
	{
		_starfallTimer += delta;

		if (!_shipSpawned)
		{
			SpawnShip();
			return;
		}

		GD.Print($"[Starfall] Intro: t={_starfallTimer:F2}s, shipY={_ship.GlobalPosition.Y:F1}");
		GD.Print($"[Starfall] Ship pos: {_ship.GlobalPosition}");
		GD.Print($"[Starfall] Cinematic cam current: {_cinematicCamera?.Current ?? false}");

		// Ship free-fall physics (5 seconds to land from Y=400)
		if (_starfallTimer < IntroDuration)
		{
			float t = _starfallTimer / IntroDuration;
			
			// Simple quadratic drop: y = H - 0.5*g*t^2, scaled for game feel
			float shipY = ShipSpawnHeight * (1.0f - t);
			_ship.GlobalPosition = new Vector3(_ship.GlobalPosition.X, shipY, _ship.GlobalPosition.Z);

			GD.Print($"[Starfall] Intro: t={t:F2}, shipY={shipY:F1}");

			// Camera follows ship during free-fall using cinematic camera
			if (_cinematicCamera != null)
			{
				GD.Print($"[Starfall] Cinematic cam: pos={_cinematicCamera.GlobalPosition}");
				_cinematicCamera.LookAtFromPosition(IntroCamAnchor, _ship.GlobalPosition, Vector3.Up);

				// Lock camera to ship when it enters skybox (Y=350)
				if (!_cameraLockedToShip && _ship.GlobalPosition.Y <= SkyboxEntryY)
				{
					LockCameraToShip();
				}
			}

			GD.Print($"[Starfall] Intro progress: {_starfallTimer:F1}s / {IntroDuration}s | Ship Y: {shipY:F1}");
		}
		else
		{
			// Snap ship to landing pad and spawn/ground the avatar
			_ship.GlobalPosition = ShipDropEnd;
			OnShipLanded();

			// Transition to handoff state
			_starfallState = StarfallState.Handoff;
			_starfallTimer = 0.0f;
			GD.Print("[Starfall] Starting camera handoff sequence");

			StartHandoffTween();
		}
	}

	private void UpdateStarfallHandoff(float delta)
	{
		// Driven by StartHandoffTween() which calls FinishHandoff() on completion.
	}

	private void UpdateGameplayCamera(float delta)
	{
		if (_camera == null || _avatar == null || _orbitRig == null || _orbitPitchNode == null)
			return;

		// Over-the-shoulder follow target (avatar head height)
		Vector3 followTarget = _avatar.GlobalPosition + new Vector3(0f, 1.6f, 0f);

		// The rig owns the look: yaw node spins, pitch node tilts, spring arm keeps the
		// camera out of geometry. Both mouse modes read the same per-frame delta.
		Vector2 motion = _lastMouseDelta;
		_lastMouseDelta = Vector2.Zero; // Reset after use
		bool looking = (_lookOnly || _lookMove) && !_sheetPanel.IsOpen;
		if (looking)
		{
			float yaw = _orbitRig.Rotation.Y - (float)motion.X * 0.003f;
			float pitch = Mathf.Clamp(_orbitPitchNode.Rotation.X + (float)motion.Y * 0.003f, -1.2f, 0.45f);
			_orbitRig.Rotation = new Vector3(0f, yaw, 0f);
			_orbitPitchNode.Rotation = new Vector3(pitch, 0f, 0f);
		}

		if (_lookMove)
		{
			_strafeAccum += (float)motion.X * 0.004f;
			_strafeAccum *= Mathf.Exp(-6f * delta);
			_avatar.MouseWish = _orbitRig.GlobalBasis * new Vector3(Mathf.Clamp(_strafeAccum, -1f, 1f), 0f, 1f);
		}
		else
		{
			_strafeAccum = 0f;
			_avatar.MouseWish = Vector3.Zero;
		}

		// Smoothly track the avatar head height
		_orbitRig.GlobalPosition = _orbitRig.GlobalPosition.Lerp(followTarget, delta * 10f);
	}

	private void OnResumePressed()
	{
		SetPause(false);
	}

	private void OnSavePressed()
	{
		SaveManager.Instance.SaveProgress(_playtimeSeconds);
		// Placeholder: show a "Game Saved" toast once UI polish lands.
	}

	private void OnSettingsPressed()
	{
		SceneManager.Instance.GoTo(SceneManager.SettingsMenuPath);
	}

	private void OnMainMenuPressed()
	{
		SceneManager.Instance.GoTo(SceneManager.MainMenuPath);
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		Vector2 mouseDelta = Vector2.Zero;

		if (@event is InputEventKey key && key.Pressed && !key.Echo)
		{
			switch (key.Keycode)
			{
				case Key.Escape:
					// Escape closes the sheet first (it's modal); only when no sheet is
					// open does it toggle the pause menu. Previously a bare TogglePause()
					// fired even with the sheet up, pausing the game behind an open panel.
					if (_sheetPanel != null && _sheetPanel.IsOpen)
						_sheetPanel.Close();
					else
						TogglePause();
					break;
				case Key.Tab:
					_sheetPanel.Toggle(CharacterSheetPanel.Face.Combined);
					break;
				case Key.I:
					_sheetPanel.Toggle(CharacterSheetPanel.Face.Inventory);
					break;
				case Key.C:
					_sheetPanel.Toggle(CharacterSheetPanel.Face.Sheet);
					break;
			}
		}

		// Look modes are hold-driven: left/middle = look only, right = look + move.
		if (@event is InputEventMouseButton mb)
		{
			if (mb.ButtonIndex == MouseButton.Middle || mb.ButtonIndex == MouseButton.Left)
				_lookOnly = mb.Pressed;
			else if (mb.ButtonIndex == MouseButton.Right)
				_lookMove = mb.Pressed;
			else if (mb.ButtonIndex == MouseButton.WheelUp && mb.Pressed && _springArm != null && _camera != null)
			{
				_springArm.SpringLength = Mathf.Clamp(_springArm.SpringLength - 0.5f, 2.5f, 12.0f);
				_camera.Position = new Vector3(0f, 0f, _springArm.SpringLength);
			}
			else if (mb.ButtonIndex == MouseButton.WheelDown && mb.Pressed && _springArm != null && _camera != null)
			{
				_springArm.SpringLength = Mathf.Clamp(_springArm.SpringLength + 0.5f, 2.5f, 12.0f);
				_camera.Position = new Vector3(0f, 0f, _springArm.SpringLength);
			}

			if (_starfallState == StarfallState.Gameplay && (_sheetPanel == null || !_sheetPanel.IsOpen))
			{
				Input.MouseMode = (_lookOnly || _lookMove)
					? Input.MouseModeEnum.Captured
					: Input.MouseModeEnum.Visible;
			}
		}

		// Accumulate mouse motion deltas for reliable camera rotation
		if (@event is InputEventMouseMotion mm && (_lookOnly || _lookMove))
		{
			_lastMouseDelta += mm.Relative;
		}
	}

	private Vector2 _lastMouseDelta;

	private void TogglePause()
	{
		bool paused = !_pausePanel.Visible;
		SetPause(paused);
		_pausePanel.Visible = paused;
		if (paused)
			GetNode<Button>("PauseLayer/VBox/PausePanel/VBox/ResumeButton").GrabFocus();
	}

	private void SetPause(bool paused)
	{
		GetTree().Paused = paused;
	}

	// Log camera state for MCP inspection
	public void LogCameraState()
	{
		var sb = new StringBuilder();
		sb.AppendLine($"[Camera State] Starfall: {_starfallState}");
		sb.AppendLine($"Intro Camera Valid: {IsIntroCameraValid()}");
		sb.AppendLine($"Gameplay Rig Active: {IsGameplayRigActive()}");
		sb.AppendLine($"Handoff Complete: {IsHandoffComplete()}");
		if (_cinematicCamera != null)
			sb.AppendLine($"Cinematic Pos: {_cinematicCamera.GlobalPosition} | Rot: {_cinematicCamera.Rotation}");
		if (_camera != null)
			sb.AppendLine($"Gameplay Camera Pos: {_camera.GlobalPosition}");
		sb.AppendLine($"Orbit Rig Pos: {_orbitRig?.GlobalPosition ?? Vector3.Zero}");
		GD.Print(sb.ToString());
	}

	public bool IsIntroCameraValid() => _cinematicCamera != null && _cinematicCamera.Current == true;
	public bool IsGameplayRigActive() => _camera != null && _orbitRig != null && _springArm != null;
	public bool IsHandoffComplete() => _starfallState == StarfallState.Gameplay && _introDone;

	// Trigger Starfall landing sequence: cinematic camera locks onto ship, then proceeds with drop + handoff
	public void OnNewGame()
	{
		if (_cinematicCamera == null || _ship == null) return;

		GD.Print("[Game] Starting new game - resetting state machine");

		// Reset state machine
		_starfallState = StarfallState.Orbit;
		_starfallTimer = 0.0f;
		_shipSpawned = false;
		_cameraLockedToShip = false;
		_gmUpdateTimer = 0.0f;
		_gmUpdateCount = 0;

		// Start orbit sequence (6s - slowed down by half)
		SpawnInitialChunks();
		StartOrbitSequence();
	}

	// Spawn initial terrain chunks around ship drop location (1 central + 6 surrounding)
	private void SpawnInitialChunks()
	{
		if (_cartographer == null || _scatter == null) return;

		GD.Print("[Game] Spawning initial terrain chunks");

		// Ship drop end position determines the "central" chunk
		Vector3 shipPos = ShipDropEnd; // (4f, 4.5f, -6f)
		float chunkSize = _cartographer.ChunkGridSize * _cartographer.ChunkCellSize; // 64

		// Calculate central cell coordinates
		int centerX = Mathf.FloorToInt(shipPos.X / chunkSize + 0.5f);
		int centerZ = Mathf.FloorToInt(shipPos.Z / chunkSize + 0.5f);

		// Spawn central chunk (0,0) and all 8 surrounding chunks (3x3 grid)
		Vector2I[] initialCells = new Vector2I[] {
			new Vector2I(centerX, centerZ),           // Central
			new Vector2I(centerX + 1, centerZ),       // East
			new Vector2I(centerX - 1, centerZ),       // West
			new Vector2I(centerX, centerZ + 1),       // South (Z+)
			new Vector2I(centerX, centerZ - 1),       // North (Z-)
			new Vector2I(centerX + 1, centerZ + 1),   // Southeast
			new Vector2I(centerX - 1, centerZ - 1),   // Northwest
			new Vector2I(centerX + 1, centerZ - 1),   // Northeast
			new Vector2I(centerX - 1, centerZ + 1)    // Southwest
		};

		string gmLine = WorldBlackboard.Instance != null ? WorldBlackboard.Instance.GetFlag("gm_last_line", "") : "";
		string weaveTag = ZoneManager.AetherWeave != null ? ZoneManager.AetherWeave.GetHashCode().ToString() : "0";

		// Forge and spawn each chunk with Tracery + AetherWeave + GM-modulated seed
		foreach (var cell in initialCells)
		{
			int cellSeed = TracerySeedRegistry.Derive(_cartographer._terrainBaseSeed, $"cell:{cell.X}:{cell.Y}:gm:{gmLine.GetHashCode()}:aw:{weaveTag}");
			var data = LithoForgeBasalt.Forge(cellSeed, _cartographer.ChunkGridSize, _cartographer.ChunkCellSize, padRadius: 12f);
			_cartographer.SpawnChunk(cell, data);
		}

		GD.Print($"[Game] Spawned {initialCells.Length} initial chunks around ship drop");
	}

	// Trigger camera state logging (for MCP inspection or debugging)
	public void InspectCameras() => LogCameraState();

	// Start 12-second orbit around landing pad before ship spawn
	private void StartOrbitSequence()
	{
		_starfallTimer = 0.0f;
		_orbitRig.Position = GameplayRigPos; // Start at gameplay position for smooth orbit
		GD.Print("[Starfall] Orbit sequence started");
	}

	// Spawn ship at Y=400 and begin free-fall
	private void SpawnShip()
	{
		if (_shipSpawned) return;
		_shipSpawned = true;

		// Position ship above landing pad
		_ship.GlobalPosition = new Vector3(ShipDropStart.X, ShipSpawnHeight, ShipDropStart.Z);
		_ship.Visible = true;

		// Start free-fall physics (apply gravity)
		_ship.SetPhysicsProcess(true);

		GD.Print("[Starfall] Ship spawned at Y=" + ShipSpawnHeight);
		GD.Print($"[Ship Spawn] Ship position: {_ship.GlobalPosition}");
		GD.Print($"[Ship Spawn] Starfall state: {_starfallState}");
		GD.Print($"[Ship Spawn] Cinematic camera current: {_cinematicCamera?.Current ?? false}");
	}

	// Camera magnet: lock onto ship when it enters skybox (Y=350)
	private void LockCameraToShip()
	{
		if (_cameraLockedToShip || _ship == null) return;

		_cameraLockedToShip = true;
		GD.Print("[Starfall] Camera locked to ship at Y=" + _ship.GlobalPosition.Y);

		// Smoothly transition camera lookAt to follow ship
		_cinematicCamera.LookAtFromPosition(IntroCamAnchor, _ship.GlobalPosition, Vector3.Up);
	}
}
