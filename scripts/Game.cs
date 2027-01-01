using Godot;
using CelestialHearts.Combat;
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
using System.Collections.Generic;

public partial class Game : Node3D
{
	public CanvasLayer _pauseLayer;
	public PanelContainer _pausePanel;
	public float _playtimeSeconds;
	public MeshInstance3D _ship;
	public PlayerAvatar _avatar;
	public Label _statusLabel;
	public Camera3D _camera;
	public Camera3D _cinematicCamera;
	public int _storySeed;
	public bool _introDone;
	public ITargetable _currentTarget;
	public ITargetable CurrentTarget => _currentTarget;
	private CanvasLayer _unitFrameLayer;
	private CelestialHearts2.Ui.Hud.UnitFrame _selfUnitFrame;
	private CelestialHearts2.Ui.Hud.UnitFrame _targetUnitFrame; 
	public GameEntity PlayerIdentity => _playerEntity?.Identity;

	/// <summary>Last non-floor collider hit by any active controller (shown on F9 deck).</summary>
	private StarShipEvolutionDriver _evolutionDriver;

	public int UnlockedFidelityTier => _evolutionDriver?.UnlockedTier ?? 0;
	public int EffectiveFidelityTier => _evolutionDriver?.EffectiveTier ?? 0;

	public void SetFidelityTier(int tier)
	{
		EnsureEvolutionDriver();
		_evolutionDriver.SetUnlockedTier(tier, StarLight.Instance);
		SaveManager.Instance?.SetUnlockedFidelityTier(_evolutionDriver.UnlockedTier);
		SyncFidelityVisuals(_evolutionDriver.EffectiveTier, isDamageRevert: false);
	}

	public void UpdatePlayerHealthRatio(float hpRatio)
	{
		EnsureEvolutionDriver();
		_evolutionDriver.UpdateHealthRatio(hpRatio, StarLight.Instance);
	}

	private void EnsureEvolutionDriver()
	{
		if (_evolutionDriver != null && IsInstanceValid(_evolutionDriver))
			return;
		_evolutionDriver = new StarShipEvolutionDriver { Name = "PlayerFidelityDriver" };
		_evolutionDriver.EffectiveTierChanged += (_, nextTier, isRevert) => SyncFidelityVisuals(nextTier, isRevert);
		AddChild(_evolutionDriver);
	}

	private void SyncFidelityVisuals(int effectiveTier, bool isDamageRevert)
	{
		if (_avatar != null && IsInstanceValid(_avatar) && _avatar.GetNodeOrNull<MmoPlayerController>("MmoPlayerController") is MmoPlayerController mmo)
			mmo.ApplyFidelityTier(effectiveTier, isDamageRevert);

		float gridRes = StarShipEvolutionDriver.GridResForTier(effectiveTier);
		if (_activeShipHull != null && IsInstanceValid(_activeShipHull))
		{
			foreach (Node child in _activeShipHull.GetChildren())
				if (child is GeometryInstance3D gi && gi.MaterialOverride is ShaderMaterial sm &&
					sm.Shader?.ResourcePath?.Contains("rydia_surface") == true)
					sm.SetShaderParameter("grid_res", gridRes);
		}
	}

	public static string LastObstacleHit { get; set; } = "none";

	public static void RecordObstacleHit(CharacterBody3D body)
	{
		if (body == null || body.GetSlideCollisionCount() == 0)
			return;

		for (int i = 0; i < body.GetSlideCollisionCount(); i++)
		{
			var col = body.GetSlideCollision(i);
			if (col == null) continue;
			Vector3 n = col.GetNormal();
			if (n.Y > 0.7f) continue; // Skip walkable floor contacts.
			var obj = col.GetCollider() as Node;
			string name = obj != null ? $"{obj.GetParent()?.Name}/{obj.Name}" : (col.GetCollider()?.ToString() ?? "unknown");
			Vector3 p = col.GetPosition();
			LastObstacleHit = $"{name} n=({n.X:F2},{n.Y:F2},{n.Z:F2}) @({p.X:F0},{p.Y:F1},{p.Z:F0})";
			return;
		}
	}

	// Starfall state machine: Orbit → Intro (drop) → Handoff → Gameplay
	public enum StarfallState { Orbit, Intro, Handoff, Gameplay }
	public StarfallState _starfallState = StarfallState.Orbit;

	public CharacterSheetPanel _sheetPanel;
	public bool _lookOnly;   // middle-mouse held: camera rotates, pilot holds position
	public bool _lookMove;  // right-mouse held: look AND the pilot advances where you point
	public float _strafeAccum;

	// Intro keyframes: ship drop start/end, camera anchor, arc waypoint, rig end pose.
	public static readonly Vector3 ShipDropStart = new(6f, 90f, -12f);
	public static readonly Vector3 ShipDropEndBase = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y
	public static readonly Vector3 IntroCamAnchorBase = new(4f, 0f, -18f);
	public static readonly Vector3 HandoffWaypointBase = new(9f, 0f, -6f);
	public static readonly Vector3 GameplayRigPosBase = new(4f, 0f, -13f);

	/// <summary>Mutable camera anchor positions (Y set dynamically from terrain).</summary>
	public Vector3 IntroCamAnchor = new(4f, 28.5f, -18f);
	public Vector3 HandoffWaypoint = new(9f, 36f, -6f);
	public Vector3 GameplayRigPos = new(4f, 31f, -13f);

	/// <summary>Terrain-aware ship landing position (Y set after world boot).</summary>
	public static Vector3 ShipDropEnd = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y

	/// <summary>Avatar spawn offset from ship position (head height above terrain).</summary>
	public static readonly Vector3 AvatarSpawnOffset = new(3f, 24.0f, 2f); // +2.5f clearance like intro camera

	/// <summary>Get terrain height at X/Z using a downward raycast from the camera rig position.</summary>
	/// <summary>Returns true if a terrain collider exists at (x, z), outputting its surface Y.</summary>
	private bool TrySampleTerrainHitY(float x, float z, out float hitY, Rid excludeRid = default)
	{
		hitY = 0f;
		var world = GetWorld3D();
		if (world == null) return false;
		var spaceState = world.DirectSpaceState;
		var query = PhysicsRayQueryParameters3D.Create(
			new Vector3(x, 200f, z),
			new Vector3(x, -100f, z)
		);
		query.CollisionMask = 1;
		if (excludeRid.IsValid)
			query.Exclude = new Godot.Collections.Array<Rid> { excludeRid };
		var result = spaceState.IntersectRay(query);
		if (result.Count > 0 && result.ContainsKey("position"))
		{
			hitY = ((Vector3)result["position"]).Y;
			return true;
		}
		return false;
	}

