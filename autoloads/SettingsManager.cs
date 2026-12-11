using Godot;

public partial class SettingsManager : Node
{
	private const string SettingsPath = "user://settings.json";

	private static SettingsManager _instance;

	public float MasterVolume { get; set; } = 1f;
	public float MusicVolume { get; set; } = 0.75f;
	public float SfxVolume { get; set; } = 0.85f;
	public float UiVolume { get; set; } = 0.6f;
	public int WindowMode { get; set; } = 0;

	public static SettingsManager Instance => _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<SettingsManager>("SettingsManager");

	public override void _Ready()
	{
		_instance = this;
		LoadSettings();
	}

	public void SaveSettings()
	{
		Godot.Collections.Dictionary settings = new()
		{
			["master_volume"] = MasterVolume,
			["music_volume"] = MusicVolume,
			["sfx_volume"] = SfxVolume,
			["ui_volume"] = UiVolume,
			["window_mode"] = WindowMode
		};

		string json = Json.Stringify(settings);
		using (var file = FileAccess.Open(SettingsPath, FileAccess.ModeFlags.Write))
		{
			if (file != null)
				file.StoreString(json);
		}
	}

	private void LoadSettings()
	{
		if (!FileAccess.FileExists(SettingsPath))
			return;

		using var file = FileAccess.Open(SettingsPath, FileAccess.ModeFlags.Read);
		if (file == null)
			return;

		var json = new Json();
		if (json.Parse(file.GetAsText()) != Error.Ok)
			return;
		if (json.Data.VariantType != Variant.Type.Dictionary)
			return;

		Godot.Collections.Dictionary data = json.Data.As<Godot.Collections.Dictionary>();
		if (data.ContainsKey("master_volume")) MasterVolume = data["master_volume"].AsSingle();
		if (data.ContainsKey("music_volume")) MusicVolume = data["music_volume"].AsSingle();
		if (data.ContainsKey("sfx_volume")) SfxVolume = data["sfx_volume"].AsSingle();
		if (data.ContainsKey("ui_volume")) UiVolume = data["ui_volume"].AsSingle();
		if (data.ContainsKey("window_mode")) WindowMode = data["window_mode"].AsInt32();
	}
}
