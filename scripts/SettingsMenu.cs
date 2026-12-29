using Godot;

public partial class SettingsMenu : Control
{
	private HSlider _masterSlider;
	private HSlider _musicSlider;
	private HSlider _sfxSlider;
	private HSlider _uiSlider;
	private HSlider _mouseSensitivitySlider;
	private HSlider _cameraOffsetXSlider;
	private CheckButton _invertMouseYToggle;
	private CheckButton _invertMouseXToggle;
	private HSlider _reactivitySlider;
	private Button _backButton;

	/// <summary>When true, SettingsMenu was opened as a modal overlay over a paused scene.</summary>
	public bool IsModalOverlay { get; set; }
	public System.Action Closed;

	public override void _Ready()
	{
		if (IsModalOverlay)
			ProcessMode = Node.ProcessModeEnum.Always;

		_masterSlider = GetNode<HSlider>("CenterBox/VBox/MasterVolumeRow/Value");
		_musicSlider = GetNode<HSlider>("CenterBox/VBox/MusicVolumeRow/Value");
		_sfxSlider = GetNode<HSlider>("CenterBox/VBox/SfxVolumeRow/Value");
		_uiSlider = GetNode<HSlider>("CenterBox/VBox/UiVolumeRow/Value");
		_backButton = GetNode<Button>("BottomBar/BackButton");

		_masterSlider.MinValue = 0f;
		_masterSlider.MaxValue = 1f;
		_masterSlider.Step = 0.05f;
		_musicSlider.MinValue = 0f;
		_musicSlider.MaxValue = 1f;
		_musicSlider.Step = 0.05f;
		_sfxSlider.MinValue = 0f;
		_sfxSlider.MaxValue = 1f;
		_sfxSlider.Step = 0.05f;
		_uiSlider.MinValue = 0f;
		_uiSlider.MaxValue = 1f;
		_uiSlider.Step = 0.05f;

		_masterSlider.Value = SettingsManager.Instance.MasterVolume;
		_musicSlider.Value = SettingsManager.Instance.MusicVolume;
		_sfxSlider.Value = SettingsManager.Instance.SfxVolume;
		_uiSlider.Value = SettingsManager.Instance.UiVolume;

		_masterSlider.ValueChanged += OnMasterChanged;
		_musicSlider.ValueChanged += OnMusicChanged;
		_sfxSlider.ValueChanged += OnSfxChanged;
		_uiSlider.ValueChanged += OnUiChanged;
		_backButton.Pressed += OnBackPressed;

		var vbox = GetNode<VBoxContainer>("CenterBox/VBox");
		_mouseSensitivitySlider = EnsureSliderRow(
			vbox, "MouseSensitivityRow", "Mouse Sensitivity",
			0.001, 0.012, 0.0005, SettingsManager.Instance.MouseSensitivity);
		_cameraOffsetXSlider = EnsureSliderRow(
			vbox, "CameraOffsetXRow", "Camera Offset X",
			-2.5, 2.5, 0.1, SettingsManager.Instance.CameraOffsetX);
		_invertMouseYToggle = EnsureToggleRow(
			vbox, "InvertMouseYRow", "Invert Mouse Y",
			SettingsManager.Instance.InvertMouseY);
		_invertMouseXToggle = EnsureToggleRow(
			vbox, "InvertMouseXRow", "Invert Mouse X",
			SettingsManager.Instance.InvertMouseX);
		_reactivitySlider = EnsureSliderRow(
			vbox, "ProximityReactivityRow", "Terrain Reactivity",
			0.0, 3.0, 0.1, SettingsManager.Instance.ProximityReactivity);

		_mouseSensitivitySlider.ValueChanged += OnMouseSensitivityChanged;
		_cameraOffsetXSlider.ValueChanged += OnCameraOffsetXChanged;
		_invertMouseYToggle.Toggled += OnInvertMouseYToggled;
		_invertMouseXToggle.Toggled += OnInvertMouseXToggled;
		_reactivitySlider.ValueChanged += OnReactivityChanged;

		_backButton.GrabFocus();
	}

	private void OnMasterChanged(double value)
	{
		SettingsManager.Instance.MasterVolume = (float)value;
		ApplyAndSave();
	}

	private void OnMusicChanged(double value)
	{
		SettingsManager.Instance.MusicVolume = (float)value;
		ApplyAndSave();
	}

	private void OnSfxChanged(double value)
	{
		SettingsManager.Instance.SfxVolume = (float)value;
		ApplyAndSave();
	}

	private void OnUiChanged(double value)
	{
		SettingsManager.Instance.UiVolume = (float)value;
		ApplyAndSave();
	}

	private void OnMouseSensitivityChanged(double value)
	{
		SettingsManager.Instance.MouseSensitivity = (float)value;
		SettingsManager.Instance.SaveSettings();
	}

	private void OnCameraOffsetXChanged(double value)
	{
		SettingsManager.Instance.CameraOffsetX = (float)value;
		SettingsManager.Instance.SaveSettings();
	}

	private void OnInvertMouseYToggled(bool pressed)
	{
		SettingsManager.Instance.InvertMouseY = pressed;
		SettingsManager.Instance.SaveSettings();
	}

	private void OnInvertMouseXToggled(bool pressed)
	{
		SettingsManager.Instance.InvertMouseX = pressed;
		SettingsManager.Instance.SaveSettings();
	}

	private void OnReactivityChanged(double value)
	{
		SettingsManager.Instance.ProximityReactivity = Mathf.Clamp((float)value, 0.0f, 3.0f);
		SettingsManager.Instance.SaveSettings();
	}

	private static HSlider EnsureSliderRow(
		VBoxContainer vbox, string rowName, string labelText,
		double min, double max, double step, double initialValue)
	{
		var existing = vbox.GetNodeOrNull<HSlider>($"{rowName}/Value");
		if (existing != null)
		{
			existing.MinValue = min;
			existing.MaxValue = max;
			existing.Step = step;
			existing.Value = initialValue;
			return existing;
		}

		var row = new HBoxContainer { Name = rowName };
		var label = new Label
		{
			Text = labelText,
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		var slider = new HSlider
		{
			Name = "Value",
			MinValue = min,
			MaxValue = max,
			Step = step,
			Value = initialValue,
			CustomMinimumSize = new Vector2(180f, 0f)
		};
		row.AddChild(label);
		row.AddChild(slider);
		vbox.AddChild(row);
		return slider;
	}

	private static CheckButton EnsureToggleRow(
		VBoxContainer vbox, string rowName, string labelText, bool initialPressed)
	{
		var existing = vbox.GetNodeOrNull<CheckButton>($"{rowName}/Value");
		if (existing != null)
		{
			existing.ButtonPressed = initialPressed;
			return existing;
		}

		var row = new HBoxContainer { Name = rowName };
		var label = new Label
		{
			Text = labelText,
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		var toggle = new CheckButton
		{
			Name = "Value",
			ButtonPressed = initialPressed
		};
		row.AddChild(label);
		row.AddChild(toggle);
		vbox.AddChild(row);
		return toggle;
	}

	private void ApplyAndSave()
	{
		AudioManager.Instance.ApplyVolumes(SettingsManager.Instance.MasterVolume, SettingsManager.Instance.MusicVolume,
			SettingsManager.Instance.SfxVolume, SettingsManager.Instance.UiVolume);
		SettingsManager.Instance.SaveSettings();
	}

	public void CloseOverlay()
	{
		Closed?.Invoke();
		QueueFree();
	}

	private void OnBackPressed()
	{
		if (IsModalOverlay)
			CloseOverlay();
		else
			SceneManager.Instance.GoBack();
	}
}
