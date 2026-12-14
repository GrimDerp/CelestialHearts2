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
	private int _storySeed;
	private bool _introDone;

	// Orbit camera: right-mouse drag circles the target. Yaw/pitch are radians,
	// pitch clamped so we never dive under the floor or stare from god-view.
	private CharacterSheetPanel _sheetPanel;
	private bool _orbiting;
	private Node3D _orbitRig;
	private Node3D _orbitPitchNode;
	private const float OrbitRadius = 14f;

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

		// Orbit rig: yaw node > pitch node > spring arm > camera. The camera's scene
		// transform is the house angle (0,6,-10), so the rig starts there and the first
		// frame is a no-op. Right-mouse drag owns the look while held.
		_orbitRig = new Node3D { Name = "OrbitRig" };
		_orbitPitchNode = new Node3D { Name = "OrbitPitch" };
		var springArm = new SpringArm3D
		{
			Name = "SpringArm",
			SpringLength = OrbitRadius,
			Margin = 0.5f,
			Shape = new SphereShape3D { Radius = 0.25f },
		};
		springArm.AddExcludedObject(_avatar.GetRid());
		_orbitPitchNode.AddChild(springArm);
		springArm.AddChild(_camera);
		_orbitRig.AddChild(_orbitPitchNode);
		AddChild(_orbitRig);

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

		StarfallIntro.Run(this, _ship, new Vector3(6f, 90f, -12f), new Vector3(4f, 4.5f, -6f), 2.2f, OnLanded);
	}

	private void PlaceMarker(string name, string kind, Vector3 position)
	{
		var marker = new ZoneMarker { Name = name, MarkerKind = kind };
		marker.Position = position;
		marker.Entered += OnMarkerEntered;
		AddChild(marker);
	}

	private void OnLanded()
	{
		if (_introDone)
			return;
		_introDone = true;

		var lines = LandingNarrative.ResolveLandingLines(_storySeed);
		string first = lines.Count > 0 ? lines[0] : "The outcrop is yours, for now.";
		_statusLabel.Text = first + "  [WASD move / Space jump / E interact]";

		_avatar.Position = new Vector3(0f, 5.0f, 0f);
		_avatar.Visible = true;

		SetStreamTarget(_avatar);

		// The GM notices the landing: one line through the blackboard, shown on the HUD.
		_youEntity.Say("Touchdown clean. The outcrop is quiet, but it's watching.");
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

		Vector3 target = _introDone && _avatar != null ? _avatar.Position : _ship.Position;

		// The rig owns the look: yaw node spins, pitch node tilts, spring arm keeps the
		// camera out of geometry. Movement reads the rig's yaw so holding right-mouse
		// re-aims the pilot without touching the camera math.
		if (_orbiting)
		{
			// GetLastMouseVelocity is the per-frame mouse delta in 4.7; no GetMouseMotion here.
			var motion = Input.GetLastMouseVelocity();
			float yaw = _orbitRig.Rotation.Y - (float)motion.X * 0.003f;
			float pitch = Mathf.Clamp(_orbitPitchNode.Rotation.X + (float)motion.Y * 0.003f, -1.2f, 0.45f);
			_orbitRig.Rotation = new Vector3(0, yaw, 0);
			_orbitPitchNode.Rotation = new Vector3(pitch, 0, 0);
		}

		// Follow: the rig chases the target at a fixed radius; the spring arm handles walls.
		_orbitRig.Position = _orbitRig.Position.Lerp(target + new Vector3(0f, 2f, 0f), delta * 4f);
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

		// Right-mouse drag = orbit. Release anywhere ends the drag, not just on the button.
		if (@event is InputEventMouseButton mb)
		{
			if (mb.ButtonIndex == MouseButton.Right)
				_orbiting = mb.Pressed;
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
