using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using CelestialHearts2.Systems.Saves;

public partial class SaveManager : Node
{
	private const string ProfilePath = "user://profile.json";
	private const string SavesDir = "user://saves";
	public const string AutoSaveSlotId = "autosave";
	private const string DefaultSlotId = "slot_01";
	private const string DefaultShipCodename = "KEEL-0";
	private const int CurrentSchemaVersion = 2;

	private const string KeyVersion = "version";
	private const string KeyPlaytime = "playtime_seconds";
	private const string KeyCreatedAt = "created_at";
	private const string KeyLastSavedAt = "last_saved_at";
	private const string KeyStorySeed = "story_seed";
	private const string KeyWorldSeed = "world_seed";
	private const string KeyZoneId = "zone_id";
	private const string KeyZoneName = "zone_name";
	private const string KeySelectedShipCodename = "selected_ship_codename";
	private const string KeySelectedShipConfigPath = "selected_ship_config_path";
	private const string KeyUnlockedFidelityTier = "unlocked_fidelity_tier";
	private const string KeyAvatarPos = "avatar_pos";
	private const string KeyAvatarYaw = "avatar_yaw";
	private const string KeyBlackboardFlags = "blackboard_flags";
	private const string KeyUnlockedBootKeys = "unlocked_boot_keys";

	private static readonly string[] KnownSlots = { AutoSaveSlotId, "slot_01", "slot_02", "slot_03" };

	private static SaveManager _instance;

	public static SaveManager Instance =>
		_instance ?? (Engine.GetMainLoop() as SceneTree)?.Root?.GetNodeOrNull<SaveManager>("SaveManager");

	public string ActiveSlotId { get; private set; } = DefaultSlotId;
	public Godot.Collections.Dictionary ActiveSaveData { get; private set; } = new();

	public override void _Ready()
	{
		_instance = this;
		EnsureSavesDirectory();
		CallDeferred(nameof(RegisterCapabilities));
	}

	private void RegisterCapabilities()
	{
		var bus = Constellation.Instance;
		if (bus == null) return;

		bus.RegisterHandler<bool>(
			Constellation.TopicSaveExists,
			HasSave,
			"Returns whether any save slot exists.",
			nameof(SaveManager));

		bus.RegisterHandler<string>(
			Constellation.TopicSaveShipCodenameGet,
			GetSelectedShipCodename,
			"Returns the currently selected ShipAI codename.",
			nameof(SaveManager));

		bus.RegisterHandler<string, bool>(
			Constellation.TopicSaveShipCodenameSet,
			codename => { SetSelectedShipCodename(codename); return true; },
			"Persists the selected ShipAI codename.",
			nameof(SaveManager));

		bus.RegisterHandler<Godot.Collections.Array>(
			Constellation.TopicSaveBootKeysGet,
			GetUnlockedBootKeys,
			"Returns unlocked boot key entitlement IDs from user://profile.json.",
			nameof(SaveManager));

		bus.RegisterHandler<string, bool>(
			Constellation.TopicSaveBootKeysAdd,
			AddUnlockedBootKey,
			"Adds an unlocked boot key entitlement ID to user://profile.json.",
			nameof(SaveManager));
	}

	// ------------------------------------------------------------------
	// Account Profile (user://profile.json) — survives NewGame()
	// ------------------------------------------------------------------

	public Godot.Collections.Array GetUnlockedBootKeys()
	{
		var profile = LoadProfileRaw();
		if (profile.TryGetValue(KeyUnlockedBootKeys, out Variant val) && val.VariantType == Variant.Type.Array)
			return val.AsGodotArray().Duplicate();

		return new Godot.Collections.Array();
	}

	public bool AddUnlockedBootKey(string entitlementId)
	{
		if (string.IsNullOrWhiteSpace(entitlementId))
			return false;

		string trimmed = entitlementId.Trim();
		var profile = LoadProfileRaw();
		var keys = profile.TryGetValue(KeyUnlockedBootKeys, out Variant existingVal) && existingVal.VariantType == Variant.Type.Array
			? existingVal.AsGodotArray()
			: new Godot.Collections.Array();

		foreach (Variant existing in keys)
		{
			if (existing.VariantType == Variant.Type.String && existing.AsString() == trimmed)
				return false;
		}

		keys.Add(trimmed);
		profile[KeyVersion] = 1;
		profile[KeyUnlockedBootKeys] = keys;
		WriteAtomic(ProfilePath, profile);
		return true;
	}

	private Godot.Collections.Dictionary LoadProfileRaw()
	{
		var (data, _) = LoadJsonWithBackup(ProfilePath);
		if (!data.ContainsKey(KeyVersion))
			data[KeyVersion] = 1;
		if (!data.ContainsKey(KeyUnlockedBootKeys) || data[KeyUnlockedBootKeys].VariantType != Variant.Type.Array)
			data[KeyUnlockedBootKeys] = new Godot.Collections.Array();
		return data;
	}

