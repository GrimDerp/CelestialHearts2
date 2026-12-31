using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Entitlements;
using CelestialHearts2.ShipAi;
using CelestialHearts2.Systems.Ships;
using CelestialHearts2.Systems.SpitefulCartography;
using CelestialHearts2.Systems.TerminalGui;

/// <summary>
/// Interactive ShipBay cutaway cube showcase scene (HTML Studio aesthetic).
/// Uses rydia_surface.gdshader for floor/walls/Row-7 animated ceiling, #081120 Midnight Indigo
/// atmosphere, orbiting Lantern Amber <-> Electric Cyan light, drag-to-orbit camera,
/// and live UV/cycle controls.
/// </summary>
public partial class ShipBayScene : Node3D
{
	private Node3D _turntable;
	private Node3D _shipNode;
	private Camera3D _camera;
	private OmniLight3D _orbitLight;
	private readonly List<ShaderMaterial> _roomMaterials = new();

	private float _camYaw = 0.0f;
	private float _camPitch = -0.20f;
	private float _camDist = 7.5f;
	private bool _dragging;
	private bool _turntablePaused;
	private bool _useObjectSpace = true;
	private float _cycleFps = 4.0f;
	private float _cycleAccum;
	private int _cycleFrame;
	private float _lightPhase;

	// Live config state + revert snapshot
	private string _selectedHull = "cube";
	private string _selectedFlux = "lunar";
	private string _selectedControlMode = "Humanoid";
	private string _selectedCodename = "KEEL-0";
	private readonly Dictionary<ShipPartSlot, string> _selectedParts = new()
	{
		[ShipPartSlot.Core] = "std_core",
		[ShipPartSlot.Wings] = "swept_fin",
		[ShipPartSlot.Prow] = "wedge_nose",
		[ShipPartSlot.Utility] = "scanner_pod",
		[ShipPartSlot.Pylon] = "twin_mount"
	};

	private string _snapHull = "cube";
	private string _snapFlux = "lunar";
	private string _snapControlMode = "Humanoid";
	private string _snapCodename = "KEEL-0";

	private readonly IQrCodeDecoder _qrDecoder = new StubQrCodeDecoder();
	private readonly BootKeyValidator _bootKeyValidator = new("CELESTIAL-HEARTS-DEV-SECRET");
	private FileDialog _fileDialog;
	private TextureRect _cardPreview;
	private Label _importStatusLabel;
	private TextEdit _pasteBox;

	public override void _Ready()
	{
		SetupEnvironmentAndLighting();
		BuildCutawayRoom();
		SpawnActiveShip();
		SetupCamera();
		BuildHud();

		// Mount quick-play Sortie Loop card inside ShipBay (zero-token local loop).
		var sortieLayer = new CanvasLayer { Name = "SortieHudLayer", Layer = 25 };
		sortieLayer.AddChild(new BackBufferCopy { Name = "SortieBackBuffer", CopyMode = BackBufferCopy.CopyModeEnum.Viewport });
		var sortieHud = new CelestialHearts2.Ui.Sortie.SortieCardHud();
		sortieHud.AnchorLeft = 1f;
		sortieHud.AnchorRight = 1f;
		sortieHud.OffsetLeft = -336f;
		sortieHud.OffsetRight = -16f;
		sortieHud.OffsetTop = 16f;
		sortieLayer.AddChild(sortieHud);
		AddChild(sortieLayer);

		GetWindow().FilesDropped += OnFilesDropped;

		// Notify GmBrain (Friday) that the ShipBay showcase was opened.
		StarLight.Instance?.EmitAction(
			"ship_bay_opened",
			nameof(ShipBayScene),
			new Dictionary<string, string>
			{
				["ship"] = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0"
			});
	}

