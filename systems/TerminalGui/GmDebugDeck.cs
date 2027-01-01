using Godot;
using System.Globalization;
using SkeletonGreen.Core.Commands;

namespace CelestialHearts2.Systems.TerminalGui;

/// <summary>
/// Minimal F9-toggled GM Debug Deck. Routes every action strictly through
/// GmBrain.Instance.ExecuteCommand(...) using SkeletonGreen.Core.Commands records.
/// Non-blocking when closed; refreshes status readout only while visible.
/// </summary>
public partial class GmDebugDeck : CanvasLayer
{
	private PanelContainer _panel;
	private Label _statusLabel;
	private Label _resultLabel;
	private float _refreshTimer;
	private long _tick;
	private bool _useObjectSpace = true;
	private int _layoutMode;
	private int _gridResIdx = 2; // Default 16
	private static readonly float[] GridResSteps = { 4f, 8f, 16f, 32f };
	private static readonly float[] HexRadiusSteps = { 1.5f, 2.0f, 2.5f, 3.0f };
	private static readonly float[] HexAmpSteps = { 0.35f, 0.65f, 1.2f, 2.0f };
	private static readonly string[] ShipCodenames = { "KEEL-0", "VOID-CAP-1", "LUNAR-MK2" };
	private int _hexRadiusIdx = 1;
	private int _hexAmpIdx = 1;
	private int _shipIdx;
	private int _identityIdx;
	private int _controlModeIdx;
	private Label _shaderStatusLabel;
	private Label _crtStatusLabel;
	private float _crtGlitchFreq;
	private float _crtGlitchIntensity;
	private float _crtCurvature = 0.04f;
	private CanvasLayer _progressionOverlay;
	private CanvasLayer _sortieOverlay;

	public override void _Ready()
	{
		Layer = 115;

		AddChild(new BackBufferCopy
		{
			Name = "DeckBackBuffer",
			CopyMode = BackBufferCopy.CopyModeEnum.Viewport
		});

		_panel = new PanelContainer
		{
			Name = "GmDebugDeckPanel",
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Theme = TerminalUi.GetTheme(),
			Position = new Vector2(20f, 120f),
			CustomMinimumSize = new Vector2(310f, 0f)
		};
		TerminalUi.ApplyGlassFrame(_panel, borderState: 0, chamferSize: 10f);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 6);
		_panel.AddChild(vbox);

		vbox.AddChild(new Label { Text = "GM Debug Deck [F9]" });
		_statusLabel = new Label { Text = "Mood: - | Patience: -" };
		vbox.AddChild(_statusLabel);

		AddBtn(vbox, "Announce Test Bark", () => Dispatch(new AnnounceBarkCommand(
			NextId("bark"), NextId("bark"), _tick, "F9 debug deck",
			"gm_debug.bark", "Debug ping from Friday's deck. Systems green.",
			TagCooldownSeconds: 0.0, IgnoreCooldown: true)));

		AddBtn(vbox, "Shift Mood Up (+0.15)", () => Dispatch(new ShiftMoodCommand(
			NextId("mood_up"), NextId("mood_up"), _tick, "F9 debug deck", 0.15f)));

		AddBtn(vbox, "Shift Mood Down (-0.15)", () => Dispatch(new ShiftMoodCommand(
			NextId("mood_dn"), NextId("mood_dn"), _tick, "F9 debug deck", -0.15f)));

		AddBtn(vbox, "Trigger Mood Cue", () => Dispatch(new TriggerMoodCueCommand(
			NextId("cue"), NextId("cue"), _tick, "F9 debug deck", "pulse_amber", 0.70f)));

		AddBtn(vbox, "Seed Exploration Hook", () => Dispatch(new SeedExplorationHookCommand(
			NextId("hook"), NextId("hook"), _tick, "F9 debug deck",
			"origin_sector", "relay_station", "faint_harmonic", 3)));