	// ------------------------------------------------------------------
	// Slot-Based Run Saves (user://saves/<slot_id>.json)
	// ------------------------------------------------------------------

	public bool HasSave() => !string.IsNullOrEmpty(GetMostRecentSlotId());

	public string GetMostRecentSlotId()
	{
		var slots = ListSlots();
		return slots.Count > 0 ? slots[0].SlotId : string.Empty;
	}

	public List<SaveSlotMetadata> ListSlots()
	{
		EnsureSavesDirectory();
		var results = new List<SaveSlotMetadata>();

		foreach (string slotId in KnownSlots)
		{
			string path = SlotPath(slotId);
			if (!FileAccess.FileExists(path) && !FileAccess.FileExists(path + ".bak"))
				continue;

			var (data, usedBackup) = LoadJsonWithBackup(path);
			if (!data.ContainsKey(KeyVersion))
				continue;

			string codename = ReadString(data, KeySelectedShipCodename, DefaultShipCodename);
			if (string.IsNullOrWhiteSpace(codename))
				codename = DefaultShipCodename;
			string zoneId = ReadString(data, KeyZoneId, "origin_planet");
			string zoneName = ReadString(data, KeyZoneName, "Home World");
			int worldSeed = ReadInt(data, KeyWorldSeed, 12345);
			int schemaVersion = ReadInt(data, KeyVersion, 1);
			double unixSec = ReadDouble(data, KeyLastSavedAt, ReadDouble(data, KeyCreatedAt, 0.0));
			float playtime = ReadFloat(data, KeyPlaytime, 0f);

			DateTime savedUtc = unixSec > 0.0
				? DateTimeOffset.FromUnixTimeSeconds((long)unixSec).UtcDateTime
				: DateTime.UtcNow;

			string thumbPath = $"{SavesDir}/{slotId}.png";

			results.Add(new SaveSlotMetadata
			{
				SlotId = slotId,
				DisplayTitle = $"{codename} // {zoneName}",
				ShipCodename = codename,
				ZoneId = zoneId,
				ZoneName = zoneName,
				WorldSeed = worldSeed,
				SchemaVersion = schemaVersion,
				SavedAtUtc = savedUtc,
				PlayTime = TimeSpan.FromSeconds(Math.Max(0f, playtime)),
				ThumbnailPath = FileAccess.FileExists(thumbPath) ? thumbPath : null,
				IsAutoSave = slotId == AutoSaveSlotId,
				UsedBackupRecovery = usedBackup
			});
		}

		// Pin autosave first if present, otherwise sort most-recent first.
		return results
			.OrderByDescending(m => m.IsAutoSave)
			.ThenByDescending(m => m.SavedAtUtc)
			.ToList();
	}

	public void NewGame()
	{
		ActiveSlotId = DefaultSlotId;
		double now = Time.GetUnixTimeFromSystem();
		var save = new Godot.Collections.Dictionary
		{
			[KeyVersion] = CurrentSchemaVersion,
			[KeyPlaytime] = 0f,
			[KeyCreatedAt] = now,
			[KeyLastSavedAt] = now,
			[KeySelectedShipCodename] = DefaultShipCodename,
			[KeySelectedShipConfigPath] = "",
			[KeyZoneId] = "origin_planet",
			[KeyZoneName] = "Home World",
			[KeyBlackboardFlags] = new Godot.Collections.Dictionary()
		};
		ActiveSaveData = save.Duplicate() as Godot.Collections.Dictionary ?? new Godot.Collections.Dictionary();
		WriteAtomic(SlotPath(ActiveSlotId), save);

		var tree = Engine.GetMainLoop() as SceneTree;
		if (tree?.Root is Node root)
		{
			var game = root.GetNodeOrNull<Game>("Game");
			game?.OnNewGame();
		}
	}

	public void SaveProgress(float playtimeSeconds)
	{
		Godot.Collections.Dictionary save = LoadSlotRaw(ActiveSlotId);
		EnsureSaveDefaults(save);
		save[KeyPlaytime] = playtimeSeconds;
		save[KeyLastSavedAt] = Time.GetUnixTimeFromSystem();
		ActiveSaveData = save.Duplicate() as Godot.Collections.Dictionary ?? new Godot.Collections.Dictionary();
		WriteAtomic(SlotPath(ActiveSlotId), save);
	}

