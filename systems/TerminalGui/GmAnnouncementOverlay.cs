using Godot;
using System.Globalization;
using CelestialHearts2.Autoloads;

namespace CelestialHearts2.Systems.TerminalGui;

/// <summary>
/// Lightweight CanvasLayer toast skin reacting to WorldBlackboard.Announced and
/// GmBrain mood cues with priority border styling, AudioManager SFX hooks, and
/// subtle UI glitch / camera shake only on high-intensity mood spikes.
/// </summary>
public partial class GmAnnouncementOverlay : CanvasLayer
{
	private PanelContainer _panel;
	private Label _label;
	private StyleBoxFlat _style;
	private float _visibleTimer;
	private float _glitchTimer;
	private Vector2 _basePosition;
	private MmoPlayerCameraRig _cameraRig;

	public void BindCameraRig(MmoPlayerCameraRig rig) => _cameraRig = rig;

	public override void _Ready()
	{
		Layer = 95;

		_style = new StyleBoxFlat
		{
			BgColor = new Color(TerminalUi.DeepSlateVoid.R, TerminalUi.DeepSlateVoid.G, TerminalUi.DeepSlateVoid.B, 0.90f),
			BorderColor = TerminalUi.ElectricCyan,
			BorderWidthLeft = 2,
			BorderWidthRight = 2,
			BorderWidthTop = 2,
			BorderWidthBottom = 2,
			ContentMarginLeft = 18,
			ContentMarginRight = 18,
			ContentMarginTop = 10,
			ContentMarginBottom = 10
		};

		_panel = new PanelContainer
		{
			Name = "GmAnnouncementToast",
			Visible = false,
			Theme = TerminalUi.GetTheme(),
			AnchorLeft = 0.5f,
			AnchorRight = 0.5f,
			AnchorTop = 0.84f,
			AnchorBottom = 0.84f,
			OffsetLeft = -340f,
			OffsetRight = 340f,
			OffsetTop = -28f,
			OffsetBottom = 28f
		};
		_panel.AddThemeStyleboxOverride("panel", _style);

		_label = new Label
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.WordSmart
		};
		_panel.AddChild(_label);
		AddChild(_panel);
		_basePosition = _panel.Position;

		if (WorldBlackboard.Instance != null)
			WorldBlackboard.Instance.Announced += OnAnnounced;
		StarLight.Instance?.Subscribe<ActionEventPayload>(StarLight.TopicActionEmitted, OnActionEmitted);
	}

	public override void _ExitTree()
	{
		if (WorldBlackboard.Instance != null)
			WorldBlackboard.Instance.Announced -= OnAnnounced;
		StarLight.Instance?.Unsubscribe<ActionEventPayload>(StarLight.TopicActionEmitted, OnActionEmitted);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		if (_visibleTimer > 0f)
		{
			_visibleTimer -= dt;
			if (_visibleTimer <= 0f)
			{
				_panel.Visible = false;
				_panel.Position = _basePosition;
			}
			else if (_visibleTimer < 0.75f)
			{
				_panel.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(_visibleTimer / 0.75f, 0f, 1f));
			}
		}

		if (_glitchTimer > 0f)
		{
			_glitchTimer -= dt;
			if (_glitchTimer > 0f && !(AudioManager.Instance?.MoodJuiceMuted ?? false))
			{
				float jitter = Mathf.Sin(_glitchTimer * 95f) * 5.0f * Mathf.Clamp(_glitchTimer / 0.25f, 0f, 1f);
				_panel.Position = new Vector2(_basePosition.X + jitter, _basePosition.Y);
			}
			else
			{
				_panel.Position = _basePosition;
			}
		}
	}

	private void OnAnnounced(string line)
	{
		string mood = GmBrain.Instance?.Mood ?? "Calm";
		Color accent = mood switch
		{
			"Weary" => new Color(0.95f, 0.36f, 0.28f),
			"Alert" => TerminalUi.FlareOrange,
			_ => TerminalUi.ElectricCyan
		};

		// Phase C: if line begins with [CODENAME], tint announcement border/text to that StarShipAI's AccentColor.
		if (!string.IsNullOrEmpty(line) && line.StartsWith('['))
		{
			int closeIdx = line.IndexOf(']');
			if (closeIdx > 1)
			{
				string speaker = line.Substring(1, closeIdx - 1);
				var agents = GmBrain.Instance?.ActiveAgents;
				if (agents != null)
				{
					for (int i = 0; i < agents.Count; i++)
					{
						if (string.Equals(agents[i].Codename, speaker, System.StringComparison.OrdinalIgnoreCase))
						{
							accent = agents[i].AccentColor;
							break;
						}
					}
				}
			}
		}

		_style.BorderColor = accent;
		_label.AddThemeColorOverride("font_color", accent);
		_label.Text = $"[{mood.ToUpperInvariant()}] {line}";
		_panel.Modulate = Colors.White;
		_panel.Visible = true;
		_visibleTimer = 4.2f;

		AudioManager.Instance?.PlayAnnouncementChime(mood);
	}

	private void OnActionEmitted(ActionEventPayload evt)
	{
		if (evt.ActionId != GmBrain.TopicGmMoodCue)
			return;

		string cueId = evt.Context.TryGetValue("cue_id", out var c) ? c : string.Empty;
		string mood = evt.Context.TryGetValue("mood", out var m) ? m : "Calm";
		float intensity = 0.5f;
		if (evt.Context.TryGetValue("intensity", out var raw) &&
			float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
		{
			intensity = parsed;
		}

		AudioManager.Instance?.PlayMoodCueSfx(cueId, intensity);

		// Subtle glitch / screen shake only on high-excitement or annoyance mood spikes.
		if (intensity >= 0.55f || mood == "Weary")
		{
			if (!(AudioManager.Instance?.MoodJuiceMuted ?? false))
			{
				_glitchTimer = 0.25f;
				_cameraRig?.AddMoodShake(intensity * 0.45f);
			}
		}
	}
}
