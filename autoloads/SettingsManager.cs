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
	public float MouseSensitivity { get; set; } = 0.004f;
	public bool InvertMouseX { get; set; } = false;
	public bool InvertMouseY { get; set; } = false;
	public float CameraOffsetX { get; set; } = -1.0f;
	public float ProximityReactivity { get; set; } = 1.0f;

	public event System.Action SettingsChanged;

	public static SettingsManager Instance => _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<SettingsManager>("SettingsManager");

	public override void _Ready()
	{
		_instance = this;
		LoadSettings();
		ApplyShaderGlobals();
		CallDeferred(nameof(RegisterCapabilities));
	}

	private void ApplyShaderGlobals()
	{
		RenderingServer.GlobalShaderParameterSet("rydia_reactivity", Mathf.Clamp(ProximityReactivity, 0.0f, 3.0f));
	}

	private void RegisterCapabilities()
	{
		var bus = Constellation.Instance;
		if (bus == null) return;

		bus.RegisterHandler<Godot.Collections.Dictionary>(
			Constellation.TopicSettingsSnapshot,
			() => new Godot.Collections.Dictionary
			{
				["master_volume"] = MasterVolume,
				["music_volume"] = MusicVolume,
				["sfx_volume"] = SfxVolume,
				["ui_volume"] = UiVolume,
				["window_mode"] = WindowMode,
				["mouse_sensitivity"] = MouseSensitivity,
				["invert_mouse_x"] = InvertMouseX,
				["invert_mouse_y"] = InvertMouseY,
				["camera_offset_x"] = CameraOffsetX
			},
			"Returns a snapshot of current user settings.",
			nameof(SettingsManager));
	}

	public void SaveSettings()
	{
		Godot.Collections.Dictionary settings = new()
		{
			["master_volume"] = MasterVolume,
			["music_volume"] = MusicVolume,
			["sfx_volume"] = SfxVolume,
			["ui_volume"] = UiVolume,
			["window_mode"] = WindowMode,
			["mouse_sensitivity"] = MouseSensitivity,
			["invert_mouse_x"] = InvertMouseX,
			["invert_mouse_y"] = InvertMouseY,
			["camera_offset_x"] = CameraOffsetX,
			["proximity_reactivity"] = ProximityReactivity
		};

		string json = Json.Stringify(settings);
		using (var file = FileAccess.Open(SettingsPath, FileAccess.ModeFlags.Write))
		{
			if (file != null)
				file.StoreString(json);
		}

		ApplyShaderGlobals();
		SettingsChanged?.Invoke();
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
		if (data.ContainsKey("mouse_sensitivity")) MouseSensitivity = data["mouse_sensitivity"].AsSingle();
		if (data.ContainsKey("invert_mouse_x")) InvertMouseX = data["invert_mouse_x"].AsBool();
		if (data.ContainsKey("invert_mouse_y")) InvertMouseY = data["invert_mouse_y"].AsBool();
		if (data.ContainsKey("camera_offset_x")) CameraOffsetX = data["camera_offset_x"].AsSingle();
		if (data.ContainsKey("proximity_reactivity")) ProximityReactivity = Mathf.Clamp(data["proximity_reactivity"].AsSingle(), 0.0f, 3.0f);
	}
}
