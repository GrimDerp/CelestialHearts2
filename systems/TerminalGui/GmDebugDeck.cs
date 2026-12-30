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
	private static readonly string[] ShipCodenames = { "KEEL-0", "VOID-CAP-1", "LUNAR-MK2" };
	private int _shipIdx;
	private int _identityIdx;
	private Label _shaderStatusLabel;

	public override void _Ready()
	{
		Layer = 115;

		_panel = new PanelContainer
		{
			Name = "GmDebugDeckPanel",
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Theme = TerminalUi.GetTheme(),
			Position = new Vector2(20f, 120f),
			CustomMinimumSize = new Vector2(310f, 0f)
		};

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
		AddBtn(vbox, "Warp to Hook", () =>
		{
			if (GetTree()?.CurrentScene is Game g)
			{
				g.WarpToActiveHook();
				_resultLabel.Text = "Last [OK]: WarpToActiveHook()";
			}
		});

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
		_statusLabel.Text = $"Mood: {mood} | Patience: {patience} | Cue: {cue}";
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

	private static void AddBtn(VBoxContainer parent, string text, System.Action onPressed)
	{
		var btn = new Button { Text = text };
		btn.Pressed += onPressed;
		parent.AddChild(btn);
	}
}
