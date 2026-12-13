using Godot;
using CelestialHearts2.Autoloads;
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

	public override void _Ready()
	{
		var cartographer = new SpitefulCartographer();
		AddChild(cartographer);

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
	}

	private void OnInteractPressed()
	{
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

		// TEMP DEBUG: verify landing. Remove after verification.
		if ((int)(Time.GetTicksMsec() / 1000) % 2 == 0 && _avatar != null)
			GD.Print($"[debug] avatarY={_avatar.Position.Y:F2} onFloor={_avatar.IsOnFloor()} introDone={_introDone}");

		if (Time.GetTicksMsec() < 500 && GetNodeOrNull<StaticBody3D>("SpitefulCartographer") != null)
		{
			var cart = GetNode<Node3D>("SpitefulCartographer");
			foreach (var child in cart.GetChildren())
			{
				if (child is StaticBody3D sb)
				{
					var cs = sb.GetChild(0) as CollisionShape3D;
					bool isHm = cs.Shape is HeightMapShape3D;
					int mapCount = isHm ? ((HeightMapShape3D)cs.Shape).MapData.Length : -1;
					float maxH = isHm ? ((HeightMapShape3D)cs.Shape).GetMaxHeight() : -1f;
					GD.Print($"[debug] body={sb.Name} inTree={sb.IsInsideTree()} layer={sb.CollisionLayer} mask={sb.CollisionMask} shapeNull={cs.Shape == null} mapCount={mapCount} maxH={maxH:F2}");
				}
			}
		}
	}

	private void UpdateCamera(float delta)
	{
		if (_camera == null || _ship == null)
			return;

		Vector3 target = _introDone && _avatar != null ? _avatar.Position : _ship.Position;
		Vector3 desired = target + new Vector3(0f, 6f, -10f);
		_camera.Position = _camera.Position.Lerp(desired, delta * 4f);
		_camera.LookAt(target + new Vector3(0f, 1f, 0f), Vector3.Up);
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
		if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
			TogglePause();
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