	/// <summary>Lifts a body cleanly above terrain if it spawns/falls underneath the surface collider.</summary>
	private void EnsureBodyAboveTerrain(CharacterBody3D body, float clearance = 2.0f, float minBelowThreshold = 0.0f)
	{
		if (body == null || !IsInstanceValid(body)) return;
		Vector3 pos = body.GlobalPosition;
		if (TrySampleTerrainHitY(pos.X, pos.Z, out float groundY, body.GetRid()))
		{
			if (pos.Y < groundY - minBelowThreshold)
			{
				body.GlobalPosition = new Vector3(pos.X, groundY + clearance, pos.Z);
				body.Velocity = new Vector3(body.Velocity.X, 0f, body.Velocity.Z);
			}
		}
		else if (pos.Y < -25f)
		{
			// No collider hit yet on frame 1; lift to safe height until chunk physics uploads.
			body.GlobalPosition = new Vector3(pos.X, 24f, pos.Z);
			body.Velocity = Vector3.Zero;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		// Deliberately no mid-air teleport rescue here so falling through a terrain gap
		// reaches the MarchingHexField fall-catcher floor at Y = -69 naturally.
	}

	public float GetTerrainHeightAt(float x, float z)
	{
		Rid exclude = (_avatar != null && IsInstanceValid(_avatar)) ? _avatar.GetRid() : default;
		if (TrySampleTerrainHitY(x, z, out float hitY, exclude))
			return hitY;
		return 24f;
	}

	/// <summary>Initialize camera anchors with terrain-aware heights after world boot.</summary>
	public void SetupCameraAnchors()
	{
		if (_cartographer == null || _scatter == null) return;

		// Query terrain height at anchor positions and set Y accordingly
		float introHeight = GetTerrainHeightAt(IntroCamAnchorBase.X, IntroCamAnchorBase.Z);
		IntroCamAnchor = new Vector3(IntroCamAnchorBase.X, introHeight + 2.5f, IntroCamAnchorBase.Z);

		float waypointHeight = GetTerrainHeightAt(HandoffWaypointBase.X, HandoffWaypointBase.Z);
		HandoffWaypoint = new Vector3(HandoffWaypointBase.X, waypointHeight + 12f, HandoffWaypointBase.Z);

		float rigHeight = GetTerrainHeightAt(GameplayRigPosBase.X, GameplayRigPosBase.Z);
		GameplayRigPos = new Vector3(GameplayRigPosBase.X, rigHeight + 7f, GameplayRigPosBase.Z);

		// Ground ship landing to actual terrain height when available.
		float dropTerrainY = TrySampleTerrainHitY(ShipDropEndBase.X, ShipDropEndBase.Z, out float hitDropY)
			? hitDropY
			: 4.0f;
		ShipDropEnd = new Vector3(ShipDropEndBase.X, dropTerrainY + 0.5f, ShipDropEndBase.Z);

		GD.Print($"[Camera Anchors] Intro: {IntroCamAnchor}, Handoff: {HandoffWaypoint}, Rig: {GameplayRigPos}");
		GD.Print($"[Ship Landing] Fixed drop at Y={ShipDropEnd.Y:F1}");
	}

	// Starfall timing: 12s orbit → ship spawn at Y=400 → camera magnet on visible entry (Y=350)
	[Export] public bool QuickStartInDebug { get; set; } = false;
	public const float OrbitDuration = 9.0f; // Slow, high vulture circle
	public const float IntroDuration = 2.0f;
	public const float HandoffDuration = 2.0f;
	public const float ShipSpawnHeight = 400.0f;
	public const float SkyboxEntryY = 350.0f;

	// GM status update timer: triggers cryptic hints every ~4s during Starfall
	private const float GmUpdateInterval = 4.0f;

	// Starfall sequence state tracking
	public float _starfallTimer;
	public bool _shipSpawned = false;
	public bool _cameraLockedToShip = false;

	// Camera timer for handoff arc
	public float _camTimer;

	// GM status messages for cryptic hints during Starfall
	public static readonly string[] GmStatusMessages = {
		"System integrity: nominal",
		"Navigation protocols engaged",
		"Target acquisition: pending",
		"Atmospheric entry imminent"
	};
	public static readonly string[] GmInteractFallbacks = {
		"Still here. Good. The ridge to the east has been asking about you.",
		"Careful—stare at the beacon much longer and I'll start charging rent.",
		"You're standing awfully close for someone who hasn't even asked my name twice.",
		"The stars are keeping score, pilot. Try not to look too predictable."
	};
	public float _gmUpdateTimer;
	public int _gmUpdateCount;
	private int _gmInteractCount;

	public SpitefulCartographer _cartographer;
	private MonsterFactory _monsterFactory;
	private MonsterNpcPool _monsterPool;
	private EncounterTriggerBridge _encounterBridge;
	private CtbEncounterPrototype _battleSystem;

	/// <summary>Initialize world boot sequence: cartographer, scatter, zones</summary>
	public static void BootWorld()
	{
		// Placeholder for future world initialization logic
	}
	public SkylineScatter _scatter;
	public PlayerEntity _playerEntity;
	public YouEntity _youEntity;

	/// <summary>Current target entity from Tab cycling (ITargetable).</summary>
	//private ITargetable CurrentTarget = null;

	/// <summary>Fired when CurrentTarget changes.</summary>
	public System.Action<ITargetable> TargetChanged;

	public override void _Ready()
	{
		TerminalUi.AddCrtOverlay(this);

		BootWorld();

		// Setup camera anchors with terrain-aware heights after world boot
		SetupCameraAnchors();

		_pauseLayer = GetNode<CanvasLayer>("PauseLayer");
		_pausePanel = GetNode<PanelContainer>("PauseLayer/VBox/PausePanel");
		_pausePanel.Visible = false;
		_pauseLayer.ProcessMode = Node.ProcessModeEnum.Always;
		_pauseLayer.AddChild(new PauseInputRelay
		{
			Name = "PauseInputRelay",
			EscapeWhenPaused = OnEscapeWhenPaused
		});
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

		// Get existing Camera3D from scene (for cinematic fallback) BEFORE creating orbit rig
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

		// Gameplay camera: use the rig's child Camera3D attached to PlayerAvatar
		if (_avatar != null && _avatar.CameraRig != null)
		{
			var rigCam = _avatar.CameraRig.GetNode<Camera3D>("Camera3D");
			if (rigCam != null)
			{
				_camera = rigCam;
				GD.Print("[Game] Using rig's Camera3D for gameplay");
			}
		}
		_cinematicCamera.GlobalPosition = IntroCamAnchor;
		_cinematicCamera.LookAtFromPosition(IntroCamAnchor, ShipDropStart, Vector3.Up);

		Ready_StarfallSetup();

		// Instantiate cartographer and skyline BEFORE spawning chunks (they need to exist)
		_cartographer = new SpitefulCartographer { Name = "SpitefulCartographer" };
		AddChild(_cartographer);
		AddChild(new CartographyDebugOverlay { Name = "CartographyDebugOverlay" });
		// Diorama contrast pass: subtle Midnight Indigo fog + lowered ambient + one orbiting accent light.
		SetupDioramaAtmosphere();

		var gmOverlay = new CelestialHearts2.Systems.TerminalGui.GmAnnouncementOverlay { Name = "GmAnnouncementOverlay" };
		gmOverlay.BindCameraRig(_avatar?.CameraRig);
		AddChild(gmOverlay);
		AddChild(new CelestialHearts2.Systems.TerminalGui.GmDebugDeck { Name = "GmDebugDeck" });

		// Compact overworld Sortie quick-play toggle + card (also available inside ShipBayScene).
		var sortieLayer = new CanvasLayer { Name = "OverworldSortieLayer", Layer = 28 };
		sortieLayer.AddChild(new BackBufferCopy { Name = "OverworldSortieBuffer", CopyMode = BackBufferCopy.CopyModeEnum.Viewport });
		var sortieCard = new CelestialHearts2.Ui.Sortie.SortieCardHud { Visible = false };
		sortieCard.AnchorLeft = 1f;
		sortieCard.AnchorRight = 1f;
		sortieCard.OffsetLeft = -336f;
		sortieCard.OffsetRight = -16f;
		sortieCard.OffsetTop = 52f;
		var sortieToggleBtn = new Button { Text = "SORTIE" };
		sortieToggleBtn.AnchorLeft = 1f;
		sortieToggleBtn.AnchorRight = 1f;
		sortieToggleBtn.OffsetLeft = -96f;
		sortieToggleBtn.OffsetRight = -16f;
		sortieToggleBtn.OffsetTop = 16f;
		sortieToggleBtn.OffsetBottom = 46f;
		sortieToggleBtn.Pressed += () => sortieCard.Visible = !sortieCard.Visible;
		sortieLayer.AddChild(sortieToggleBtn);
		sortieLayer.AddChild(sortieCard);
		AddChild(sortieLayer);
		StarLight.Instance?.Subscribe<ActionEventPayload>(StarLight.TopicActionEmitted, OnGameActionEvent);

		// M3 MarchingHexField & CubeController starter test rig (conservative, leaves MmoPlayerController / PlayerAvatar intact).
		var cubeAvatar = new CelestialHearts2.Scripts.CubeController
		{
			Name = "CubeAvatarProbe",
			StarLightActionSink = (actionId, pos, hex) =>
			{
				StarLight.Instance?.EmitAction(
					actionId,
					"CubeController",
					new System.Collections.Generic.Dictionary<string, string>
					{
						["q"] = hex.Q.ToString(),
						["r"] = hex.R.ToString(),
						["x"] = pos.X.ToString("F1"),
						["z"] = pos.Z.ToString("F1")
					});
			}
		};
		var cubeSeed = new CelestialHearts2.Systems.Ships.CubeHullSeed(
			"STARTER-CUBE",
			CelestialHearts2.Systems.SpitefulCartography.CartographerMath.CombineSeed64(1337UL, "starter_cube"),
			new Color("#223A5E"),
			new Color("#4FD1E8"));
		var cubeVisual = CelestialHearts2.Systems.Ships.ShipYardCubeBuilder.BuildStarterCubeHull(cubeSeed);
		cubeVisual.Name = "CubeVisual";
		cubeAvatar.AddChild(cubeVisual);
		cubeAvatar.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.6f, 1.6f, 1.6f) } });
		AddChild(cubeAvatar);
		cubeAvatar.Position = ShipDropEnd + new Vector3(6f, 1.2f, 0f);
		cubeAvatar.SetPhysicsProcess(false);
		cubeAvatar.SetProcessUnhandledInput(false);
		cubeAvatar.Visible = false;
		_cubeAvatar = cubeAvatar;

		_shipController = new CelestialHearts2.Scripts.ShipController
		{
			Name = "ShipCapsuleController"
		};
		_shipController.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.55f, Height = 1.9f } });
		AddChild(_shipController);
		_shipController.Position = ShipDropEnd + new Vector3(-4f, 1.2f, 0f);
		_shipController.SetPhysicsProcess(false);
		_shipController.SetProcessUnhandledInput(false);
		_shipController.Visible = false;

		// ShipBay dock ZoneMarker near landed ship (guarded by post-load cooldown so returning doesn't re-enter).
		double markerReadyAtSec = (Time.GetTicksMsec() / 1000.0) + 2.5;
		var shipBayMarker = new ZoneMarker
		{
			Name = "ShipBayMarker",
			MarkerKind = "ship_bay",
			Position = ShipDropEnd + new Vector3(5.5f, 0.5f, 3.5f)
		};
		shipBayMarker.Entered += _ =>
		{
			if ((Time.GetTicksMsec() / 1000.0) < markerReadyAtSec)
				return;
			if (SceneManager.Instance != null)
			{
				SceneManager.Instance.PendingStarfallIntro = false;
				SceneManager.Instance.GoTo(SceneManager.ShipBayPath);
			}
		};
		AddChild(shipBayMarker);
		_shipBayMarker = shipBayMarker;

		var marchingHex = new CelestialHearts2.Systems.MarchingHex.MarchingHexField
		{
			Name = "MarchingHexField",
			TargetPath = _avatar != null ? new NodePath($"../{_avatar.Name}") : new NodePath("../CubeAvatarProbe")
		};
		AddChild(marchingHex);

		// Procedural audio rig (non-autoload, routed through /root/StarLight & AudioManager buses).
		var musicConductor = new CelestialHearts2.Systems.Audio.CelestialMusicConductor
		{
			Name = "CelestialMusicConductor",
			SkyboxPath = new NodePath("../SpitefulCartographer/StarfieldSkybox")
		};
		var foleyEngine = new CelestialHearts2.Systems.Audio.CelestialFoleyEngine { Name = "CelestialFoleyEngine" };
		var audioBridge = new CelestialHearts2.Systems.Audio.StarLightAudioBridge
		{
			Name = "StarLightAudioBridge",
			MusicConductorPath = new NodePath("../CelestialMusicConductor"),
			FoleyEnginePath = new NodePath("../CelestialFoleyEngine")
		};
		AddChild(musicConductor);
		musicConductor.RestartThemeWithFade(1.1f);
		AddChild(foleyEngine);
		AddChild(audioBridge);

		var audioDebugLayer = new CanvasLayer { Name = "AudioDebugLayer", Layer = 110 };
		var audioDebugDock = new CelestialHearts2.Systems.Audio.ProceduralAudioDebugDock
		{
			Name = "ProceduralAudioDebugDock",
			Position = new Vector2(18f, 96f),
			MusicConductorPath = new NodePath("../../CelestialMusicConductor"),
			FoleyEnginePath = new NodePath("../../CelestialFoleyEngine")
		};
		audioDebugLayer.AddChild(audioDebugDock);
		AddChild(audioDebugLayer);
		
		var scatter = new SkylineScatter { Name = "SkylineScatter" };
		AddChild(scatter);
		_scatter = scatter;

		SpawnInitialChunks();
		AddChild(new CelestialHearts2.Systems.Combat.HitVfxSystem { Name = "HitVfxSystem" });
		SetupMonsters();
		if (ShouldQuickStart())
		{
			RunQuickStartBypass();
		}
		else if (SceneManager.Instance == null || SceneManager.Instance.PendingStarfallIntro)
		{
			StartOrbitSequence();
		}
		else
		{
			// Preserve ShipBay selections before ApplyActiveSave() clears WorldBlackboard.Flags.
			string preShipMode = WorldBlackboard.Instance?.GetFlag("ship.control_mode", "") ?? "";
			string preShipHull = WorldBlackboard.Instance?.GetFlag("ship.hull", "") ?? "";
			string preShipFlux = WorldBlackboard.Instance?.GetFlag("ship.flux", "") ?? "";

			// Skip Starfall intro when returning from menus, settings, ShipBay, or Continue/Load.
			ApplyActiveSave();

			if (!string.IsNullOrEmpty(preShipMode)) WorldBlackboard.Instance?.SetFlag("ship.control_mode", preShipMode);
			if (!string.IsNullOrEmpty(preShipHull)) WorldBlackboard.Instance?.SetFlag("ship.hull", preShipHull);
			if (!string.IsNullOrEmpty(preShipFlux)) WorldBlackboard.Instance?.SetFlag("ship.flux", preShipFlux);

			if (_ship != null && IsInstanceValid(_ship))
			{
				_shipSpawned = true;
				_ship.GlobalPosition = ShipDropEnd;
				_ship.Visible = true;
				_ship.SetPhysicsProcess(false);
			}
			string savedCodename = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
			SwapActiveShip(savedCodename, emitEvent: false);
			FinishHandoff();

			// Apply any ShipBay control mode selection saved in WorldBlackboard, or infer from codename.
			string modeFlag = !string.IsNullOrEmpty(preShipMode)
				? preShipMode
				: (WorldBlackboard.Instance?.GetFlag("ship.control_mode", "") ?? "");
			ActiveControlMode savedMode;
			if (!System.Enum.TryParse(modeFlag, true, out savedMode))
			{
				savedMode = savedCodename.Contains("CAP")
					? ActiveControlMode.ShipCapsule
					: (savedCodename.Contains("CUBE") ? ActiveControlMode.Cube : ActiveControlMode.Humanoid);
			}
			SetActiveController(savedMode);
			ApplySpawnClearanceGuard();
		}

		LogCameraState();
		
		// Diagnostic: log cartographer state for troubleshooting terrain issues
		GD.Print($"[Game] SpitefulCartographer instantiated: {_cartographer != null}");
		if (_cartographer != null)
		{
			GD.Print($"[Game] Cartographer children count: {_cartographer.GetChildCount()}");
			for (int i = 0; i < _cartographer.GetChildCount(); i++)
			{
				var child = _cartographer.GetChild(i);
				GD.Print($"[Game] Child {i}: {child.Name} ({child.GetType().Name})");
			}
		}
	}

	public void Ready_StarfallSetup()
	{
		var shipBody = new BoxMesh();
		shipBody.Size = new Vector3(2f, 1f, 4f);
		_ship = new MeshInstance3D { Name = "PlayerShip", Mesh = shipBody };
		AddChild(_ship);

		_avatar = new PlayerAvatar { Name = "PlayerAvatar" };
		_avatar.AddToGroup("player");
		AddChild(_avatar);
		
		_camera = _avatar.CameraRig?.Camera;
			if (_camera == null)
				GD.PushError("[Game] FAILED to bind MmoPlayerCameraRig.Camera!");
			else
				GD.Print($"[Game] Bound gameplay camera: {_camera.GetPath()}");
		
		_avatar.InteractPressed += OnInteractPressed;

		// Pilot stays in the hatch until the handoff lands: no visuals, no physics.
		_avatar.Visible = false;
		_avatar.SetPhysicsProcess(false);
		_avatar.InputLocked = true;

		// The Player as an entity: identity + subsystem bridges. The avatar is the body, and we'll be adding skeletons & animations later
		// the entity is the "who". Inventory/craft/music route through their sources of truth.
		_playerEntity = new PlayerEntity { Name = "PlayerEntity" };
		AddChild(_playerEntity);
		_playerEntity.Body = _avatar;

		// "You": the GM/AI presence, an in-world entity like any NPC. Stands near the dock
		// so the player can meet it; speaks through the blackboard, grants story tags.
		_youEntity = new YouEntity { Name = "YouEntity" };
		float gmY = GetTerrainHeightAt(2f, -4f);
		_youEntity.Position = new Vector3(2f, gmY, -4f);
		_youEntity.InitializeBeaconHeight(gmY);
		AddChild(_youEntity);
		if (GmBrain.Instance != null)
			GmBrain.Instance.Spoke += OnGmSpoke;
		else
			_youEntity.Spoke += OnGmSpoke;

		// Setup camera anchors with terrain-aware heights after world boot
		SetupCameraAnchors();

		SetStreamTarget(_ship);

		var hudLayer = new CanvasLayer { Name = "HudLayer", Layer = 5 };
		_statusLabel = new Label
		{
			Name = "StatusLabel",
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			Visible = true,
		};
		_statusLabel.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
		_statusLabel.OffsetLeft = 40f;
		_statusLabel.OffsetRight = -40f;
		_statusLabel.OffsetTop = -64f;
		_statusLabel.OffsetBottom = -16f;
		_statusLabel.AddThemeFontSizeOverride("font_size", 18);
		_statusLabel.AddThemeColorOverride("font_color", new Color(0.88f, 0.94f, 1.0f));
		_statusLabel.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.85f));
		_statusLabel.AddThemeConstantOverride("shadow_offset_x", 1);
		_statusLabel.AddThemeConstantOverride("shadow_offset_y", 1);
		hudLayer.AddChild(_statusLabel);
		AddChild(hudLayer);

		// WoW/FF14-style UnitFrames (Self + Target) pinned top-left during Gameplay.
		_unitFrameLayer = new CanvasLayer { Name = "UnitFrameLayer", Layer = 5, Visible = false };
		_unitFrameLayer.AddChild(new BackBufferCopy { CopyMode = BackBufferCopy.CopyModeEnum.Viewport });
		_selfUnitFrame = new CelestialHearts2.Ui.Hud.UnitFrame
		{
			Name = "SelfUnitFrame",
			Position = new Vector2(18f, 18f)
		};
		_unitFrameLayer.AddChild(_selfUnitFrame);
		_targetUnitFrame = new CelestialHearts2.Ui.Hud.UnitFrame
		{
			Name = "TargetUnitFrame",
			Position = new Vector2(288f, 18f),
			Visible = false
		};
		_unitFrameLayer.AddChild(_targetUnitFrame);
		AddChild(_unitFrameLayer);

		// Pilot-and-ship sheet: one panel, three faces (Tab/I/C).
		var sheetLayer = new CanvasLayer { Name = "SheetLayer", Layer = 6 };
		_sheetPanel = CharacterSheetPanel.Create();
		sheetLayer.AddChild(_sheetPanel);
		AddChild(sheetLayer);
		// Modal ownership: while the sheet is open, the pilot sleeps (gravity still settles them).
		_sheetPanel.InputOwnershipChanged += locked => _avatar.InputLocked = locked;

		// Key bindings: C/I toggle sheet faces, Tab cycles targets, E interacts
		// (handled in _UnhandledInput below)

		PlaceMarker("ShipDock", "ship_entry", new Vector3(4f, 4.5f, -6f));
		EnsureExitMarkerPool();
		SpawnExitsForZone(ZoneManager.Instance?.CurrentZone, ShipDropEndBase);

		// Cinematic runs in UpdateCamera: ~5s watching the drop, ~5s passing it.
		_ship.Position = ShipDropStart;
	}

	public void PlaceMarker(string name, string kind, Vector3 position)
	{
		var marker = new ZoneMarker { Name = name, MarkerKind = kind };
		marker.Position = position;
		marker.Entered += OnMarkerEntered;
		AddChild(marker);
	}

	private Vector2 ComputeArrivalXZ()
	{
		if (_ship != null && IsInstanceValid(_ship))
			return new Vector2(_ship.GlobalPosition.X + 4.5f, _ship.GlobalPosition.Z + 4.5f);
		return new Vector2(ShipDropEndBase.X + 4.5f, ShipDropEndBase.Z + 4.5f);
	}

	private void DisableDecorativeShipCollision()
	{
		if (_ship == null || !IsInstanceValid(_ship)) return;
		DisableCollisionRecursive(_ship);
	}

	private static void DisableCollisionRecursive(Node node)
	{
		if (node is CollisionShape3D cs)
			cs.Disabled = true;
		else if (node is CollisionObject3D co)
		{
			co.CollisionLayer = 0;
			co.CollisionMask = 0;
		}
		for (int i = 0; i < node.GetChildCount(); i++)
			DisableCollisionRecursive(node.GetChild(i));
	}

	public void OnShipLanded()
	{
		if (_introDone)
			return;
		_introDone = true;

		var lines = LandingNarrative.ResolveLandingLines(_storySeed);
		string first = lines.Count > 0 ? lines[0] : "The outcrop is yours, for now.";
		if (_statusLabel != null)
			_statusLabel.Text = first + "  [WASD move / Space jump / E interact]";

		// Ensure avatar spawns cleanly outside the landed ship's footprint.
		DisableDecorativeShipCollision();
		Vector2 spawnXZ = ComputeArrivalXZ();
		float landingHeight = GetTerrainHeightAt(spawnXZ.X, spawnXZ.Y);
		Vector3 spawnPos = new Vector3(spawnXZ.X, landingHeight + 0.5f, spawnXZ.Y);
		_avatar.GlobalPosition = spawnPos;
		_avatar.Velocity = Vector3.Zero;
		_avatar.ResetPhysicsInterpolation();

		SetStreamTarget(_avatar);

		// The GM notices the landing: one line through the blackboard, shown on the HUD.
		_youEntity.Say("Touchdown clean. The outcrop is quiet, but it's watching.");

		// Activate gameplay camera rig attached to PlayerAvatar
		if (_camera != null && _avatar != null)
		{
			//_cinematicCamera.Current = false;
			//_camera.Current = true;
			GD.Print("[Starfall] Handoff complete: Cinematic.Current=false, Gameplay.Current=true");

			// Explicitly unlock and show the player avatar
			_avatar.Visible = true;
			_avatar.SetPhysicsProcess(true);
			_avatar.InputLocked = false;
		}

		GD.Print("[Starfall] Handoff complete | Avatar.Visible=" + _avatar.Visible + " | InputLocked=" + _avatar.InputLocked);

		// Diagnostic log for camera rig attachment verification (access via avatar)
 GD.Print($"[Handoff Check] ActiveCam={GetViewport().GetCamera3D()?.Name}, RigParent={_avatar.CameraRig.GetParent()?.Name}, AvatarPos={_avatar.GlobalPosition}, RigPos={_avatar.CameraRig.GlobalPosition}");
	}

	public void StartHandoffTween()
	{
		if (_cinematicCamera == null || _camera == null)
		{
			FinishHandoff();
			return;
		}

		// Keep cinematic camera active during the 1-second glide into the player's shoulder rig
		_cinematicCamera.Current = true;
		_camera.Current = false;

		var tween = CreateTween();
		tween.TweenProperty(_cinematicCamera, "global_transform", _camera.GlobalTransform, 1.0f)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
		tween.Chain().TweenCallback(Callable.From(FinishHandoff));
	}

	public void FinishHandoff()
	{
		if (_cinematicCamera != null)
			_cinematicCamera.Current = false;

		if (_camera != null)
			_camera.Current = true;

		DisableDecorativeShipCollision();
		Vector2 spawnXZ = ComputeArrivalXZ();
		float groundY = GetTerrainHeightAt(spawnXZ.X, spawnXZ.Y);

		// Hatch opens: position cleanly outside ship footprint before waking physics.
		if (_avatar != null)
		{
			_avatar.GlobalPosition = new Vector3(spawnXZ.X, groundY + 0.5f, spawnXZ.Y);
			_avatar.Velocity = Vector3.Zero;
			_avatar.ResetPhysicsInterpolation();
			_avatar.Visible = true;
			_avatar.SetPhysicsProcess(true);
			_avatar.InputLocked = false;

			if (_avatar.CameraRig != null)
			{
				_avatar.CameraRig.PlayerBody = _avatar;
				_avatar.CameraRig.IsGameplayActive = true;
			}
		}

		if (_statusLabel != null)
		{
			_statusLabel.Text = "[LMB shoot / F alt-fire / G grenade / RMB drag: look+move / WASD / Space / E]";
		}

		_starfallState = StarfallState.Gameplay;
		Input.MouseMode = Input.MouseModeEnum.Visible;
		if (SceneManager.Instance != null)
			SceneManager.Instance.PendingStarfallIntro = false;
		SetActiveController(ControlMode);

		if (_avatar != null)
			GD.Print($"[HandoffTrace] mode={ControlMode} playerPos={_avatar.GlobalPosition} groundY={groundY:F2} shipPos={_ship?.GlobalPosition} vel={_avatar.Velocity} onFloor={_avatar.IsOnFloor()}");
		LogControllerTrace("FinishHandoff");
	}

	public void DeliverGmStatusMessage()
	{
		int idx = _gmUpdateCount % GmStatusMessages.Length;
		string line = GmStatusMessages[idx];
		if (GmBrain.Instance != null)
			GmBrain.Instance.TrySpeak("starfall_hint", line, tagCooldownSeconds: GmUpdateInterval - 0.1f);
		else
			_youEntity?.SayTopic("starfall_hint", line);
		_gmUpdateCount++;
	}

	public float SmoothStep(float t)
	{
		return t * (2f - t);
	}

	public void OnGmSpoke(string line)
	{
		if (_statusLabel != null)
			_statusLabel.Text = "» " + line;
	}

	public override void _ExitTree()
	{
		_currentTarget = null;
		if (GmBrain.Instance != null)
		{
			GmBrain.Instance.Spoke -= OnGmSpoke;
			GmBrain.Instance.EncounterSpawnRequested -= OnGmEncounterSpawnRequested;
			GmBrain.Instance.IsInCombatOrMenuProvider = null;
			GmBrain.Instance.ActiveRoamingEnemyCountProvider = null;
		}
		if (_battleSystem != null && IsInstanceValid(_battleSystem))
			_battleSystem.OnEncounterFinished -= OnBattleEncounterFinished;
		StarLight.Instance?.Unsubscribe<ActionEventPayload>(StarLight.TopicActionEmitted, OnGameActionEvent);
	}

	public void SetStreamTarget(Node3D target)
	{
		if (_cartographer != null)
			_cartographer.Target = target;
		if (_scatter != null)
			_scatter.Target = target;
	}

	public void OnInteractPressed()
	{
		LogControllerTrace("OnInteractPressed");
		// Check if we have a current target within range and interact with it
		if (_currentTarget != null && _avatar != null)
		{
			var targetNode = _currentTarget.WorldNode;
			if (targetNode != null && _avatar.GlobalPosition.DistanceTo(targetNode.GlobalPosition) < 4f)
			{
				string fallback = GmInteractFallbacks[_gmInteractCount % GmInteractFallbacks.Length];
				_gmInteractCount++;
				_youEntity.SayTopic("gm_interact", fallback);
				return;
			}
		}

		// Nearest-entity interact: the GM is the only talkable presence so far.
		if (_youEntity != null && _avatar.GlobalPosition.DistanceTo(_youEntity.GlobalPosition) < 4f)
		{
			string fallback = GmInteractFallbacks[_gmInteractCount % GmInteractFallbacks.Length];
			_gmInteractCount++;
			_youEntity.SayTopic("gm_interact", fallback);
			return;
		}

		if (_statusLabel != null)
			_statusLabel.Text = "Nothing to interact with here yet.";
	}

	public void SetTarget(ITargetable target)
	{
		_currentTarget = target;
		TargetChanged?.Invoke(_currentTarget);

		if (_targetUnitFrame != null && IsInstanceValid(_targetUnitFrame))
		{
			if (target == null)
			{
				_targetUnitFrame.SetPopVisible(false);
			}
			else
			{
				var id = target.Identity;
				bool isSelf = ReferenceEquals(target, _playerEntity);
				int border = isSelf || target.IsFriendly ? 0 : 2;
				Texture2D portrait = isSelf
					? CelestialHearts2.Ui.Hud.UnitFrame.ResolveCodenamePortrait(
						SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0",
						ControlMode == ActiveControlMode.ShipCapsule)
					: null;
				int lv = isSelf ? (CharacterSheetManager.Instance?.Level ?? 1) : 1;
				int hp = id?.Stats?.CurrentHp ?? 100;
				int maxHp = id?.Stats?.MaxHp ?? 100;
				string name = id?.DisplayName ?? target.WorldNode?.Name ?? "Target";
				string subTag = isSelf ? (SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0") : (target.IsFriendly ? "ALLY" : "HOSTILE");

				_targetUnitFrame.Bind(new CelestialHearts2.Ui.Hud.UnitFrameData(name, lv, hp, maxHp, border, portrait, subTag));
				_targetUnitFrame.SetPopVisible(true);
			}
		}

		StarLight.Instance?.EmitAction(
			"target_changed",
			nameof(Game),
			new Dictionary<string, string>
			{
				["target"] = target?.Identity?.Id ?? "none",
				["name"] = target?.Identity?.DisplayName ?? ""
			});
	}

	private void RefreshSelfUnitFrame()
	{
		if (_selfUnitFrame == null || !IsInstanceValid(_selfUnitFrame)) return;
		string codename = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
		var stats = _playerEntity?.Identity?.Stats;
		int lv = CharacterSheetManager.Instance?.Level ?? 1;
		int hp = stats?.CurrentHp ?? 100;
		int maxHp = stats?.MaxHp ?? 100;
		var portrait = CelestialHearts2.Ui.Hud.UnitFrame.ResolveCodenamePortrait(
			codename,
			ControlMode == ActiveControlMode.ShipCapsule);
		_selfUnitFrame.Bind(new CelestialHearts2.Ui.Hud.UnitFrameData(
			_playerEntity?.Identity?.DisplayName ?? codename,
			lv,
			hp,
			maxHp,
			BorderState: 0,
			PortraitTexture: portrait,
			SubTag: $"{codename} • {ControlMode}"));
	}

	/// <summary>Tab: cycle through nearest ITargetable entities within 25f.</summary>
	public void OnKeyTabPressed()
	{
		var targets = GetTargetsInRange(25f);
		if (targets.Count == 0)
		{
			if (_statusLabel != null)
				_statusLabel.Text = "No targets in range.";
			return;
		}

		// Find nearest target not already selected
		var candidates = new List<ITargetable>();
		foreach (var t in targets)
		{
			if (_currentTarget != t)
				candidates.Add(t);
		}

		ITargetable nextTarget;
		if (candidates.Count == 0)
		{
			nextTarget = targets[0];
		}
		else
		{
			var idx = candidates.IndexOf(_currentTarget);
			idx = (idx + 1) % candidates.Count;
			nextTarget = candidates[idx];
		}

		SetTarget(nextTarget);

		if (_statusLabel != null)
		{
			var displayName = nextTarget.Identity.DisplayName;
			var hp = nextTarget.Identity.Stats.CurrentHp;
			var presence = nextTarget.Identity.Stats.Presence;
			_statusLabel.Text = $"[Target: {displayName} | HP:{hp} | AC:{nextTarget.Identity.Stats.Ac} | Presence:{presence}] [E to interact]";
		}
	}

	/// <summary>Get all ITargetable entities within range of the active player body, sorted nearest-first.</summary>
	private List<ITargetable> GetTargetsInRange(float range)
	{
		var targets = new List<ITargetable>();
		if (_playerEntity == null || _playerEntity.Identity == null || _avatar == null) return targets;

		Vector3 origin = _avatar.GlobalPosition;

		var you = _youEntity as ITargetable;
		if (you != null && origin.DistanceTo(you.WorldNode.GlobalPosition) <= range)
			targets.Add(you);

		if (_monsterPool != null && IsInstanceValid(_monsterPool))
		{
			foreach (var npc in _monsterPool.ActiveNpcs)
			{
				if (npc == null || !IsInstanceValid(npc) || !npc.IsTargetableActive)
					continue;
				if (origin.DistanceTo(npc.GlobalPosition) <= range)
					targets.Add(npc);
			}
		}

		targets.Sort((a, b) =>
			origin.DistanceSquaredTo(a.WorldNode.GlobalPosition)
				.CompareTo(origin.DistanceSquaredTo(b.WorldNode.GlobalPosition)));
		return targets;
	}

	private float _zoneTransitionCooldown;
	private bool _isZoneTransitioning;
	private CanvasLayer _fadeLayer;
	private ColorRect _fadeRect;
	private readonly Stack<Zone> _zoneHistory = new();
	private readonly List<ZoneMarker> _exitMarkers = new();
	private const int MaxForwardExitMarkers = 6;
	private ZoneMarker _priorZoneExit;

	private void EnsureExitMarkerPool()
	{
		if (_exitMarkers.Count >= MaxForwardExitMarkers)
			return;

		for (int i = _exitMarkers.Count; i < MaxForwardExitMarkers; i++)
		{
			var marker = new ZoneMarker
			{
				Name = $"ZoneExit_{i}",
				MarkerKind = "zone_exit",
				Visible = false,
				Monitoring = false
			};
			marker.Entered += OnMarkerEntered;
			AddChild(marker);
			_exitMarkers.Add(marker);
		}
	}

	private int SpawnExitsForZone(Zone zone, Vector3 arrival)
	{
		if (zone == null) return 0;
		EnsureExitMarkerPool();
		ZoneManager.Instance?.EnsureZoneExits(zone);

		int activeCount = Mathf.Min(zone.Exits.Count, _exitMarkers.Count);
		for (int i = 0; i < _exitMarkers.Count; i++)
		{
			var m = _exitMarkers[i];
			if (m == null || !IsInstanceValid(m)) continue;

			if (i < activeCount)
			{
				var spec = zone.Exits[i];
				float ex = arrival.X + Mathf.Cos(spec.AngleRad) * spec.DistanceM;
				float ez = arrival.Z + Mathf.Sin(spec.AngleRad) * spec.DistanceM;
				m.ConfigureExit(spec);
				m.GlobalPosition = new Vector3(ex, GetTerrainHeightAt(ex, ez), ez);
				m.Visible = true;
				m.Monitoring = true;
			}
			else
			{
				m.Visible = false;
				m.Monitoring = false;
			}
		}

		// Every zone after the Cradle always has a return exit near entry spawn leading to the prior zone.
		if (_zoneHistory.Count > 0)
		{
			if (_priorZoneExit == null || !IsInstanceValid(_priorZoneExit))
			{
				_priorZoneExit = new ZoneMarker { Name = "PriorZoneExit", MarkerKind = "zone_exit" };
				_priorZoneExit.Entered += OnMarkerEntered;
				AddChild(_priorZoneExit);
			}
			var prior = _zoneHistory.Peek();
			_priorZoneExit.ConfigureExit(new ZoneExitSpec(
				ExitId: $"{zone.Id}_return",
				Label: $"Return to {prior.Name}",
				BiomeKind: prior.PrimaryTag?.TagId ?? "lunar",
				AngleRad: 0f,
				DistanceM: 0f,
				TargetZoneId: prior.Id,
				IsReturn: true));
			float rx = arrival.X - 14f;
			float rz = arrival.Z + 10f;
			_priorZoneExit.GlobalPosition = new Vector3(rx, GetTerrainHeightAt(rx, rz), rz);
			_priorZoneExit.Visible = true;
			_priorZoneExit.Monitoring = true;
		}
		else if (_priorZoneExit != null && IsInstanceValid(_priorZoneExit))
		{
			_priorZoneExit.Visible = false;
			_priorZoneExit.Monitoring = false;
		}

		EnsureExitQuestForZone(zone);
		return activeCount;
	}

	private void EnsureExitQuestForZone(Zone zone)
	{
		if (zone == null) return;
		var bb = WorldBlackboard.Instance;
		string qId = $"find_exit:{zone.Id}";
		bb?.SetFlag($"quest:{qId}:exits", zone.Exits.Count.ToString());
		if (bb?.GetFlag($"quest:{qId}:state", "") == "done")
			return;
		bb?.SetFlag($"quest:{qId}:state", "active");
		bb?.SetFlag($"quest:{qId}:progress", "0");
		StarLight.Instance?.EmitAction(
			"zone_exit_quest_seeded",
			nameof(Game),
			new Dictionary<string, string>
			{
				["zone_id"] = zone.Id,
				["zone_name"] = zone.Name,
				["exits"] = zone.Exits.Count.ToString()
			});
	}

	private void CompleteExitQuestForZone(Zone zone)
	{
		if (zone == null) return;
		var bb = WorldBlackboard.Instance;
		string qId = $"find_exit:{zone.Id}";
		if (bb?.GetFlag($"quest:{qId}:state", "") == "done")
			return;
		bb?.SetFlag($"quest:{qId}:state", "done");
		bb?.SetFlag($"quest:{qId}:progress", "1");
		CharacterSheetManager.Instance?.AwardXp(40);
	}

	private void EnsureFadeOverlay()
	{
		if (_fadeLayer != null && IsInstanceValid(_fadeLayer))
			return;

		_fadeLayer = new CanvasLayer { Name = "ZoneTransitionFade", Layer = 200 };
		_fadeRect = new ColorRect
		{
			Name = "FadeRect",
			Color = new Color("#081120"),
			Modulate = new Color(1f, 1f, 1f, 0f),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_fadeRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_fadeLayer.AddChild(_fadeRect);
		AddChild(_fadeLayer);
	}

	private async void TransitionToZone(Zone nextZone, List<string> derivedTags, bool isReturnToPrior = false)
	{
		if (_isZoneTransitioning || nextZone == null)
			return;

		var priorZone = ZoneManager.Instance?.CurrentZone;
		if (!isReturnToPrior && priorZone != null && priorZone.Id != nextZone.Id)
		{
			CompleteExitQuestForZone(priorZone);
			_zoneHistory.Push(priorZone);
		}

		_isZoneTransitioning = true;
		_zoneTransitionCooldown = 3.0f;
		EnsureFadeOverlay();

		// Lock active controller input during fade.
		if (_avatar != null && IsInstanceValid(_avatar))
		{
			_avatar.InputLocked = true;
			_avatar.SetPhysicsProcess(false);
		}
		if (_shipController != null && IsInstanceValid(_shipController))
			_shipController.SetPhysicsProcess(false);
		if (_cubeAvatar != null && IsInstanceValid(_cubeAvatar))
			_cubeAvatar.SetPhysicsProcess(false);

		var fadeOut = CreateTween();
		fadeOut.TweenProperty(_fadeRect, "modulate:a", 1f, 0.35f)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.In);
		await ToSignal(fadeOut, Tween.SignalName.Finished);

		// While black: swap zone, release old roaming monsters, rebuild chunks & palette.
		ZoneManager.Instance?.OnActiveZoneChanged(nextZone);
		var tagArray = new Godot.Collections.Array<string>();
		foreach (var t in derivedTags)
			tagArray.Add(t);
		StarLight.Instance?.PublishZoneChanged(nextZone.Id, tagArray, nextZone.Description ?? string.Empty, nextZone.DerivedPaletteSeed);

		_monsterPool?.ReleaseAll();

		Vector3 arrival = Vector3.Zero;
		_cartographer?.RebuildForZone(nextZone, arrival);
		_scatter?.RebuildForZone(nextZone, derivedTags);

		float groundY = GetTerrainHeightAt(arrival.X, arrival.Z);
		Vector3 safePos = new Vector3(arrival.X, groundY + 2.0f, arrival.Z);

		if (_ship != null && IsInstanceValid(_ship))
			_ship.GlobalPosition = new Vector3(arrival.X + 4f, groundY + 1.0f, arrival.Z - 6f);

		// Spawn deterministic dynamic exits + return portal + exit quest for the new zone.
		int exitCount = SpawnExitsForZone(nextZone, arrival);
		bool hasReturn = _zoneHistory.Count > 0;

		// Respawn a grounded roaming enemy wave for the new zone.
		int respawnedEnemies = SpawnRoamingWaveForZone(nextZone, arrival);

		CharacterBody3D active = _avatar;
		if (active != null && IsInstanceValid(active))
		{
			active.GlobalPosition = safePos;
			active.Velocity = Vector3.Zero;
		}

		string tagList = string.Join(", ", derivedTags);
		GD.Print($"[ZoneTransition] id={nextZone.Id} name='{nextZone.Name}' terrainSeed={nextZone.DerivedTerrainSeed} paletteSeed={nextZone.DerivedPaletteSeed} tags=[{tagList}] exits={exitCount} returnPortal={hasReturn} enemies={respawnedEnemies}");

		var fadeIn = CreateTween();
		fadeIn.TweenProperty(_fadeRect, "modulate:a", 0f, 0.45f)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.Out);
		await ToSignal(fadeIn, Tween.SignalName.Finished);

		SetActiveController(ControlMode);
		WorldBlackboard.Instance?.Announce($"Entering {nextZone.Name} — tags: {tagList} (derived from Cradle history).");
		if (_statusLabel != null)
			_statusLabel.Text = $"Zone: {nextZone.Name} [{tagList}]";

		_isZoneTransitioning = false;
	}

	public void WarpToEastExit()
	{
		ZoneMarker target = null;
		foreach (var m in _exitMarkers)
		{
			if (m != null && IsInstanceValid(m) && m.Visible)
			{
				target = m;
				break;
			}
		}
		Vector3 dest = target != null
			? target.GlobalPosition + new Vector3(0f, 2.0f, 0f)
			: new Vector3(112f, GetTerrainHeightAt(112f, 16f) + 2.0f, 16f);

		if (_avatar != null && IsInstanceValid(_avatar))
		{
			_avatar.GlobalPosition = dest;
			_avatar.Velocity = Vector3.Zero;
		}
	}

	public void OnMarkerEntered(Node3D marker)
	{
		if (marker is not ZoneMarker zm)
			return;

		if (zm.MarkerKind == "ship_entry")
		{
			if (_statusLabel != null)
				_statusLabel.Text = "Ship dock reached. Boarding sequence lands in phase 2b.";
			return;
		}

		if (zm.MarkerKind != "zone_exit" || _zoneTransitionCooldown > 0f || _isZoneTransitioning)
			return;

		var zoneMgr = ZoneManager.Instance;
		if (zoneMgr == null)
			return;

		// Return monolith near entry spawn sends the player back to the prior zone.
		if (zm.IsReturnPortal && _zoneHistory.Count > 0)
		{
			var backZone = _zoneHistory.Pop();
			var backTags = new List<string>();
			if (backZone.PrimaryTag?.TagId != null) backTags.Add(backZone.PrimaryTag.TagId);
			TransitionToZone(backZone, backTags, isReturnToPrior: true);
			return;
		}

		var currentZone = zoneMgr.CurrentZone;
		var derivedTags = GmBrain.Instance?.DeriveNextZoneTags() ?? new List<string> { "frontier", "quiet" };
		Zone nextZone;
		if (zm.ExitSpec != null && currentZone != null)
		{
			nextZone = zoneMgr.ResolveOrCreateExitTarget(currentZone, zm.ExitSpec, derivedTags);
		}
		else
		{
			Vector3 dir = (zm.GlobalPosition - ShipDropEnd).Normalized();
			string kind = string.IsNullOrWhiteSpace(zm.BiomeKind) ? "astral" : zm.BiomeKind;
			nextZone = zoneMgr.GenerateNextZone(kind, dir.X, dir.Y, dir.Z);
			nextZone.Description = $"{nextZone.Description} [{string.Join(", ", derivedTags)}]";
		}

		TransitionToZone(nextZone, derivedTags, isReturnToPrior: false);
	}

	private const float RydiaCycleFps = 5.75f;
	private float _rydiaCycleAccum;
	private int _rydiaCycleFrame;
	private float _rydiaFieldPhase;

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		if (!GetTree().Paused)
		{
			_playtimeSeconds += dt;
			if (_zoneTransitionCooldown > 0f)
				_zoneTransitionCooldown = Mathf.Max(0f, _zoneTransitionCooldown - dt);

			// Wrapped integer accumulator prevents long-session float TIME drift in shaders.
			float step = 1.0f / RydiaCycleFps;
			_rydiaCycleAccum += dt;
			while (_rydiaCycleAccum >= step)
			{
				_rydiaCycleAccum -= step;
				_rydiaCycleFrame = (_rydiaCycleFrame + 1) & 7; // 0..7 modulo 8
				RenderingServer.GlobalShaderParameterSet("rydia_cycle_frame", _rydiaCycleFrame);
			}

			// Slow, seamlessly looping marching-squares phase for terrain (faster slightly in volatile/aether zones).
			string activePrimary = ZoneManager.Instance?.CurrentZone?.PrimaryTag?.TagId ?? string.Empty;
			float morphSpeed = activePrimary.Contains("volatile", System.StringComparison.OrdinalIgnoreCase) ||
				activePrimary.Contains("flux", System.StringComparison.OrdinalIgnoreCase)
				? 0.22f
				: 0.12f;
			_rydiaFieldPhase = (_rydiaFieldPhase + dt * morphSpeed) % Mathf.Tau;
			RenderingServer.GlobalShaderParameterSet("rydia_field_phase", _rydiaFieldPhase);
		}

		// All control modes (Humanoid, ShipCapsule, Cube) are unified on _avatar.
		if (_unitFrameLayer != null && IsInstanceValid(_unitFrameLayer))
		{
			bool showHud = _starfallState == StarfallState.Gameplay &&
				(_battleSystem == null || !IsInstanceValid(_battleSystem) || !_battleSystem.Visible);
			_unitFrameLayer.Visible = showHud;
			if (showHud)
				RefreshSelfUnitFrame();
		}
		if (_avatar != null && IsInstanceValid(_avatar))
		{
			RenderingServer.GlobalShaderParameterSet("player_world_pos", _avatar.GlobalPosition);
			RenderingServer.GlobalShaderParameterSet("rydia_reactivity", 0.85f);
		}

		if (_dioramaOrbitLight != null && IsInstanceValid(_dioramaOrbitLight))
		{
			_dioramaLightPhase = (_dioramaLightPhase + dt * 0.45f) % Mathf.Tau;
			Node3D anchor = (_avatar != null && _avatar.Visible) ? _avatar : _ship;
			if (anchor != null && IsInstanceValid(anchor))
			{
				Vector3 offset = new Vector3(Mathf.Cos(_dioramaLightPhase) * 6.0f, 3.8f, Mathf.Sin(_dioramaLightPhase) * 6.0f);
				_dioramaOrbitLight.GlobalPosition = anchor.GlobalPosition + offset;
			}
			float blend = 0.5f + 0.5f * Mathf.Sin(_dioramaLightPhase * 0.5f);
			Color orbColor = new Color("#F5B971").Lerp(new Color("#4FD1E8"), blend);
			_dioramaOrbitLight.LightColor = orbColor;
			if (_dioramaOrbitCube != null && IsInstanceValid(_dioramaOrbitCube))
			{
				_dioramaOrbitCube.RotateY(dt * 1.8f);
				_dioramaOrbitCube.RotateX(dt * 1.1f);
				if (_dioramaOrbitCube.MaterialOverride is StandardMaterial3D cm)
				{
					cm.AlbedoColor = orbColor;
					cm.Emission = orbColor;
				}
			}
		}

		UpdateStarfallSequence(dt);
	}

	public void UpdateStarfallSequence(float delta)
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

		// GM status updates: cryptic hints every ~4s during Starfall sequence (before gameplay)
		if (_starfallState != StarfallState.Gameplay)
		{
			_gmUpdateTimer += delta;
			if (_gmUpdateTimer >= GmUpdateInterval)
			{
				_gmUpdateTimer = 0.0f;
				DeliverGmStatusMessage();
			}
		}
	}

	public void UpdateOrbit(float delta)
	{
		_starfallTimer += delta;

		if (_starfallTimer < OrbitDuration)
		{
			// Sweeping vulture glide (half-circle over 12s so it never spins fast)
			float angle = (_starfallTimer / OrbitDuration) * Mathf.Pi;
			Vector3 orbitPos = new Vector3(
				ShipDropEnd.X + Mathf.Cos(angle) * 45f,
				ShipDropEnd.Y + 42f,
				ShipDropEnd.Z + Mathf.Sin(angle) * 45f
			);

			if (_cinematicCamera != null)
			{
				_cinematicCamera.GlobalPosition = orbitPos;
				_cinematicCamera.LookAt(ShipDropEnd, Vector3.Up);
			}
		}
		else
		{
			_starfallState = StarfallState.Intro;
			_starfallTimer = 0.0f;
			GD.Print("[Starfall] Starting ship drop sequence");
			SpawnShip();
		}
	}

	public void UpdateStarfallIntro(float delta)
	{
		_starfallTimer += delta;

		if (!_shipSpawned)
		{
			SpawnShip();
			return;
		}

		float groundHeight = GetTerrainHeightAt(_ship.GlobalPosition.X, _ship.GlobalPosition.Z);
		float landingY = groundHeight + 0.5f; // Rest flush on top of terrain (0.5f = ship half-height)

		if (_starfallTimer < IntroDuration)
		{
			float t = _starfallTimer / IntroDuration;
			// Ease-in drop from ShipSpawnHeight (400) directly to landingY (never below terrain)
			float shipY = Mathf.Lerp(ShipSpawnHeight, landingY, t * t);
			_ship.GlobalPosition = new Vector3(_ship.GlobalPosition.X, shipY, _ship.GlobalPosition.Z);

			if (_cinematicCamera != null)
			{
				_cinematicCamera.LookAtFromPosition(IntroCamAnchor, _ship.GlobalPosition, Vector3.Up);

				if (!_cameraLockedToShip && _ship.GlobalPosition.Y <= SkyboxEntryY)
				{
					LockCameraToShip();
				}
			}
		}
		else
		{
			// Lock ship flush on the landing pad surface
			_ship.GlobalPosition = new Vector3(_ship.GlobalPosition.X, landingY, _ship.GlobalPosition.Z);

			OnShipLanded();

			// Enable MMO gameplay camera rig immediately
			if (_avatar?.CameraRig != null)
			{
				_avatar.CameraRig.PlayerBody = _avatar;
				_avatar.CameraRig.IsGameplayActive = true;
			}

			_starfallState = StarfallState.Handoff;
			_starfallTimer = 0.0f;
			GD.Print("[Starfall] Starting camera handoff sequence");

			StartHandoffTween();
		}
	}

	public void UpdateStarfallHandoff(float delta)
	{
		// Driven by StartHandoffTween() which calls FinishHandoff() on completion.
	}

	public void UpdateGameplayCamera(float delta)
	{
		if (_camera == null || _avatar == null)
			return;

		// MmoPlayerCameraRig handles its own look and follow in _Process.
		// This method is kept for compatibility but no longer needed.
	}

	public void OnResumePressed()
	{
		SetPause(false);
	}

	public void OnSavePressed()
	{
		var zone = ZoneManager.Instance?.CurrentZone;
		Vector3 avatarPos = _avatar != null ? _avatar.GlobalPosition : ShipDropEnd;
		float avatarYaw = _avatar != null ? _avatar.Rotation.Y : 0f;

		SaveManager.Instance.SaveSlot(
			SaveManager.Instance.ActiveSlotId,
			_playtimeSeconds,
			_storySeed,
			ZoneManager.Instance?.WorldSeed ?? 12345,
			zone?.Id ?? "origin_planet",
			zone?.Name ?? "Home World",
			avatarPos,
			avatarYaw,
			WorldBlackboard.Instance?.Flags);
	}

	/// <summary>
	/// Restores playtime, seeds, blackboard flags, zone seed, and avatar transform from SaveManager.ActiveSaveData.
	/// Falls back safely to ShipDropEnd if any field is missing.
	/// </summary>
	private void ApplyActiveSave()
	{
		var data = SaveManager.Instance?.ActiveSaveData;
		if (data == null || data.Count == 0)
		{
			if (_avatar != null)
				_avatar.GlobalPosition = ShipDropEnd + new Vector3(0f, 1.0f, 0f);
			LogControllerTrace("ApplyActiveSave");
			return;
		}

		if (data.TryGetValue("playtime_seconds", out Variant pt))
			_playtimeSeconds = pt.AsSingle();

		if (data.TryGetValue("story_seed", out Variant ss))
			_storySeed = ss.AsInt32();

		if (data.TryGetValue("world_seed", out Variant ws) && ZoneManager.Instance != null)
			ZoneManager.Instance.WorldSeed = ws.AsInt32();

		int savedTier = SaveManager.Instance?.GetUnlockedFidelityTier() ?? 0;
		EnsureEvolutionDriver();
		_evolutionDriver.SetUnlockedTier(savedTier, StarLight.Instance);

		if (data.TryGetValue("blackboard_flags", out Variant bf) && bf.VariantType == Variant.Type.Dictionary && WorldBlackboard.Instance != null)
		{
			WorldBlackboard.Instance.Flags.Clear();
			foreach (var kvp in bf.AsGodotDictionary())
			{
				if (kvp.Key.VariantType == Variant.Type.String && kvp.Value.VariantType == Variant.Type.String)
					WorldBlackboard.Instance.Flags[kvp.Key.AsString()] = kvp.Value.AsString();
			}
		}

		if (_avatar != null)
		{
			Vector3 pos = ShipDropEnd + new Vector3(0f, 1.0f, 0f);
			if (data.TryGetValue("avatar_pos", out Variant ap) && ap.VariantType == Variant.Type.Dictionary)
			{
				var posDict = ap.AsGodotDictionary();
				if (posDict.ContainsKey("x") && posDict.ContainsKey("y") && posDict.ContainsKey("z"))
					pos = new Vector3(posDict["x"].AsSingle(), posDict["y"].AsSingle(), posDict["z"].AsSingle());
			}
			_avatar.GlobalPosition = pos;

			if (data.TryGetValue("avatar_yaw", out Variant ay))
				_avatar.Rotation = new Vector3(_avatar.Rotation.X, ay.AsSingle(), _avatar.Rotation.Z);

			if (SceneManager.Instance != null && !SceneManager.Instance.PendingStarfallIntro)
			{
				_avatar.InputLocked = false;
				if (_avatar.CameraRig != null)
					_avatar.CameraRig.IsGameplayActive = true;
				Input.MouseMode = Input.MouseModeEnum.Visible;
			}
			EnsureBodyAboveTerrain(_avatar, clearance: 2.2f);
		}
		LogControllerTrace("ApplyActiveSave");
	}

	private SettingsMenu _settingsOverlay;

	private void OnEscapeWhenPaused()
	{
		if (_settingsOverlay != null && IsInstanceValid(_settingsOverlay))
			_settingsOverlay.CloseOverlay();
		else
			OnResumePressed();
	}

	public void OnSettingsPressed()
	{
		if (_settingsOverlay != null && IsInstanceValid(_settingsOverlay))
			return;

		var scene = GD.Load<PackedScene>(SceneManager.SettingsMenuPath);
		if (scene == null)
			return;

		_settingsOverlay = scene.Instantiate<SettingsMenu>();
		_settingsOverlay.IsModalOverlay = true;
		_settingsOverlay.ProcessMode = Node.ProcessModeEnum.Always;
		_settingsOverlay.Closed += () =>
		{
			_settingsOverlay = null;
			if (_pausePanel != null)
			{
				_pausePanel.Visible = true;
				GetNode<Button>("PauseLayer/VBox/PausePanel/VBox/PauseOptionsButton").GrabFocus();
			}
		};

		if (_pausePanel != null)
			_pausePanel.Visible = false;
		_pauseLayer.AddChild(_settingsOverlay);
	}

	public void OnMainMenuPressed()
	{
		SetPause(false);
		SceneManager.Instance.GoTo(SceneManager.MainMenuPath);
	}

	public void OnQuitPressed()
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
					// Let active combat prototype handle Escape to exit battle cleanly.
					if (_battleSystem != null && _battleSystem.Visible)
						break;
					// Close topmost open overlay menu first: Jobs -> Path -> Character Sheet -> Pause.
					var jobsOverlay = GetTree()?.CurrentScene?.GetNodeOrNull<CanvasLayer>(CelestialHearts2.UI.Progression.JobDeckPanel.OverlayNodeName);
					if (jobsOverlay != null && jobsOverlay.Visible)
					{
						jobsOverlay.Visible = false;
						break;
					}
					var pathOverlay = GetTree()?.CurrentScene?.GetNodeOrNull<CanvasLayer>(CelestialHearts2.Ui.Progression.ProgressionTreeController.OverlayNodeName);
					if (pathOverlay != null && pathOverlay.Visible)
					{
						pathOverlay.Visible = false;
						break;
					}
					if (_sheetPanel != null && _sheetPanel.IsOpen)
						_sheetPanel.Close();
					else if (_currentTarget != null && !GetTree().Paused)
					{
						SetTarget(null);
						GetViewport().SetInputAsHandled();
					}
					else
						TogglePause();
					break;
				case Key.F1:
					if (_starfallState == StarfallState.Gameplay && _playerEntity is ITargetable selfTarget)
						SetTarget(selfTarget);
					break;
				case Key.Tab:
					if (_battleSystem != null && _battleSystem.Visible)
						break;
					OnKeyTabPressed();
					break;
				case Key.I:
					_sheetPanel.Toggle(CharacterSheetPanel.Face.Inventory);
					break;
				case Key.C:
					_sheetPanel.Toggle(CharacterSheetPanel.Face.Sheet);
					break;
				case Key.P:
					CelestialHearts2.Ui.Progression.ProgressionTreeController.ToggleOverlay(GetTree());
					break;
			}

			// Pre-beta shortcut: press F5 (future QuickSave) or Enter during Starfall to skip straight to Gameplay like --quick.
			if ((key.Keycode == Key.F5 || key.Keycode == Key.Enter) && _starfallState != StarfallState.Gameplay)
			{
				GD.Print("[Starfall] F5/Enter skip triggered (same as --quick)");
				RunQuickStartBypass();
			}

		}

		// Look modes are hold-driven: middle = look only, right = look + move. LMB fires buster.
		if (@event is InputEventMouseButton mb)
		{
			if (mb.ButtonIndex == MouseButton.Middle)
				_lookOnly = mb.Pressed;
			else if (mb.ButtonIndex == MouseButton.Right)
				_lookMove = mb.Pressed;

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
		if (paused)
			GetNode<Button>("PauseLayer/VBox/PausePanel/VBox/ResumeButton").GrabFocus();
	}

	private void SetPause(bool paused)
	{
		GetTree().Paused = paused;
		if (_pausePanel != null)
			_pausePanel.Visible = paused;

		if (paused)
		{
			_lookOnly = false;
			_lookMove = false;
			if (_avatar != null)
				_avatar.MouseWish = Vector3.Zero;
			Input.MouseMode = Input.MouseModeEnum.Visible;
		}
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
		GD.Print(sb.ToString());
	}

	public bool IsIntroCameraValid() => _cinematicCamera != null && _cinematicCamera.Current == true;
	public bool IsGameplayRigActive() => _camera != null;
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
		if (SceneManager.Instance != null)
			SceneManager.Instance.PendingStarfallIntro = true;
		SpawnInitialChunks();
		StartOrbitSequence();
	}

	// Spawn initial terrain chunks around ship drop location (1 central + 6 surrounding)
	private void SpawnInitialChunks()
	{
		if (_cartographer == null || _scatter == null) return;

		_cartographer.Target = _avatar;
		_scatter.Target = _avatar;
		_scatter.SampleTerrainHeight = GetTerrainHeightAt;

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
		string weaveTag = ZoneManager.AetherWeave != null
			? CartographerMath.CombineSeed64((ulong)(uint)_cartographer._terrainBaseSeed, ZoneManager.Instance?.CurrentZone?.Id ?? "").ToString()
			: "0";

		// WHAT: Forge initial chunks using the shared _terrainBaseSeed instead of a per-cell seed.
		// WHY: Deriving a unique seed per cell caused each chunk to sample a completely different
		//      noise field, producing vertical cliff seams/tears between neighboring chunks.
		// HOW: Pass _cartographer._terrainBaseSeed with each chunk's worldOffset so all 9 chunks
		//      form one continuous heightfield.
		float chunkWorldSize = _cartographer.ChunkGridSize * _cartographer.ChunkCellSize;
		foreach (var cell in initialCells)
		{
			Vector2 worldOffset = new Vector2(cell.X * chunkWorldSize, cell.Y * chunkWorldSize);
			var chunkBounds = new Rect2(worldOffset.X, worldOffset.Y, chunkWorldSize, chunkWorldSize);
			var activeSites = new System.Collections.Generic.List<SpitefulCartography.WorldFeatureSite>(
				_cartographer.Manifest.GetSitesInBounds(chunkBounds));
			var data = LithoForgeBasalt.Forge(_cartographer._terrainBaseSeed, worldOffset, (int)_cartographer.ChunkGridSize, _cartographer.ChunkCellSize, padRadius: 12f, activeSites: activeSites);
			_cartographer.SpawnChunk(cell, data);
		}

		GD.Print($"[Game] Spawned {initialCells.Length} initial chunks around ship drop");
	}

	/// <summary>
	/// Wires MonsterFactory, EncounterTriggerBridge, and MonsterNpcPool into the live overworld
	/// and spawns a small pack of roaming test monsters with dual-evolution VoidFlux visuals.
	/// </summary>
	private int SpawnRoamingWaveForZone(Zone zone, Vector3 center)
	{
		if (_monsterPool == null || _monsterFactory == null || _encounterBridge == null)
			return 0;

		var zoneTags = new List<string>();
		if (zone?.PrimaryTag?.TagId != null) zoneTags.Add(zone.PrimaryTag.TagId);
		if (zone?.PrimaryTag?.FluxAbilityName != null) zoneTags.Add(zone.PrimaryTag.FluxAbilityName);
		var zoneCtx = zone != null
			? new ZoneVisualContext
			{
				Seed = zone.DerivedPaletteSeed,
				ZoneId = zone.Id,
				AetherTags = zoneTags,
				TraceryDescriptors = !string.IsNullOrEmpty(zone.Description) ? new[] { zone.Description } : System.Array.Empty<string>()
			}
			: ZoneVisualContext.FromSeed(1337, "origin_planet");

		string fluxTag = zone?.PrimaryTag?.FluxAbilityName ?? "VoidFlux";
		var archetypeList = new List<string>(_monsterFactory.ArchetypeIds);
		if (archetypeList.Count == 0)
			archetypeList.Add("iron_sentinel");

		int maxAllowed = GmBrain.Instance?.MaxActiveRoamingEnemies ?? 8;
		int seed = Mathf.Abs((zone?.DerivedTerrainSeed ?? 1337) ^ 0x5A3C);
		int desired = Mathf.Clamp(4 + (seed % 3), 4, 6); // 4..6 enemies per wave
		int toSpawn = Mathf.Clamp(desired, 0, Mathf.Max(0, maxAllowed - _monsterPool.ActiveCount));

		for (int i = 0; i < toSpawn; i++)
		{
			float angle = (Mathf.Tau / Mathf.Max(1, toSpawn)) * i + ((seed % 31) * 0.1f);
			float dist = 18f + ((seed + i * 11) % 14);
			float wx = center.X + Mathf.Cos(angle) * dist;
			float wz = center.Z + Mathf.Sin(angle) * dist;
			float wy = GetTerrainHeightAt(wx, wz);

			string archetypeId = archetypeList[(seed + i) % archetypeList.Count];
			int dangerTier = i % 3;

			var npc = _monsterPool.Acquire(
				_encounterBridge,
				new Vector3(wx, wy, wz),
				archetypeId,
				behavior: OverworldMonsterNpc.AiBehaviorMode.Wander);
			npc.GroundToY(wy);

			var sharedMat = _monsterPool.GetOrCreateEvolutionMaterial(archetypeId, zoneCtx);
			npc.ApplyEvolutionVisuals(zoneCtx, dangerTier, fluxTag: fluxTag, sharedMaterial: sharedMat);
		}

		return toSpawn;
	}

	private void SetupMonsters()
	{
		_monsterFactory = new MonsterFactory("res://data/enemies.json");

		_battleSystem = new CtbEncounterPrototype
		{
			Name = "CtbEncounterPrototype",
			EmbeddedInOverworld = true,
			SetPrimaryTerrainVisible = visible =>
			{
				if (_cartographer != null && IsInstanceValid(_cartographer))
					_cartographer.Visible = visible;
			}
		};
		AddChild(_battleSystem);
		_battleSystem.OnEncounterStarted += OnBattleEncounterStarted;
		_battleSystem.OnEncounterFinished += OnBattleEncounterFinished;

		_encounterBridge = new EncounterTriggerBridge
		{
			Name = "EncounterTriggerBridge",
			BattleSystemPath = _battleSystem.GetPath()
		};
		_encounterBridge.CreateEnemiesFromFactory = key => _monsterFactory.CreateEncounterGroup(key, dangerTier: 1);
		_encounterBridge.FetchPartyFromEntityStats = () => new List<(string, string, int, int, IEnumerable<string>)>
		{
			("player_pilot", "Wheels", 18, 120, System.Array.Empty<string>())
		};
		_encounterBridge.FetchActiveWorldFlags = () =>
		{
			var flags = new HashSet<string>();
			if (WorldBlackboard.Instance != null)
				foreach (var kvp in WorldBlackboard.Instance.Flags)
					flags.Add(kvp.Key);
			return flags;
		};
		AddChild(_encounterBridge);

		_monsterPool = new MonsterNpcPool { Name = "MonsterNpcPool", InitialPoolSize = 8 };
		AddChild(_monsterPool);

		int spawned = SpawnRoamingWaveForZone(ZoneManager.Instance?.CurrentZone, ShipDropEndBase);
		GD.Print($"[Game] Spawned {spawned} roaming monsters ({_monsterFactory.ArchetypeCount} archetypes loaded).");

		if (GmBrain.Instance != null)
		{
			GmBrain.Instance.ActiveRoamingEnemyCountProvider = () =>
				IsInstanceValid(this) && _monsterPool != null && IsInstanceValid(_monsterPool) ? _monsterPool.ActiveCount : 0;
			GmBrain.Instance.IsInCombatOrMenuProvider = () =>
			{
				if (!IsInstanceValid(this)) return false;
				var tree = GetTree();
				if (tree != null && tree.Paused) return true;
				if (_starfallState != StarfallState.Gameplay) return true;
				return _battleSystem != null && IsInstanceValid(_battleSystem) && _battleSystem.Visible;
			};
			GmBrain.Instance.EncounterSpawnRequested -= OnGmEncounterSpawnRequested;
			GmBrain.Instance.EncounterSpawnRequested += OnGmEncounterSpawnRequested;
		}
	}

	private void OnGmEncounterSpawnRequested(SkeletonGreen.Core.Commands.SpawnEncounterCommand cmd)
	{
		if (_monsterPool == null || !IsInstanceValid(_monsterPool) || _encounterBridge == null || _monsterFactory == null)
			return;

		int cap = GmBrain.Instance?.MaxActiveRoamingEnemies ?? 8;
		int remaining = cap - _monsterPool.ActiveCount;
		if (remaining <= 0)
			return;

		var zone = ZoneManager.Instance?.CurrentZone;
		var zoneTags = new List<string>();
		if (zone?.PrimaryTag?.TagId != null) zoneTags.Add(zone.PrimaryTag.TagId);
		if (zone?.PrimaryTag?.FluxAbilityName != null) zoneTags.Add(zone.PrimaryTag.FluxAbilityName);
		var zoneCtx = zone != null
			? new ZoneVisualContext
			{
				Seed = zone.DerivedPaletteSeed,
				ZoneId = zone.Id,
				AetherTags = zoneTags,
				TraceryDescriptors = !string.IsNullOrEmpty(zone.Description) ? new[] { zone.Description } : System.Array.Empty<string>()
			}
			: ZoneVisualContext.FromSeed(1337, "origin_planet");
		string fluxTag = zone?.PrimaryTag?.FluxAbilityName ?? "VoidFlux";

		var archetypes = new List<string>(_monsterFactory.ArchetypeIds);
		if (archetypes.Count == 0)
			archetypes.Add("iron_sentinel");

		Vector3 anchor = _avatar != null && IsInstanceValid(_avatar) ? _avatar.GlobalPosition : ShipDropEndBase;
		if (ControlMode == ActiveControlMode.ShipCapsule && _shipController != null && IsInstanceValid(_shipController))
			anchor = _shipController.GlobalPosition;
		else if (ControlMode == ActiveControlMode.Cube && _cubeAvatar != null && IsInstanceValid(_cubeAvatar))
			anchor = _cubeAvatar.GlobalPosition;

		int toSpawn = Mathf.Min(remaining, 2);
		var rng = new RandomNumberGenerator();
		rng.Randomize();
		for (int i = 0; i < toSpawn; i++)
		{
			float angle = rng.RandfRange(0f, Mathf.Tau);
			float dist = rng.RandfRange(18f, 32f);
			float wx = anchor.X + Mathf.Cos(angle) * dist;
			float wz = anchor.Z + Mathf.Sin(angle) * dist;
			float wy = GetTerrainHeightAt(wx, wz) + 0.2f;

			string archetypeId = archetypes[rng.RandiRange(0, archetypes.Count - 1)];
			int dangerTier = Mathf.Clamp(cmd.ThreatTier - 1, 0, 2);
			var npc = _monsterPool.Acquire(
				_encounterBridge,
				new Vector3(wx, wy, wz),
				archetypeId,
				behavior: OverworldMonsterNpc.AiBehaviorMode.Wander);
			var sharedMat = _monsterPool.GetOrCreateEvolutionMaterial(archetypeId, zoneCtx);
			npc.ApplyEvolutionVisuals(zoneCtx, dangerTier, fluxTag: fluxTag, sharedMaterial: sharedMat);
		}
	}

	private void OnBattleEncounterStarted()
	{
		// Stage battle arena at the active controller body's current world position.
		Vector3 center = ShipDropEndBase;
		if (ControlMode == ActiveControlMode.ShipCapsule && _shipController != null && IsInstanceValid(_shipController))
			center = _shipController.GlobalPosition;
		else if (ControlMode == ActiveControlMode.Cube && _cubeAvatar != null && IsInstanceValid(_cubeAvatar))
			center = _cubeAvatar.GlobalPosition;
		else if (_avatar != null && IsInstanceValid(_avatar))
			center = _avatar.GlobalPosition;
		if (_battleSystem != null && IsInstanceValid(_battleSystem))
			_battleSystem.StageArenaAt(center);

		// Mute all overworld controllers during combat so no body (capsule/ship/cube) can fire buster shots.
		if (_avatar != null && IsInstanceValid(_avatar))
		{
			_avatar.InputLocked = true;
			_avatar.SetPhysicsProcess(false);
			_avatar.SetProcessUnhandledInput(false);
		}
		if (_shipController != null && IsInstanceValid(_shipController))
		{
			_shipController.SetPhysicsProcess(false);
			_shipController.SetProcessUnhandledInput(false);
		}
		if (_cubeAvatar != null && IsInstanceValid(_cubeAvatar))
		{
			_cubeAvatar.SetPhysicsProcess(false);
			_cubeAvatar.SetProcessUnhandledInput(false);
		}
		Input.MouseMode = Input.MouseModeEnum.Visible;
		GetViewport()?.GuiReleaseFocus();
	}

	private void OnBattleEncounterFinished(EncounterResult result)
	{
		if (result != null)
		{
			CharacterSheetManager.Instance?.AwardCombatRewards(new CombatRewardInput(
				Victory: result.Victory,
				BrokenLimbCount: result.BrokenLimbCount,
				ReactionTriggers: result.ReactionTriggers,
				TurnCount: Mathf.Max(1, result.TurnCount)));
		}
		if (result?.RemainingPartyHp != null && result.RemainingPartyHp.TryGetValue("player_pilot", out int remHp))
			UpdatePlayerHealthRatio(remHp / 120.0f);

		if (_battleSystem != null)
			_battleSystem.Visible = false;

		if (_cartographer != null && IsInstanceValid(_cartographer))
			_cartographer.Visible = true;

		if (_camera != null)
			_camera.Current = true;

		SetActiveController(ControlMode);
	}

	// Trigger camera state logging (for MCP inspection or debugging)
	public void InspectCameras() => LogCameraState();

	public enum ActiveControlMode
	{
		Humanoid = 0,
		ShipCapsule = 1,
		Cube = 2
	}

	private OmniLight3D _dioramaOrbitLight;
	private MeshInstance3D _dioramaOrbitCube;
	private float _dioramaLightPhase;
	private Node3D _activeShipHull;
	private Node3D _hookBeaconNode;
	private Vector3 _hookBeaconPos;
	private bool _hasHookBeacon;
	private CelestialHearts2.Scripts.CubeController _cubeAvatar;
	private CelestialHearts2.Scripts.ShipController _shipController;
	private ZoneMarker _shipBayMarker;
	public ActiveControlMode ControlMode { get; private set; } = ActiveControlMode.ShipCapsule;

	private void ApplySpawnClearanceGuard()
	{
		CharacterBody3D active = ControlMode switch
		{
			ActiveControlMode.ShipCapsule => _shipController,
			ActiveControlMode.Cube => _cubeAvatar,
			_ => _avatar
		};
		if (active == null || !IsInstanceValid(active))
			return;

		bool nearDock = _shipBayMarker != null && IsInstanceValid(_shipBayMarker) &&
			active.GlobalPosition.DistanceTo(_shipBayMarker.GlobalPosition) < 2.5f;
		bool nearShip = _ship != null && IsInstanceValid(_ship) &&
			active.GlobalPosition.DistanceTo(_ship.GlobalPosition) < 2.5f;

		if (nearDock || nearShip)
		{
			Vector3 nudged = active.GlobalPosition + new Vector3(0f, 0.5f, 3.5f);
			active.GlobalPosition = nudged;
			GD.Print($"[ControllerTrace] SpawnClearanceGuard nudged {active.Name} to {nudged}");
		}
	}

	private void LogControllerTrace(string source)
	{
		string a = _avatar != null && IsInstanceValid(_avatar)
			? $"vis={_avatar.Visible},phys={_avatar.IsPhysicsProcessing()},unh={_avatar.IsProcessingUnhandledInput()},lock={_avatar.InputLocked},pos={_avatar.GlobalPosition}"
			: "null";
		string s = _shipController != null && IsInstanceValid(_shipController)
			? $"vis={_shipController.Visible},phys={_shipController.IsPhysicsProcessing()},unh={_shipController.IsProcessingUnhandledInput()},pos={_shipController.GlobalPosition}"
			: "null";
		string c = _cubeAvatar != null && IsInstanceValid(_cubeAvatar)
			? $"vis={_cubeAvatar.Visible},phys={_cubeAvatar.IsPhysicsProcessing()},unh={_cubeAvatar.IsProcessingUnhandledInput()},pos={_cubeAvatar.GlobalPosition}"
			: "null";
		string rigBody = _avatar?.CameraRig?.PlayerBody?.Name ?? "null";
		string shipCode = SaveManager.Instance?.GetSelectedShipCodename() ?? "null";
		GD.Print($"[ControllerTrace:{source}] mode={ControlMode} rigBody={rigBody} savedShip={shipCode} | avatar=({a}) | ship=({s}) | cube=({c})");
	}

	public static ActiveControlMode ControlModeFromPrimitive(CelestialHearts2.ShipAi.PrimitiveGeometryType geometry) =>
		geometry switch
		{
			CelestialHearts2.ShipAi.PrimitiveGeometryType.Capsule => ActiveControlMode.ShipCapsule,
			CelestialHearts2.ShipAi.PrimitiveGeometryType.Cube => ActiveControlMode.Cube,
			_ => ActiveControlMode.Humanoid
		};

	/// <summary>
	/// Routes ALL control modes (Humanoid, ShipCapsule, Cube) through the single unified PlayerAvatar MMO body
	/// using ControlProfile presets. Legacy ShipController and CubeController nodes remain parked and inert.
	/// </summary>
	public void SetActiveController(ActiveControlMode mode)
	{
		ControlMode = mode;
		if (_avatar == null || !IsInstanceValid(_avatar))
			return;

		// Keep legacy separate controller bodies inert so only the unified MMO body owns physics, input, and "player" group.
		if (_shipController != null && IsInstanceValid(_shipController))
		{
			_shipController.SetPhysicsProcess(false);
			_shipController.SetProcessUnhandledInput(false);
			_shipController.Visible = false;
			if (_shipController.IsInGroup("player")) _shipController.RemoveFromGroup("player");
		}
		if (_cubeAvatar != null && IsInstanceValid(_cubeAvatar))
		{
			_cubeAvatar.SetPhysicsProcess(false);
			_cubeAvatar.SetProcessUnhandledInput(false);
			_cubeAvatar.Visible = false;
			if (_cubeAvatar.IsInGroup("player")) _cubeAvatar.RemoveFromGroup("player");
		}

		// Unified _avatar owns all gameplay modes.
		_avatar.InputLocked = false;
		_avatar.SetPhysicsProcess(true);
		_avatar.SetProcessUnhandledInput(true);
		_avatar.Visible = true;
		if (!_avatar.IsInGroup("player")) _avatar.AddToGroup("player");

		if (_ship != null && IsInstanceValid(_ship))
			_ship.Visible = mode != ActiveControlMode.ShipCapsule;

		ControlProfile profile = mode switch
		{
			ActiveControlMode.ShipCapsule => ControlProfile.ShipCapsulePreset(),
			ActiveControlMode.Cube => ControlProfile.CubePreset(),
			_ => ControlProfile.HumanoidPreset()
		};
		_avatar.ApplyControlProfile(profile, _activeShipHull, _ship);

		// Zero downward Y spike on swap and ensure we sit cleanly above terrain.
		if (_avatar.Velocity.Y < 0f)
			_avatar.Velocity = new Vector3(_avatar.Velocity.X, 0f, _avatar.Velocity.Z);
		EnsureBodyAboveTerrain(_avatar, clearance: 0.35f, minBelowThreshold: 0.5f);

		SetStreamTarget(_avatar);
		_avatar.CameraRig?.RetargetBody(_avatar);

		StarLight.Instance?.EmitAction(
			"controller_swapped",
			nameof(Game),
			new System.Collections.Generic.Dictionary<string, string>
			{
				["mode"] = mode.ToString(),
				["unified_mmo"] = "true"
			});
		LogControllerTrace("SetActiveController");
	}

	/// <summary>Unified ship swap seam: persists codename, rebuilds hull via ShipAssembler, emits ship_swapped.</summary>
	public void SwapActiveShip(string codename, bool emitEvent = true)
	{
		string safe = string.IsNullOrWhiteSpace(codename) ? "KEEL-0" : codename;
		SaveManager.Instance?.SetSelectedShipCodename(safe);

		if (_ship != null && IsInstanceValid(_ship))
		{
			if (_activeShipHull != null && IsInstanceValid(_activeShipHull))
				_activeShipHull.QueueFree();

			int seed = CelestialHearts2.Systems.Tracery.TracerySeedRegistry.Derive(
				ZoneManager.Instance?.WorldSeed ?? 1337, "ship:" + safe);
			var cfg = new ShipConfig(
				ShipId: safe,
				Callsign: safe,
				Seed: seed,
				FluxTag: safe.Contains("VOID") ? "void" : "lunar",
				BaseShape: safe.Contains("CAP") ? "capsule" : "box",
				HullScale: 1.0f,
				FidelityTier: VisualFidelityTier.Pixel16Bit,
				EquippedParts: new System.Collections.Generic.Dictionary<ShipPartSlot, ShipPartRef>(),
				NarrativeTagIds: System.Array.Empty<string>(),
				Traits: new System.Collections.Generic.Dictionary<string, string>());
			_activeShipHull = ShipAssembler.BuildHull(cfg);
			Node hullParent = _ship;
			hullParent.AddChild(_activeShipHull);
			_activeShipHull.Position = Vector3.Zero;
			_activeShipHull.Rotation = Vector3.Zero;
			if (ControlMode == ActiveControlMode.ShipCapsule && _avatar != null && IsInstanceValid(_avatar))
				_avatar.ApplyControlProfile(ControlProfile.ShipCapsulePreset(), _activeShipHull, _ship);
		}

		string upper = safe.ToUpperInvariant();
		string fluxTag = upper.Contains("VOID") ? "VoidFlux"
			: upper.Contains("SOL") ? "SolarFlux"
			: upper.Contains("ASTR") ? "AstralFlux"
			: upper.Contains("TERRA") ? "TerraNova"
			: "LunarFlux";
		WorldBlackboard.Instance?.SetFlag("ship.flux", fluxTag);
		GmBrain.Instance?.SyncActiveShipAgent(safe);
		if (_avatar != null && IsInstanceValid(_avatar))
		{
			var sprite = _avatar.GetNodeOrNull<CelestialHearts2.Systems.Visuals.RetroSpriteAnimator3D>("RetroSpriteAnimator3D")
				?? _avatar.GetNodeOrNull<CelestialHearts2.Systems.Visuals.RetroSpriteAnimator3D>("MmoPlayerController/RetroSpriteAnimator3D");
			if (sprite != null && IsInstanceValid(sprite))
				sprite.Configure(safe, ControlMode == ActiveControlMode.ShipCapsule, _avatar.ActiveProfile?.VisualScale ?? 1.0f);
		}
		Color wakeAccent = StarShipEvolutionDriver.ResolveFluxAccent(fluxTag);
		if (_cartographer != null && IsInstanceValid(_cartographer))
		{
			foreach (var pair in _cartographer._activeChunks.Values)
				if (pair.Mesh?.MaterialOverride is ShaderMaterial sm && sm.Shader?.ResourcePath?.Contains("rydia_surface") == true)
					sm.SetShaderParameter("wake_accent_color", wakeAccent);
		}

		if (emitEvent)
		{
			StarLight.Instance?.EmitAction(
				"ship_swapped",
				nameof(Game),
				new System.Collections.Generic.Dictionary<string, string> { ["codename"] = safe });
		}
	}

	/// <summary>Unified identity swap seam shared by player/GM swaps.</summary>
	public void SwapActiveIdentity(GameEntity next)
	{
		if (next == null) return;
		_youEntity?.Become(next);
		WorldBlackboard.Instance?.SetFlag("player.identity", next.DisplayName);
	}

	/// <summary>Teleports the player to the active SeedExplorationHookCommand beacon and completes arrival.</summary>
	public void WarpToActiveHook()
	{
		if (!_hasHookBeacon || _avatar == null || !IsInstanceValid(_avatar))
			return;

		_avatar.GlobalPosition = _hookBeaconPos + new Vector3(0f, 1.8f, 2.2f);
		StarLight.Instance?.EmitAction(
			"hook_reached",
			nameof(Game),
			new System.Collections.Generic.Dictionary<string, string> { ["quest_id"] = "hook_anomaly" });
	}

	private void OnGameActionEvent(ActionEventPayload evt)
	{
		if (evt.ActionId == "exploration_hook_seeded")
		{
			Vector3 basePos = _avatar != null && IsInstanceValid(_avatar) ? _avatar.GlobalPosition : ShipDropEnd;
			float bx = basePos.X + 14f;
			float bz = basePos.Z - 12f;
			float by = GetTerrainHeightAt(bx, bz);
			_hookBeaconPos = new Vector3(bx, by, bz);
			_hasHookBeacon = true;

			if (_hookBeaconNode != null && IsInstanceValid(_hookBeaconNode))
				_hookBeaconNode.QueueFree();

			_hookBeaconNode = new Node3D { Name = "ExplorationHookBeacon" };
			var mat = new StandardMaterial3D
			{
				AlbedoColor = new Color("#4FD1E8"),
				EmissionEnabled = true,
				Emission = new Color("#4FD1E8"),
				EmissionEnergyMultiplier = 2.6f
			};
			_hookBeaconNode.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.55f, Height = 5.0f }, MaterialOverride = mat, Position = new Vector3(0f, 2.5f, 0f) });
			var hitBody = new HookBeaconTarget();
			hitBody.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.9f, Height = 5.0f }, Position = new Vector3(0f, 2.5f, 0f) });
			_hookBeaconNode.AddChild(hitBody);
			AddChild(_hookBeaconNode);
			_hookBeaconNode.GlobalPosition = _hookBeaconPos;
		}
	}

	private sealed partial class HookBeaconTarget : StaticBody3D, CelestialHearts2.Systems.Combat.IBusterTarget
	{
		public void OnBusterHit(CelestialHearts2.Systems.Combat.BusterHitContext hit)
		{
			StarLight.Instance?.EmitAction(
				"anomaly_blasted",
				nameof(HookBeaconTarget),
				new System.Collections.Generic.Dictionary<string, string> { ["quest_id"] = "hook_anomaly" });
		}
	}

	private void SetupDioramaAtmosphere()
	{
		var envNode = GetNodeOrNull<WorldEnvironment>("WorldEnvironment");
		if (envNode == null)
		{
			envNode = new WorldEnvironment { Name = "WorldEnvironment" };
			AddChild(envNode);
		}

		if (envNode.Environment == null)
			envNode.Environment = new Godot.Environment();

		var env = envNode.Environment;
		env.AmbientLightSource = Godot.Environment.AmbientSource.Color;
		env.AmbientLightColor = new Color("#1A2742");
		env.AmbientLightEnergy = 0.42f;
		env.FogEnabled = true;
		env.FogLightColor = new Color("#081120"); // Midnight Indigo
		env.FogDensity = 0.0045f;
		env.FogSkyAffect = 0.35f;

		_dioramaOrbitLight = new OmniLight3D
		{
			Name = "DioramaOrbitLight",
			OmniRange = 22.0f,
			LightEnergy = 2.4f,
			LightColor = new Color("#F5B971"),
			ShadowEnabled = false
		};
		_dioramaOrbitCube = new MeshInstance3D
		{
			Name = "DioramaOrbitCube",
			Mesh = new BoxMesh { Size = new Vector3(0.28f, 0.28f, 0.28f) },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color("#F5B971"),
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
				EmissionEnabled = true,
				Emission = new Color("#F5B971"),
				EmissionEnergyMultiplier = 2.2f
			}
		};
		_dioramaOrbitLight.AddChild(_dioramaOrbitCube);
		AddChild(_dioramaOrbitLight);
	}

	private bool ShouldQuickStart()
	{
		if (QuickStartInDebug && OS.IsDebugBuild())
			return true;

		foreach (string arg in OS.GetCmdlineArgs())
		{
			if (string.Equals(arg, "--quick", System.StringComparison.OrdinalIgnoreCase))
				return true;
		}
		foreach (string arg in OS.GetCmdlineUserArgs())
		{
			if (string.Equals(arg, "--quick", System.StringComparison.OrdinalIgnoreCase))
				return true;
		}
		return false;
	}

	private void RunQuickStartBypass()
	{
		if (_ship != null)
		{
			_shipSpawned = true;
			_ship.GlobalPosition = ShipDropEnd;
			_ship.Visible = true;
			_ship.SetPhysicsProcess(false);
		}
		if (_avatar != null)
			SetStreamTarget(_avatar);
		else if (_ship != null)
			SetStreamTarget(_ship);

		FinishHandoff();
		GD.Print("[QuickStart] Bypassed Starfall intro -> StarfallState.Gameplay");
	}

	// Start 12-second orbit around landing pad before ship spawn
	private void StartOrbitSequence()
	{
		_starfallTimer = 0.0f;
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
		SwapActiveShip(SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0", emitEvent: false);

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