		AddBtn(vbox, "Trigger Sample Encounter", () => Dispatch(new SpawnEncounterCommand(
			NextId("enc"), NextId("enc"), _tick, "F9 debug deck",
			"origin_sector", "anomaly_surge", 1, new[] { "debug", "probe" }, 300)));
		AddBtn(vbox, "Force Tag Spawn", () =>
		{
			var res = GmBrain.Instance?.ForceTagSpawnNow();
			_resultLabel.Text = res.HasValue
				? $"Last [{(res.Value.Accepted ? "OK" : "BLOCKED")}]: ForceTagSpawn ({res.Value.Reason})"
				: "Last: GmBrain offline";
		});
		AddBtn(vbox, "+100 XP", () =>
		{
			var sheet = CelestialHearts2.Systems.CharacterSheet.CharacterSheetManager.Instance;
			if (sheet != null)
			{
				sheet.AwardXp(100);
				_resultLabel.Text = $"Last [OK]: +100 XP -> LV {sheet.Level} | XP {sheet.Xp}/{sheet.XpForNextLevel} | PT {sheet.PerkPoints}";
				RefreshStatus();
			}
		});
		AddBtn(vbox, "+60 JP", () =>
		{
			var sheet = CelestialHearts2.Systems.CharacterSheet.CharacterSheetManager.Instance;
			if (sheet != null)
			{
				sheet.AwardJobJp(60);
				var jm = sheet.JobMastery;
				_resultLabel.Text = $"Last [OK]: +60 JP -> {jm.ActiveJobId} R{jm.ActiveJobRank} JP {jm.ActiveJobJp}";
				RefreshStatus();
			}
		});

		AddBtn(vbox, "Swap Ship", () =>
		{
			_shipIdx = (_shipIdx + 1) % ShipCodenames.Length;
			string next = ShipCodenames[_shipIdx];
			if (GetTree()?.CurrentScene is Game g)
			{
				g.SwapActiveShip(next);
				_resultLabel.Text = $"Last [OK]: SwapActiveShip({next})";
			}
		});
		AddBtn(vbox, "Swap Identity", () =>
		{
			_identityIdx = (_identityIdx + 1) % 2;
			var next = _identityIdx == 0
				? new CelestialHearts2.Systems.Entities.GameEntity("gm", "Friday", CelestialHearts2.Systems.Entities.EntityKind.Gm)
				: new CelestialHearts2.Systems.Entities.GameEntity("net_1", "Astra", CelestialHearts2.Systems.Entities.EntityKind.Npc);
			if (GetTree()?.CurrentScene is Game g)
			{
				g.SwapActiveIdentity(next);
				_resultLabel.Text = $"Last [OK]: SwapActiveIdentity({next.DisplayName})";
			}
		});
		AddBtn(vbox, "Cycle Controller", () =>
		{
			_controlModeIdx = (_controlModeIdx + 1) % 3;
			var mode = (Game.ActiveControlMode)_controlModeIdx;
			if (GetTree()?.CurrentScene is Game g)
			{
				g.SetActiveController(mode);
				_resultLabel.Text = $"Last [OK]: SetActiveController({mode})";
			}
		});
		AddBtn(vbox, "Warp to Hook", () =>
		{
			if (GetTree()?.CurrentScene is Game g)
			{
				g.WarpToActiveHook();
				_resultLabel.Text = "Last [OK]: WarpToActiveHook()";
			}
		});
		AddBtn(vbox, "Warp to East Exit", () =>
		{
			if (GetTree()?.CurrentScene is Game g)
			{
				g.WarpToEastExit();
				_resultLabel.Text = "Last [OK]: WarpToEastExit()";
			}
		});
		AddBtn(vbox, "Open ShipBay", () =>
		{
			if (SceneManager.Instance != null)
			{
				SceneManager.Instance.PendingStarfallIntro = false;
				SceneManager.Instance.GoTo(SceneManager.ShipBayPath);
			}
		});
		AddBtn(vbox, "Toggle Progression Tree", ToggleProgressionTree);
		AddBtn(vbox, "Toggle Sortie Card", ToggleSortieCard);

