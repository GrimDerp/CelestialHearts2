using Godot;

public partial class AudioManager : Node
{
	public const string BusMaster = "Master";
	public const string BusMusic = "Music";
	public const string BusSfx = "SFX";
	public const string BusUi = "UI";

	private static AudioManager _instance;
	private AudioStreamPlayer _musicPlayer;

	public static AudioManager Instance => _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<AudioManager>("AudioManager");

	public override void _Ready()
	{
		_instance = this;
		EnsureBuses();
		ApplyVolumes(SettingsManager.Instance.MasterVolume, SettingsManager.Instance.MusicVolume,
			SettingsManager.Instance.SfxVolume, SettingsManager.Instance.UiVolume);

		_musicPlayer = new AudioStreamPlayer { Name = "MusicPlayer", Bus = BusMusic };
		AddChild(_musicPlayer);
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