	public void SaveSlot(
		string slotId,
		float playtimeSeconds,
		int storySeed,
		int worldSeed,
		string zoneId,
		string zoneName,
		Vector3 avatarPos,
		float avatarYaw,
		IReadOnlyDictionary<string, string> blackboardFlags)
	{
		if (string.IsNullOrWhiteSpace(slotId))
			slotId = DefaultSlotId;

		EnsureSavesDirectory();
		ActiveSlotId = slotId;

		double now = Time.GetUnixTimeFromSystem();
		var save = LoadSlotRaw(slotId);
		EnsureSaveDefaults(save);

		if (!save.ContainsKey(KeyCreatedAt) || ReadDouble(save, KeyCreatedAt, 0.0) <= 0.0)
			save[KeyCreatedAt] = now;

		save[KeyVersion] = CurrentSchemaVersion;
		save[KeyPlaytime] = playtimeSeconds;
		save[KeyLastSavedAt] = now;
		save[KeyStorySeed] = storySeed;
		save[KeyWorldSeed] = worldSeed;
		save[KeyZoneId] = string.IsNullOrWhiteSpace(zoneId) ? "origin_planet" : zoneId;
		save[KeyZoneName] = string.IsNullOrWhiteSpace(zoneName) ? "Home World" : zoneName;
		save[KeyAvatarPos] = new Godot.Collections.Dictionary
		{
			["x"] = avatarPos.X,
			["y"] = avatarPos.Y,
			["z"] = avatarPos.Z
		};
		save[KeyAvatarYaw] = avatarYaw;

		var flagsDict = new Godot.Collections.Dictionary();
		if (blackboardFlags != null)
		{
			foreach (var kvp in blackboardFlags)
				flagsDict[kvp.Key] = kvp.Value;
		}
		save[KeyBlackboardFlags] = flagsDict;

		ActiveSaveData = save.Duplicate() as Godot.Collections.Dictionary ?? new Godot.Collections.Dictionary();
		WriteAtomic(SlotPath(slotId), save);
	}

	public bool LoadSlot(string slotId)
	{
		if (string.IsNullOrWhiteSpace(slotId))
			return false;

		string path = SlotPath(slotId);
		if (!FileAccess.FileExists(path) && !FileAccess.FileExists(path + ".bak"))
			return false;

		var (data, usedBackup) = LoadJsonWithBackup(path);
		if (!data.ContainsKey(KeyVersion))
			return false;

		EnsureSaveDefaults(data);
		ActiveSlotId = slotId;
		ActiveSaveData = data;
		if (usedBackup)
			GD.PushWarning($"[SaveManager] Recovered slot '{slotId}' from backup (.bak).");
		return true;
	}