		var tierRow = new HBoxContainer();
		AddBtn(tierRow, "Tier +1", () =>
		{
			if (GetTree()?.CurrentScene is Game g)
			{
				g.SetFidelityTier(g.UnlockedFidelityTier + 1);
				_resultLabel.Text = $"Last [OK]: Tier={g.UnlockedFidelityTier} (eff={g.EffectiveFidelityTier})";
			}
		});
		AddBtn(tierRow, "Tier -1", () =>
		{
			if (GetTree()?.CurrentScene is Game g)
			{
				g.SetFidelityTier(g.UnlockedFidelityTier - 1);
				_resultLabel.Text = $"Last [OK]: Tier={g.UnlockedFidelityTier} (eff={g.EffectiveFidelityTier})";
			}
		});
		vbox.AddChild(tierRow);

		var hpRow = new HBoxContainer();
		AddBtn(hpRow, "Test 40% HP", () =>
		{
			if (GetTree()?.CurrentScene is Game g)
			{
				g.UpdatePlayerHealthRatio(0.40f);
				_resultLabel.Text = $"Last [OK]: HP=40% (eff={g.EffectiveFidelityTier})";
			}
		});
		AddBtn(hpRow, "Test 10% HP", () =>
		{
			if (GetTree()?.CurrentScene is Game g)
			{
				g.UpdatePlayerHealthRatio(0.10f);
				_resultLabel.Text = $"Last [OK]: HP=10% (eff={g.EffectiveFidelityTier})";
			}
		});
		AddBtn(hpRow, "Repair 100%", () =>
		{
			if (GetTree()?.CurrentScene is Game g)
			{
				g.UpdatePlayerHealthRatio(1.00f);
				_resultLabel.Text = $"Last [OK]: HP=100% (eff={g.EffectiveFidelityTier})";
			}
		});
		vbox.AddChild(hpRow);

		vbox.AddChild(new HSeparator());
		_shaderStatusLabel = new Label { Text = "Rydia: obj=true mode=0 res=16" };
		vbox.AddChild(_shaderStatusLabel);

		AddBtn(vbox, "Toggle use_object_space", () =>
		{
			_useObjectSpace = !_useObjectSpace;
			ApplyRydiaShaderParam("use_object_space", _useObjectSpace);
		});
		AddBtn(vbox, "Cycle layout_mode (0-5)", () =>
		{
			_layoutMode = (_layoutMode + 1) % 6;
			ApplyRydiaShaderParam("layout_mode", _layoutMode);
		});
		AddBtn(vbox, "Step grid_res (4/8/16/32)", () =>
		{
			_gridResIdx = (_gridResIdx + 1) % GridResSteps.Length;
			ApplyRydiaShaderParam("grid_res", GridResSteps[_gridResIdx]);
		});
		AddBtn(vbox, "Step HexRadius", () =>
		{
			_hexRadiusIdx = (_hexRadiusIdx + 1) % HexRadiusSteps.Length;
			var hexField = GetTree()?.CurrentScene?.GetNodeOrNull<CelestialHearts2.Systems.MarchingHex.MarchingHexField>("MarchingHexField");
			if (hexField != null)
			{
				hexField.HexRadiusMeters = HexRadiusSteps[_hexRadiusIdx];
				hexField.RebuildVisibleHexes();
				_resultLabel.Text = $"Last [OK]: HexRadius={hexField.HexRadiusMeters:F1}m";
			}
		});
		AddBtn(vbox, "Step Hex HeightAmp", () =>
		{
			_hexAmpIdx = (_hexAmpIdx + 1) % HexAmpSteps.Length;
			var hexField = GetTree()?.CurrentScene?.GetNodeOrNull<CelestialHearts2.Systems.MarchingHex.MarchingHexField>("MarchingHexField");
			if (hexField != null)
			{
				hexField.ElevationScaleMeters = HexAmpSteps[_hexAmpIdx];
				hexField.RebuildVisibleHexes();
				_resultLabel.Text = $"Last [OK]: HeightAmp={hexField.ElevationScaleMeters:F2}m";
			}
		});

