using Godot;

public partial class SaveManager : Node
{
	private const string SavePath = "user://save.json";

	private static SaveManager _instance;

	public static SaveManager Instance => _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<SaveManager>("SaveManager");

	public override void _Ready()
	{
		_instance = this;
		CallDeferred(nameof(RegisterCapabilities));
	}

	private void RegisterCapabilities()
	{
		var bus = Constellation.Instance;
		if (bus == null) return;

		bus.RegisterHandler<bool>(
			Constellation.TopicSaveExists,
			HasSave,
			"Returns whether a save file exists.",
			nameof(SaveManager));
	}

	public bool HasSave()
	{
		return FileAccess.FileExists(SavePath);
	}

	public void NewGame()
	{
		var save = new Godot.Collections.Dictionary
		{
			["version"] = 1,
			["playtime_seconds"] = 0f,
			["created_at"] = Time.GetTicksMsec()
		};
		WriteSave(save);

		// Wait for Game node to be instantiated before triggering OnNewGame
		var tree = (Engine.GetMainLoop() as SceneTree);
		if (tree != null)
		{
			var gameNode = tree.Root;
			if (gameNode is Node root)
			{
				var game = root.GetNodeOrNull<Game>("Game");
				game?.OnNewGame();
			}
		}
	}

	public void SaveProgress(float playtimeSeconds)
	{
		Godot.Collections.Dictionary save = LoadRaw();
		save["playtime_seconds"] = playtimeSeconds;
		save["last_saved_at"] = Time.GetTicksMsec();
		WriteSave(save);
	}

	private Godot.Collections.Dictionary LoadRaw()
	{
		if (!FileAccess.FileExists(SavePath))
			return new Godot.Collections.Dictionary();

		using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
		if (file == null)
			return new Godot.Collections.Dictionary();

		var json = new Json();
		if (json.Parse(file.GetAsText()) != Error.Ok)
			return new Godot.Collections.Dictionary();
		if (json.Data.VariantType != Variant.Type.Dictionary)
			return new Godot.Collections.Dictionary();

		Godot.Collections.Dictionary data = json.Data.As<Godot.Collections.Dictionary>();
		if (!data.ContainsKey("version"))
			return new Godot.Collections.Dictionary();

		return data.Duplicate() as Godot.Collections.Dictionary ?? new Godot.Collections.Dictionary();
	}

	private void WriteSave(Godot.Collections.Dictionary save)
	{
		string json = Json.Stringify(save);
		using (var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write))
		{
			if (file != null)
				file.StoreString(json);
		}
	}
}
