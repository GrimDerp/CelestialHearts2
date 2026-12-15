using Godot;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Systems.Entities;
using CelestialHearts2.Systems.SpitefulCartography;
using CelestialHearts2.Systems.TerminalGui;
using CelestialHearts2.Systems.WorldBoot;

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

	// Camera director: Intro (watch the drop) -> Handoff (pass the ship, descend)
	// -> Gameplay (over-the-shoulder rig). The cinematic camera is a sibling of the
	// rig's camera so the handoff is a clean Current swap, not a transform fight.
	private enum CamMode { Intro, Handoff, Gameplay }
	private CamMode _camMode = CamMode.Intro;
	private float _camTimer;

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
	private static readonly Vector3 ShipDropEnd = new(4f, 4.5f, -6f);
	private static readonly Vector3 IntroCamAnchor = new(4f, 2.5f, -18f);
	private static readonly Vector3 HandoffWaypoint = new(9f, 12f, -6f);
	private static readonly Vector3 GameplayRigPos = new(4f, 7f, -13f);

	private SpitefulCartographer _cartographer;
	private SkylineScatter _scatter;
	private PlayerEntity _playerEntity;
	private YouEntity _youEntity;

	public override void _Ready()
	{
		_cartographer = new SpitefulCartographer();
		AddChild(_cartographer);

		TerminalUi.AddCrtOverlay(this);

		BootWorld();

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

		_camera = GetNode<Camera3D>("Camera3D");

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
		_springArm.AddExcludedObject(_avatar.GetRid());
		_orbitPitchNode.AddChild(_springArm);
		// The camera sits at the arm's full length; SpringArm pulls it in on geometry.
		_camera.Position = new Vector3(0f, 0f, OrbitRadius);
		_springArm.AddChild(_camera);
		_orbitRig.AddChild(_orbitPitchNode);
		AddChild(_orbitRig);

		// Start the rig at the camera's house angle (0,6,-10) so the first frame is a
		// no-op; from there it chases whatever SetStreamTarget points it at.
		_orbitRig.Position = new Vector3(0f, 6f, -10f);

		GetTree().Paused = false;
	}

	private void BootWorld()
	{
		_storySeed = LandingNarrative.StorySeedFromWorld(ZoneManager.Instance.WorldSeed);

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

		// Sky and skyline: the starfield dome renders unshaded, the scatter pool
		// seeds beacons per grid cell around whoever is streaming.
		var skybox = StarfieldSkybox.Create(ZoneManager.Instance.WorldSeed, ZoneManager.Instance.CurrentZone.Id);
		AddChild(skybox);

		var scatter = new SkylineScatter { Name = "SkylineScatter" };
		AddChild(scatter);
		_scatter = scatter;

		SetStreamTarget(_ship);

		var hudLayer = new CanvasLayer { Name = "HudLayer", Layer = 5 };
		_statusLabel = new Label
		{
			Name = "StatusLabel",
			Text = "Starfall in progress...",
			Position = new Vector2(16, 16),
			Size = new Vector2(800, 32)
		};
		hudLayer.AddChild(_statusLabel);
		AddChild(hudLayer);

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
		_statusLabel.Text = first + "  [WASD move / Space jump / E interact]";

		// The pilot steps out where the ship came to rest; the ship stays put as a dock.
		_avatar.Position = _ship.Position + new Vector3(3f, 4f, 2f);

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
		_cinematicCamera.Current = false;
		_camera.Current = true;
		_camMode = CamMode.Gameplay;

		// Hatch opens: pilot is visible, physics wakes, input unlocks.
		_avatar.Visible = true;
		_avatar.SetPhysicsProcess(true);
		_avatar.InputLocked = false;
		_statusLabel.Text = "[MMB hold: look / RMB hold: look+move / WASD move / Space jump]";
	}

	private void OnGmSpoke(string line)
	{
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

		UpdateCamera((float)delta);
	}

	private void UpdateCamera(float delta)
	{
		if (_camera == null || _ship == null)
			return;

		switch (_camMode)
		{
			case CamMode.Intro:
				UpdateIntroCamera(delta);
				break;
			case CamMode.Handoff:
				UpdateHandoffCamera(delta);
				break;
			default:
				UpdateGameplayCamera(delta);
				break;
		}
	}

	private void UpdateIntroCamera(float delta)
	{
		_camTimer += delta;
		float t = Mathf.Clamp(_camTimer / 5f, 0f, 1f);

		// Ease-out sine: fast out of the sky, gentle settle onto the pad.
		float e = 1f - Mathf.Cos(t * Mathf.Pi * 0.5f);
		_ship.Position = ShipDropStart.Lerp(ShipDropEnd, e);

		// Fixed low anchor: as the ship falls from y=90 the look vector tilts up and
		// tracks it down - "watching the ship drop in".
		_cinematicCamera.GlobalPosition = IntroCamAnchor;
		_cinematicCamera.LookAtFromPosition(IntroCamAnchor, _ship.Position, Vector3.Up);

		if (_camTimer >= 5f)
		{
			_camMode = CamMode.Handoff;
			_camTimer = 0f;
			OnShipLanded();
		}
	}

	private void UpdateHandoffCamera(float delta)
	{
		_camTimer += delta;
		float t = Mathf.Clamp(_camTimer / 5f, 0f, 1f);

		// Two-segment arc: anchor -> waypoint (past the ship) -> rig end pose.
		Vector3 p;
		if (t < 0.5f)
			p = IntroCamAnchor.Lerp(HandoffWaypoint, SmoothStep(t * 2f));
		else
			p = HandoffWaypoint.Lerp(GameplayRigPos, SmoothStep((t - 0.5f) * 2f));

		// Look target eases from the ship to where the pilot will stand.
		Vector3 lookTarget = _ship.Position.Lerp(_avatar.Position, t);
		_cinematicCamera.GlobalPosition = p;
		_cinematicCamera.LookAtFromPosition(p, lookTarget, Vector3.Up);

		if (_camTimer >= 5f)
			StartHandoffTween();
	}

	private void UpdateGameplayCamera(float delta)
	{
		Vector3 target = _avatar.Position;

		// The rig owns the look: yaw node spins, pitch node tilts, spring arm keeps the
		// camera out of geometry. Both mouse modes read the same per-frame delta.
		Vector2 motion = Vector2.Zero;
		bool looking = (_lookOnly || _lookMove) && !_sheetPanel.IsOpen;
		if (looking)
		{
			// GetLastMouseVelocity is the per-frame mouse delta in 4.7; no GetMouseMotion here.
			motion = Input.GetLastMouseVelocity();
			float yaw = _orbitRig.Rotation.Y - (float)motion.X * 0.003f;
			float pitch = Mathf.Clamp(_orbitPitchNode.Rotation.X + (float)motion.Y * 0.003f, -1.2f, 0.45f);
			_orbitRig.Rotation = new Vector3(0f, yaw, 0f);
			_orbitPitchNode.Rotation = new Vector3(pitch, 0f, 0f);
		}

		if (_lookMove)
		{
			// Mouselook-to-move: constant forward advance while held; horizontal mouse
			// motion feeds a decaying strafe so pointing right drifts you right.
			_strafeAccum += (float)motion.X * 0.004f;
			_strafeAccum *= Mathf.Exp(-6f * delta);
			// The rig is a yaw-only node, so its basis turns the wish into world space.
			_avatar.MouseWish = _orbitRig.GlobalBasis * new Vector3(Mathf.Clamp(_strafeAccum, -1f, 1f), 0f, 1f);
		}
		else
		{
			_strafeAccum = 0f;
			_avatar.MouseWish = Vector3.Zero;
		}

		// Follow: the rig chases the target at a fixed radius; the spring arm handles walls.
		_orbitRig.Position = _orbitRig.Position.Lerp(target + new Vector3(0f, 2f, 0f), delta * 4f);
	}

	private static float SmoothStep(float t) => t * t * (3f - 2f * t);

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

		// Look modes are hold-driven: middle = look only, right = look + move.
		// Release anywhere ends the mode, not just on the button.
		if (@event is InputEventMouseButton mb)
		{
			if (mb.ButtonIndex == MouseButton.Middle)
				_lookOnly = mb.Pressed;
			else if (mb.ButtonIndex == MouseButton.Right)
				_lookMove = mb.Pressed;
		}
	}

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
}