	private void SetupEnvironmentAndLighting()
	{
		var indigo = new Color("#081120");
		var env = new Godot.Environment
		{
			BackgroundMode = Godot.Environment.BGMode.Color,
			BackgroundColor = indigo,
			AmbientLightSource = Godot.Environment.AmbientSource.Color,
			AmbientLightColor = new Color("#1B2B4A"),
			AmbientLightEnergy = 0.45f,
			FogEnabled = true,
			FogLightColor = indigo,
			FogDensity = 0.028f
		};
		AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = env });

		var key = new DirectionalLight3D
		{
			RotationDegrees = new Vector3(-42f, 28f, 0f),
			LightEnergy = 1.15f,
			LightColor = new Color("#E6F1FF")
		};
		AddChild(key);

		_orbitLight = new OmniLight3D
		{
			Name = "OrbitAccentLight",
			OmniRange = 16.0f,
			LightEnergy = 3.2f,
			LightColor = new Color("#F5B971"),
			ShadowEnabled = false
		};
		AddChild(_orbitLight);
	}

	private void BuildCutawayRoom()
	{
		int seed = ZoneManager.Instance?.WorldSeed ?? 1337;
		var ctx = CelestialHearts2.Systems.SpitefulCartography.ZoneVisualContext.FromSeed(seed, "ship_bay");

		// Floor (Rows 0-3, integer hash layout)
		var floorMat = PainterAdeptRydia.CreateVoxelSurfaceMaterial(ctx, useObjectSpace: true, gridRes: 16.0f, cycleFps: _cycleFps);
		floorMat.SetShaderParameter("layout_mode", 0);
		_roomMaterials.Add(floorMat);

		// Walls (Rows 4-5, brick SDF layout)
		var wallMat = (ShaderMaterial)floorMat.Duplicate();
		wallMat.SetShaderParameter("layout_mode", 2);
		wallMat.SetShaderParameter("sdf_style", 0);
		_roomMaterials.Add(wallMat);

		// Ceiling (Row-7 animated runes)
		var ceilMat = (ShaderMaterial)floorMat.Duplicate();
		ceilMat.SetShaderParameter("layout_mode", 2);
		ceilMat.SetShaderParameter("sdf_style", 2);
		ceilMat.SetShaderParameter("animate_row7", true);
		ceilMat.SetShaderParameter("row7_emissive_boost", 1.55f);
		_roomMaterials.Add(ceilMat);

		const float roomSize = 10.0f;
		const float half = roomSize * 0.5f;
		const float thick = 0.5f;

		// Open-front cutaway cube: floor, back wall, left wall, right wall, ceiling.
		AddSlab("Floor", new Vector3(roomSize, thick, roomSize), new Vector3(0f, -half, 0f), floorMat);
		AddSlab("BackWall", new Vector3(roomSize, roomSize, thick), new Vector3(0f, 0f, -half), wallMat);
		AddSlab("LeftWall", new Vector3(thick, roomSize, roomSize), new Vector3(-half, 0f, 0f), wallMat);
		AddSlab("RightWall", new Vector3(thick, roomSize, roomSize), new Vector3(half, 0f, 0f), wallMat);
		AddSlab("Ceiling", new Vector3(roomSize, thick, roomSize), new Vector3(0f, half, 0f), ceilMat);
	}

	private void AddSlab(string name, Vector3 size, Vector3 pos, Material mat)
	{
		AddChild(new MeshInstance3D
		{
			Name = name,
			Mesh = new BoxMesh { Size = size },
			Position = pos,
			MaterialOverride = mat
		});
	}

	private void SpawnActiveShip()
	{
		_turntable = new Node3D { Name = "Turntable", Position = new Vector3(0f, -0.35f, 0f) };
		AddChild(_turntable);

		_selectedCodename = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
		_selectedHull = _selectedCodename.Contains("CAP") ? "capsule" : "cube";
		_selectedFlux = _selectedCodename.Contains("VOID") ? "void" : "lunar";
		SaveSnapshot();
		RebuildShipPreview();
	}

	private void SaveSnapshot()
	{
		_snapHull = _selectedHull;
		_snapFlux = _selectedFlux;
		_snapControlMode = _selectedControlMode;
		_snapCodename = _selectedCodename;
	}

	private void RebuildShipPreview()
	{
		if (_turntable == null)
			return;
		if (_shipNode != null && IsInstanceValid(_shipNode))
			_shipNode.QueueFree();

		int seed = CelestialHearts2.Systems.Tracery.TracerySeedRegistry.Derive(
			ZoneManager.Instance?.WorldSeed ?? 1337, "ship:" + _selectedCodename + ":" + _selectedHull + ":" + _selectedFlux);

		if (_selectedHull == "cube")
		{
			var cubeSeed = new CubeHullSeed(
				_selectedCodename,
				CartographerMath.CombineSeed64((ulong)(uint)seed, _selectedCodename),
				_selectedFlux == "void" ? new Color("#2E1D3B") : new Color("#223A5E"),
				_selectedFlux == "solar" ? new Color("#F5B971") : (_selectedFlux == "void" ? new Color("#D13438") : new Color("#4FD1E8")));
			_shipNode = ShipYardCubeBuilder.BuildStarterCubeHull(cubeSeed, extentMeters: 2.2f);
		}
		else
		{
			var parts = new Dictionary<ShipPartSlot, ShipPartRef>();
			foreach (var kvp in _selectedParts)
				parts[kvp.Key] = new ShipPartRef(kvp.Key, kvp.Value, kvp.Value);

			var cfg = new ShipConfig(
				ShipId: _selectedCodename,
				Callsign: _selectedCodename,
				Seed: seed,
				FluxTag: _selectedFlux,
				BaseShape: _selectedHull == "capsule" ? "capsule" : "cube",
				HullScale: 1.55f,
				FidelityTier: VisualFidelityTier.Pixel16Bit,
				EquippedParts: parts,
				NarrativeTagIds: Array.Empty<string>(),
				Traits: new Dictionary<string, string> { ["control_mode"] = _selectedControlMode });
			_shipNode = ShipAssembler.BuildHull(cfg);
		}

		_turntable.AddChild(_shipNode);
	}

	public override void _ExitTree()
	{
		if (GetWindow() != null)
			GetWindow().FilesDropped -= OnFilesDropped;
	}

	private void SetupCamera()
	{
		_camera = new Camera3D { Name = "OrbitCamera", Current = true, Fov = 48.0f };
		AddChild(_camera);
		UpdateCameraTransform();
	}

	private void UpdateCameraTransform()
	{
		float x = Mathf.Sin(_camYaw) * Mathf.Cos(_camPitch) * _camDist;
		float y = -Mathf.Sin(_camPitch) * _camDist;
		float z = Mathf.Cos(_camYaw) * Mathf.Cos(_camPitch) * _camDist;
		_camera.LookAtFromPosition(new Vector3(x, y, z), Vector3.Zero, Vector3.Up);
	}

	private void BuildHud()
	{
		var layer = new CanvasLayer { Name = "ShipBayHud", Layer = 10 };
		var panel = new PanelContainer
		{
			Theme = TerminalUi.GetTheme(),
			Position = new Vector2(20f, 20f),
			CustomMinimumSize = new Vector2(330f, 0f)
		};

		var rootVbox = new VBoxContainer();
		rootVbox.AddThemeConstantOverride("separation", 6);
		panel.AddChild(rootVbox);

		rootVbox.AddChild(new Label { Text = $"SHIPBAY SHOWCASE — {_selectedCodename}" });

		var tabs = new TabContainer();
		rootVbox.AddChild(tabs);

		// Tab 1: View & Config
		var cfgBox = new VBoxContainer { Name = "Config" };
		cfgBox.AddThemeConstantOverride("separation", 5);
		tabs.AddChild(cfgBox);

		var hullOpt = new OptionButton();
		hullOpt.AddItem("cube");
		hullOpt.AddItem("capsule");
		hullOpt.AddItem("cone");
		hullOpt.ItemSelected += idx =>
		{
			_selectedHull = hullOpt.GetItemText((int)idx);
			RebuildShipPreview();
		};
		cfgBox.AddChild(new Label { Text = "Hull Shape" });
		cfgBox.AddChild(hullOpt);

		var fluxOpt = new OptionButton();
		foreach (string f in new[] { "lunar", "void", "solar", "aether" })
			fluxOpt.AddItem(f);
		fluxOpt.ItemSelected += idx =>
		{
			_selectedFlux = fluxOpt.GetItemText((int)idx);
			RebuildShipPreview();
		};
		cfgBox.AddChild(new Label { Text = "Flux Accent / Palette" });
		cfgBox.AddChild(fluxOpt);

		foreach (ShipPartSlot slot in Enum.GetValues<ShipPartSlot>())
		{
			var partOpt = new OptionButton();
			partOpt.AddItem($"std_{slot.ToString().ToLowerInvariant()}");
			partOpt.AddItem($"mk2_{slot.ToString().ToLowerInvariant()}");
			partOpt.AddItem($"void_{slot.ToString().ToLowerInvariant()}");
			ShipPartSlot captured = slot;
			partOpt.ItemSelected += idx =>
			{
				_selectedParts[captured] = partOpt.GetItemText((int)idx);
				RebuildShipPreview();
			};
			cfgBox.AddChild(new Label { Text = $"Slot: {slot}" });
			cfgBox.AddChild(partOpt);
		}

		var modeOpt = new OptionButton();
		foreach (string m in new[] { "Humanoid", "ShipCapsule", "Cube" })
			modeOpt.AddItem(m);
		modeOpt.ItemSelected += idx => _selectedControlMode = modeOpt.GetItemText((int)idx);
		cfgBox.AddChild(new Label { Text = "Default Control Mode" });
		cfgBox.AddChild(modeOpt);

		var pauseBtn = new CheckButton { Text = "Pause Turntable", ButtonPressed = _turntablePaused };
		pauseBtn.Toggled += on => _turntablePaused = on;
		cfgBox.AddChild(pauseBtn);

		var objSpaceBtn = new CheckButton { Text = "Object-Space UVs", ButtonPressed = _useObjectSpace };
		objSpaceBtn.Toggled += on =>
		{
			_useObjectSpace = on;
			foreach (var m in _roomMaterials)
				m.SetShaderParameter("use_object_space", _useObjectSpace);
		};
		cfgBox.AddChild(objSpaceBtn);

		cfgBox.AddChild(new Label { Text = "Row-7 Cycle FPS" });
		var fpsSlider = new HSlider { MinValue = 0.0, MaxValue = 16.0, Step = 1.0, Value = _cycleFps };
		fpsSlider.ValueChanged += v => _cycleFps = (float)v;
		cfgBox.AddChild(fpsSlider);

		var resetBtn = new Button { Text = "Reset View" };
		resetBtn.Pressed += () =>
		{
			_camYaw = 0.0f;
			_camPitch = -0.20f;
			_camDist = 7.5f;
			UpdateCameraTransform();
		};
		cfgBox.AddChild(resetBtn);

		var revertBtn = new Button { Text = "Revert" };
		revertBtn.Pressed += () =>
		{
			_selectedHull = _snapHull;
			_selectedFlux = _snapFlux;
			_selectedControlMode = _snapControlMode;
			_selectedCodename = _snapCodename;
			RebuildShipPreview();
		};
		cfgBox.AddChild(revertBtn);

		// Tab 2: Code / JSON Paste + QR Card Upload
		var importBox = new VBoxContainer { Name = "Import" };
		importBox.AddThemeConstantOverride("separation", 6);
		tabs.AddChild(importBox);

		importBox.AddChild(new Label { Text = "Paste HTP1-... Boot Key or ShipAI JSON:" });
		_pasteBox = new TextEdit { CustomMinimumSize = new Vector2(290f, 110f), WrapMode = TextEdit.LineWrappingMode.Boundary };
		importBox.AddChild(_pasteBox);

		var validateBtn = new Button { Text = "Validate & Apply" };
		validateBtn.Pressed += () => ValidateAndApplyPayload(_pasteBox.Text);
		importBox.AddChild(validateBtn);

		var uploadBtn = new Button { Text = "Upload Card Image (PNG/JPG)" };
		uploadBtn.Pressed += () => _fileDialog?.PopupCentered(new Vector2I(640, 460));
		importBox.AddChild(uploadBtn);

		_cardPreview = new TextureRect
		{
			CustomMinimumSize = new Vector2(220f, 110f),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Visible = false
		};
		importBox.AddChild(_cardPreview);

		_importStatusLabel = new Label
		{
			Text = "Ready (drag PNG/JPG or paste token/JSON).",
			AutowrapMode = TextServer.AutowrapMode.WordSmart
		};
		importBox.AddChild(_importStatusLabel);

		var backBtn = new Button { Text = "Apply & Launch" };
		backBtn.Pressed += () =>
		{
			string codename = _selectedHull == "capsule" ? "VOID-CAP-1" : (_selectedHull == "cube" ? "KEEL-CUBE-0" : _selectedCodename);
			SaveManager.Instance?.SetSelectedShipCodename(codename);

			var bb = CelestialHearts2.Autoloads.WorldBlackboard.Instance;
			if (bb != null)
			{
				bb.SetFlag("ship.codename", codename);
				bb.SetFlag("ship.hull", _selectedHull);
				bb.SetFlag("ship.flux", _selectedFlux);
				bb.SetFlag("ship.control_mode", _selectedControlMode);
			}

			if (SceneManager.Instance != null)
			{
				SceneManager.Instance.PendingStarfallIntro = false;
				SceneManager.Instance.GoBack();
			}
		};
		rootVbox.AddChild(backBtn);

		_fileDialog = new FileDialog
		{
			FileMode = FileDialog.FileModeEnum.OpenFile,
			Access = FileDialog.AccessEnum.Filesystem,
			Filters = new[] { "*.png ; PNG Images", "*.jpg, *.jpeg ; JPEG Images" }
		};
		_fileDialog.FileSelected += path => ProcessCardFile(path);
		layer.AddChild(_fileDialog);

		layer.AddChild(panel);
		AddChild(layer);
	}

	private void OnFilesDropped(string[] files)
	{
		if (files == null || files.Length == 0)
			return;
		ProcessCardFile(files[0]);
	}

	private void ProcessCardFile(string path)
	{
		string lower = (path ?? string.Empty).ToLowerInvariant();
		if (!lower.EndsWith(".png") && !lower.EndsWith(".jpg") && !lower.EndsWith(".jpeg"))
		{
			_importStatusLabel.Text = "INVALID_FILE_TYPE: Please select a PNG or JPG card image.";
			return;
		}

		var img = new Image();
		if (img.Load(path) != Error.Ok)
		{
			_importStatusLabel.Text = "LOAD_FAILED: Could not open card image.";
			return;
		}

		_cardPreview.Texture = ImageTexture.CreateFromImage(img);
		_cardPreview.Visible = true;

		QrDecodeResult qr = _qrDecoder.DecodeImage(img);
		if (qr.Success && !string.IsNullOrWhiteSpace(qr.Payload))
		{
			_pasteBox.Text = qr.Payload;
			ValidateAndApplyPayload(qr.Payload);
		}
		else
		{
			_importStatusLabel.Text = qr.Reason;
		}
	}

	private void ValidateAndApplyPayload(string raw)
	{
		string trimmed = (raw ?? string.Empty).Trim();
		if (string.IsNullOrEmpty(trimmed))
		{
			_importStatusLabel.Text = "EMPTY_INPUT: Paste a Boot Key or ShipAI JSON.";
			return;
		}

		if (trimmed.StartsWith("HTP1-", StringComparison.OrdinalIgnoreCase))
		{
			var res = _bootKeyValidator.Verify(trimmed);
			if (res.IsValid)
			{
				SaveManager.Instance?.AddUnlockedBootKey(trimmed);
				_importStatusLabel.Text = $"VALID Boot Key: {res.Entitlement?.EntitlementType} #{res.Entitlement?.ItemId}";
			}
			else
			{
				_importStatusLabel.Text = $"INVALID Boot Key: {res.ErrorCode}";
			}
			return;
		}

		if (trimmed.StartsWith('{'))
		{
			var res = ShipAiFactory.ParseAndValidate(trimmed);
			if (res.IsValid && res.Definition != null)
			{
				_selectedCodename = res.Definition.Codename ?? _selectedCodename;
				RebuildShipPreview();
				_importStatusLabel.Text = $"VALID ShipAI JSON: {_selectedCodename}";
			}
			else
			{
				string first = res.Errors.Count > 0 ? $"{res.Errors[0].FieldPath}: {res.Errors[0].Message}" : "validation_failed";
				_importStatusLabel.Text = $"INVALID JSON: {first}";
			}
			return;
		}

		_importStatusLabel.Text = "UNRECOGNIZED_FORMAT: Expected HTP1-... Boot Key or '{...}' ShipAI JSON.";
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton mb)
		{
			if (mb.ButtonIndex == MouseButton.Left || mb.ButtonIndex == MouseButton.Right)
				_dragging = mb.Pressed;
			else if (mb.ButtonIndex == MouseButton.WheelUp && mb.Pressed)
				_camDist = Mathf.Clamp(_camDist - 0.6f, 3.5f, 14.0f);
			else if (mb.ButtonIndex == MouseButton.WheelDown && mb.Pressed)
				_camDist = Mathf.Clamp(_camDist + 0.6f, 3.5f, 14.0f);
			UpdateCameraTransform();
		}
		else if (@event is InputEventMouseMotion mm && _dragging)
		{
			_camYaw -= mm.Relative.X * 0.008f;
			_camPitch = Mathf.Clamp(_camPitch - mm.Relative.Y * 0.008f, -1.1f, 0.85f);
			UpdateCameraTransform();
		}
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		if (!_turntablePaused && _turntable != null)
		{
			_turntable.RotateY(dt * 0.45f);
			_turntable.Position = new Vector3(0f, -0.35f + Mathf.Sin(_lightPhase * 1.4f) * 0.14f, 0f);
		}

		// Gently orbiting Lantern Amber (#F5B971) <-> Electric Cyan (#4FD1E8) accent light.
		_lightPhase = (_lightPhase + dt * 0.65f) % Mathf.Tau;
		if (_orbitLight != null)
		{
			_orbitLight.Position = new Vector3(Mathf.Cos(_lightPhase) * 3.8f, 1.4f + Mathf.Sin(_lightPhase * 2f) * 0.6f, Mathf.Sin(_lightPhase) * 3.8f);
			float blend = 0.5f + 0.5f * Mathf.Sin(_lightPhase * 0.5f);
			_orbitLight.LightColor = new Color("#F5B971").Lerp(new Color("#4FD1E8"), blend);
		}

		// Wrapped integer Row-7 cycle accumulator.
		if (_cycleFps > 0.01f)
		{
			float step = 1.0f / _cycleFps;
			_cycleAccum += dt;
			while (_cycleAccum >= step)
			{
				_cycleAccum -= step;
				_cycleFrame = (_cycleFrame + 1) & 7;
				RenderingServer.GlobalShaderParameterSet("rydia_cycle_frame", _cycleFrame);
			}
		}
	}
}