		vbox.AddChild(new HSeparator());
		_crtStatusLabel = new Label { Text = "CRT: active | freq=0.0Hz int=0.00 curve=0.04" };
		vbox.AddChild(_crtStatusLabel);

		AddBtn(vbox, "Toggle CRT Overlay (Scene)", () =>
		{
			var root = GetTree()?.CurrentScene;
			var layer = TerminalUi.EnsureCrtOverlay(root);
			if (layer != null)
			{
				layer.Visible = !layer.Visible;
				UpdateCrtStatusLabel(layer.Visible);
				_resultLabel.Text = $"Last [OK]: CRT Visible={layer.Visible}";
			}
		});

		AddSliderRow(vbox, "Glitch Freq (Hz)", 0.0, 10.0, 0.25, _crtGlitchFreq, val =>
		{
			_crtGlitchFreq = (float)val;
			ApplyCrtParam("glitch_frequency", _crtGlitchFreq);
		});
		AddSliderRow(vbox, "Glitch / Tear Int", 0.0, 1.0, 0.05, _crtGlitchIntensity, val =>
		{
			_crtGlitchIntensity = (float)val;
			ApplyCrtParam("glitch_intensity", _crtGlitchIntensity);
		});
		AddSliderRow(vbox, "CRT Curve", 0.0, 0.25, 0.01, _crtCurvature, val =>
		{
			_crtCurvature = (float)val;
			ApplyCrtParam("barrel_curvature", _crtCurvature);
		});

		_resultLabel = new Label
		{
			Text = "Last: none",
			AutowrapMode = TextServer.AutowrapMode.WordSmart
		};
		vbox.AddChild(_resultLabel);

		AddChild(_panel);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (GetTree().Paused)
			return;

