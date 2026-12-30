using Godot;

public partial class AudioManager : Node
{
	public const string BusMaster = "Master";
	public const string BusMusic = "Music";
	public const string BusSfx = "SFX";
	public const string BusUi = "UI";

	private static AudioManager _instance;
	private AudioStreamPlayer _musicPlayer;
	private AudioStreamPlayer _uiSfxPlayer;

	/// <summary>Quiet toggle suppressing GM mood SFX chimes and camera/UI spike juice.</summary>
	public bool MoodJuiceMuted { get; set; } = false;

	public static AudioManager Instance => _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<AudioManager>("AudioManager");

	public override void _Ready()
	{
		_instance = this;
		EnsureBuses();
		ApplyVolumes(SettingsManager.Instance.MasterVolume, SettingsManager.Instance.MusicVolume,
			SettingsManager.Instance.SfxVolume, SettingsManager.Instance.UiVolume);

		_musicPlayer = new AudioStreamPlayer { Name = "MusicPlayer", Bus = BusMusic };
		AddChild(_musicPlayer);
		_uiSfxPlayer = new AudioStreamPlayer { Name = "UiSfxPlayer", Bus = BusUi };
		AddChild(_uiSfxPlayer);
	}

	public void ApplyVolumes(float master, float music, float sfx, float ui)
	{
		SetBusVolume(BusMaster, master);
		SetBusVolume(BusMusic, music);
		SetBusVolume(BusSfx, sfx);
		SetBusVolume(BusUi, ui);
	}

	public void SetBusVolume(string busName, float linear)
	{
		int index = AudioServer.GetBusIndex(busName);
		if (index < 0)
			return;
		AudioServer.SetBusVolumeLinear(index, linear);
	}

	public void PlayMenuMusic()
	{
		// Placeholder: no menu track asset yet.
		GD.Print("[Audio] Menu music requested (placeholder - no asset)");
	}

	/// <summary>Hook point for GM announcement chime/voice-blip scaled by mood.</summary>
	public void PlayAnnouncementChime(string mood, AudioStream clip = null)
	{
		if (MoodJuiceMuted) return;
		if (clip != null && _uiSfxPlayer != null)
		{
			_uiSfxPlayer.Stream = clip;
			_uiSfxPlayer.PitchScale = mood == "Weary" ? 0.88f : (mood == "Alert" ? 1.12f : 1.0f);
			_uiSfxPlayer.Play();
		}
	}

	/// <summary>Hook point for subtle GM mood-cue SFX routed through the UI bus.</summary>
	public void PlayMoodCueSfx(string cueId, float intensity = 0.5f, AudioStream clip = null)
	{
		if (MoodJuiceMuted) return;
		if (clip != null && _uiSfxPlayer != null)
		{
			_uiSfxPlayer.Stream = clip;
			_uiSfxPlayer.VolumeDb = Mathf.LinearToDb(Mathf.Clamp(intensity, 0.05f, 1.0f));
			_uiSfxPlayer.Play();
		}
	}

	private void EnsureBuses()
	{
		string[] buses = { BusMusic, BusSfx, BusUi };
		foreach (string bus in buses)
		{
			int index = AudioServer.GetBusIndex(bus);
			if (index < 0)
			{
				AudioServer.AddBus();
				index = AudioServer.BusCount - 1;
				AudioServer.SetBusName(index, bus);
			}
		}
	}
}