	public bool DeleteSlot(string slotId)
	{
		if (string.IsNullOrWhiteSpace(slotId) || slotId == AutoSaveSlotId)
			return false;

		string path = SlotPath(slotId);
		bool removed = false;
		if (FileAccess.FileExists(path))
		{
			DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
			removed = true;
		}
		if (FileAccess.FileExists(path + ".bak"))
			DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path + ".bak"));
		if (FileAccess.FileExists(path + ".tmp"))
			DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path + ".tmp"));

		if (ActiveSlotId == slotId)
		{
			ActiveSlotId = DefaultSlotId;
			ActiveSaveData = new Godot.Collections.Dictionary();
		}

		return removed;
	}

	public int GetUnlockedFidelityTier()
	{
		var save = ActiveSaveData.Count > 0 ? ActiveSaveData : LoadSlotRaw(ActiveSlotId);
		return Mathf.Clamp(ReadInt(save, KeyUnlockedFidelityTier, 0), 0, 3);
	}

	public void SetUnlockedFidelityTier(int tier)
	{
		var save = LoadSlotRaw(ActiveSlotId);
		EnsureSaveDefaults(save);
		int clamped = Mathf.Clamp(tier, 0, 3);
		save[KeyUnlockedFidelityTier] = clamped;
		ActiveSaveData = save.Duplicate() as Godot.Collections.Dictionary ?? new Godot.Collections.Dictionary();
		WriteAtomic(SlotPath(ActiveSlotId), save);
	}

	public string GetSelectedShipCodename()
	{
		var save = ActiveSaveData.Count > 0 ? ActiveSaveData : LoadSlotRaw(ActiveSlotId);
		string codename = ReadString(save, KeySelectedShipCodename, DefaultShipCodename);
		return string.IsNullOrWhiteSpace(codename) ? DefaultShipCodename : codename;
	}

	public void SetSelectedShipCodename(string codename)
	{
		var save = LoadSlotRaw(ActiveSlotId);
		EnsureSaveDefaults(save);
		save[KeySelectedShipCodename] = string.IsNullOrWhiteSpace(codename) ? DefaultShipCodename : codename.Trim();
		ActiveSaveData = save.Duplicate() as Godot.Collections.Dictionary ?? new Godot.Collections.Dictionary();
		WriteAtomic(SlotPath(ActiveSlotId), save);
	}

	// ------------------------------------------------------------------
	// Atomic IO & Helpers
	// ------------------------------------------------------------------

	private static string SlotPath(string slotId) => $"{SavesDir}/{slotId}.json";

	private static void EnsureSavesDirectory()
	{
		string globalDir = ProjectSettings.GlobalizePath(SavesDir);
		if (!DirAccess.DirExistsAbsolute(globalDir))
			DirAccess.MakeDirRecursiveAbsolute(globalDir);
	}

	private static void EnsureSaveDefaults(Godot.Collections.Dictionary save)
	{
		if (!save.ContainsKey(KeyVersion))
			save[KeyVersion] = CurrentSchemaVersion;
		if (!save.ContainsKey(KeySelectedShipCodename) || save[KeySelectedShipCodename].VariantType != Variant.Type.String)
			save[KeySelectedShipCodename] = DefaultShipCodename;
		if (!save.ContainsKey(KeySelectedShipConfigPath) || save[KeySelectedShipConfigPath].VariantType != Variant.Type.String)
			save[KeySelectedShipConfigPath] = "";
		if (!save.ContainsKey(KeyBlackboardFlags) || save[KeyBlackboardFlags].VariantType != Variant.Type.Dictionary)
			save[KeyBlackboardFlags] = new Godot.Collections.Dictionary();
		if (!save.ContainsKey(KeyUnlockedFidelityTier))
			save[KeyUnlockedFidelityTier] = 0;
	}

	private static Godot.Collections.Dictionary LoadSlotRaw(string slotId)
	{
		var (data, _) = LoadJsonWithBackup(SlotPath(slotId));
		EnsureSaveDefaults(data);
		return data;
	}

	private static (Godot.Collections.Dictionary Data, bool UsedBackup) LoadJsonWithBackup(string path)
	{
		if (TryReadJsonDict(path, out var primary))
			return (primary, false);

		string bakPath = path + ".bak";
		if (TryReadJsonDict(bakPath, out var backup))
			return (backup, true);

		return (new Godot.Collections.Dictionary(), false);
	}

	private static bool TryReadJsonDict(string path, out Godot.Collections.Dictionary result)
	{
		result = new Godot.Collections.Dictionary();
		if (!FileAccess.FileExists(path))
			return false;

		using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
		if (file == null)
			return false;

		var json = new Json();
		if (json.Parse(file.GetAsText()) != Error.Ok || json.Data.VariantType != Variant.Type.Dictionary)
			return false;

		var data = json.Data.As<Godot.Collections.Dictionary>();
		if (data == null)
			return false;

		result = data.Duplicate() as Godot.Collections.Dictionary ?? new Godot.Collections.Dictionary();
		return true;
	}

	private static void WriteAtomic(string path, Godot.Collections.Dictionary data)
	{
		string globalPath = ProjectSettings.GlobalizePath(path);
		string globalTmp = globalPath + ".tmp";
		string globalBak = globalPath + ".bak";
		string json = Json.Stringify(data);

		string dir = System.IO.Path.GetDirectoryName(globalPath);
		if (!string.IsNullOrEmpty(dir) && !DirAccess.DirExistsAbsolute(dir))
			DirAccess.MakeDirRecursiveAbsolute(dir);

		using (var file = FileAccess.Open(path + ".tmp", FileAccess.ModeFlags.Write))
		{
			if (file == null)
			{
				GD.PushError($"[SaveManager] Failed to open temp save file: {path}.tmp");
				return;
			}
			file.StoreString(json);
			file.Flush();
		}

		// Rotate existing primary -> .bak, then promote .tmp -> primary.
		if (FileAccess.FileExists(path))
		{
			if (FileAccess.FileExists(path + ".bak"))
				DirAccess.RemoveAbsolute(globalBak);
			DirAccess.RenameAbsolute(globalPath, globalBak);
		}

		DirAccess.RenameAbsolute(globalTmp, globalPath);
	}

	private static string ReadString(Godot.Collections.Dictionary d, string key, string fallback) =>
		d.TryGetValue(key, out Variant v) && v.VariantType == Variant.Type.String ? v.AsString() : fallback;

	private static int ReadInt(Godot.Collections.Dictionary d, string key, int fallback) =>
		d.TryGetValue(key, out Variant v) ? v.AsInt32() : fallback;

	private static float ReadFloat(Godot.Collections.Dictionary d, string key, float fallback) =>
		d.TryGetValue(key, out Variant v) ? v.AsSingle() : fallback;

	private static double ReadDouble(Godot.Collections.Dictionary d, string key, double fallback) =>
		d.TryGetValue(key, out Variant v) ? v.AsDouble() : fallback;
}