		if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.F9)
		{
			bool next = !_panel.Visible;
			_panel.Visible = next;
			_panel.MouseFilter = next ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore;
			if (next)
				RefreshStatus();
			GetViewport().SetInputAsHandled();
		}
	}

	public override void _Process(double delta)
	{
		if (!_panel.Visible)
			return;

		_refreshTimer += (float)delta;
		if (_refreshTimer < 0.25f)
			return;
		_refreshTimer = 0f;
		RefreshStatus();
	}

	private void Dispatch(IGmCommand cmd)
	{
		var brain = GmBrain.Instance;
		if (brain == null)
		{
			_resultLabel.Text = "Last: GmBrain unavailable";
			return;
		}

		GmCommandResult res = brain.ExecuteCommand(cmd);
		string tag = res.Accepted ? "OK" : "BLOCKED";
		_resultLabel.Text = $"Last [{tag}]: {cmd.GetType().Name} ({res.Reason})";
		GD.Print($"[GmDebugDeck] {tag} {cmd.GetType().Name}: {res.Reason}");
		RefreshStatus();
	}

	private void RefreshStatus()
	{
		var brain = GmBrain.Instance;
		if (brain == null)
		{
			_statusLabel.Text = "GmBrain: offline";
			return;
		}

		var snap = brain.GetSnapshot();
		string mood = snap.TryGetValue("mood", out var m) ? m : "-";
		string patience = snap.TryGetValue("patience", out var p) ? p : "-";
		string cue = snap.TryGetValue("last_cue", out var c) && !string.IsNullOrEmpty(c) ? c : "none";
		var sheet = CelestialHearts2.Systems.CharacterSheet.CharacterSheetManager.Instance;
		string prog = sheet != null
			? $" | LV {sheet.Level} XP {sheet.Xp}/{sheet.XpForNextLevel} PT {sheet.PerkPoints}"
			: "";
		_statusLabel.Text = $"Mood: {mood} | Patience: {patience} | Cue: {cue}{prog}\nHit: {Game.LastObstacleHit}";
	}

	private string NextId(string prefix)
	{
		_tick++;
		return $"deck:{prefix}:{_tick.ToString(CultureInfo.InvariantCulture)}";
	}

	private void ApplyRydiaShaderParam(string paramName, Variant value)
	{
		int updated = 0;
		var root = GetTree()?.CurrentScene;
		if (root != null)
			ApplyParamRecursive(root, paramName, value, ref updated);

		float res = GridResSteps[_gridResIdx];
		_shaderStatusLabel.Text = $"Rydia: obj={_useObjectSpace} mode={_layoutMode} res={res:0} (n={updated})";
	}

	private static void ApplyParamRecursive(Node node, string paramName, Variant value, ref int updated)
	{
		if (node is GeometryInstance3D gi && gi.MaterialOverride is ShaderMaterial sm &&
			sm.Shader?.ResourcePath?.Contains("rydia_surface") == true)
		{
			sm.SetShaderParameter(paramName, value);
			updated++;
		}
		for (int i = 0; i < node.GetChildCount(); i++)
			ApplyParamRecursive(node.GetChild(i), paramName, value, ref updated);
	}

	private void ToggleSortieCard()
	{
		if (_sortieOverlay == null || !IsInstanceValid(_sortieOverlay))
		{
			_sortieOverlay = new CanvasLayer { Name = "SortieDebugOverlay", Layer = 122, Visible = false };
			_sortieOverlay.AddChild(new BackBufferCopy { Name = "SortieDbgBackBuffer", CopyMode = BackBufferCopy.CopyModeEnum.Viewport });
			var card = new CelestialHearts2.Ui.Sortie.SortieCardHud();
			card.AnchorLeft = 1f;
			card.AnchorRight = 1f;
			card.OffsetLeft = -336f;
			card.OffsetRight = -16f;
			card.OffsetTop = 16f;
			_sortieOverlay.AddChild(card);
			GetTree()?.CurrentScene?.AddChild(_sortieOverlay);
		}
		_sortieOverlay.Visible = !_sortieOverlay.Visible;
		_resultLabel.Text = $"Last [OK]: SortieCard Visible={_sortieOverlay.Visible}";
	}

	private void ToggleProgressionTree()
	{
		bool visible = CelestialHearts2.Ui.Progression.ProgressionTreeController.ToggleOverlay(GetTree());
		_resultLabel.Text = $"Last [OK]: ProgressionTree Visible={visible}";
	}

	private void ApplyCrtParam(string paramName, Variant value)
	{
		var root = GetTree()?.CurrentScene;
		var layer = TerminalUi.EnsureCrtOverlay(root);
		var mat = TerminalUi.GetCrtMaterial(root);
		mat?.SetShaderParameter(paramName, value);
		UpdateCrtStatusLabel(layer != null && layer.Visible);
	}

	private void UpdateCrtStatusLabel(bool visible)
	{
		if (_crtStatusLabel == null)
			return;
		string state = visible ? "on" : "off";
		_crtStatusLabel.Text = $"CRT: {state} | freq={_crtGlitchFreq:F1}Hz int={_crtGlitchIntensity:F2} curve={_crtCurvature:F2}";
	}

	private static void AddSliderRow(VBoxContainer parent, string labelText, double min, double max, double step, double initial, System.Action<double> onChanged)
	{
		var row = new HBoxContainer();
		var lbl = new Label { Text = labelText, CustomMinimumSize = new Vector2(125f, 0f) };
		var slider = new HSlider
		{
			MinValue = min,
			MaxValue = max,
			Step = step,
			Value = initial,
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
		};
		slider.ValueChanged += v => onChanged(v);
		row.AddChild(lbl);
		row.AddChild(slider);
		parent.AddChild(row);
	}

	private static void AddBtn(BoxContainer parent, string text, System.Action onPressed)
	{
		var btn = new Button { Text = text };
		btn.Pressed += onPressed;
		parent.AddChild(btn);
	}
}
