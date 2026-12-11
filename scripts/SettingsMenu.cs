using Godot;

public partial class SettingsMenu : Control
{
	private HSlider _masterSlider;
	private HSlider _musicSlider;
	private HSlider _sfxSlider;
	private HSlider _uiSlider;
	private Button _backButton;

	public override void _Ready()
	{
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

	private void ApplyAndSave()
	{
		AudioManager.Instance.ApplyVolumes(SettingsManager.Instance.MasterVolume, SettingsManager.Instance.MusicVolume,
			SettingsManager.Instance.SfxVolume, SettingsManager.Instance.UiVolume);
		SettingsManager.Instance.SaveSettings();
	}

	private void OnBackPressed()
	{
		SceneManager.Instance.GoBack();
	}
}
