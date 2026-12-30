using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Universal fire-and-forget event bus. Systems announce and listen over named,
/// typed channels instead of holding direct references to each other, so per-frame
/// systems stay decoupled and fan-out is one Publish call.
/// Pure C# delegates (no Godot signal marshaling) since all systems are C#.
/// PigeonPost (in-game mechanic) reuses this same pub/sub pattern at the story layer.
/// </summary>
public partial class StarLight : Node
{
	public const string TopicSceneChanged = "scene.changed";
	public const string TopicGameState = "game.state";
	public const string TopicSaveLoaded = "save.loaded";
	public const string TopicSaveSaved = "save.saved";
	public const string TopicMusicChanged = "music.changed";
	public const string TopicEntitySpawned = "entity.spawned";
	public const string TopicEntityDespawned = "entity.despawned";
	public const string TopicEntityEvolved = "entity.evolved";
	public const string TopicZoneChanged = "zone.changed";
	public const string TopicTerrainTelegraph = "terrain.telegraph";
	public const string TopicTerrainBreach = "terrain.breach";
	public const string TopicShotFired = "combat.shot.fired";
	public const string TopicShotHit = "combat.shot.hit";
	public const string TopicActionEmitted = "action.emitted";

	/// <summary>Generic context-tagged action event fired alongside TopicActionEmitted.</summary>
	public event Action<ActionEventPayload> ActionEmitted;

	private static StarLight _instance;
	private readonly Dictionary<string, List<Delegate>> _channels = new();

	public static StarLight Instance => _instance ?? (Engine.GetMainLoop() as SceneTree).Root.GetNode<StarLight>("StarLight");

	public override void _Ready()
	{
		_instance = this;
	}

	public void Subscribe<T>(string topic, Action<T> handler)
	{
		string key = ChannelKey(topic, typeof(T));
		if (!_channels.TryGetValue(key, out var handlers))
		{
			handlers = new List<Delegate>();
			_channels[key] = handlers;
		}
		handlers.Add(handler);
	}

	public void Unsubscribe<T>(string topic, Action<T> handler)
	{
		if (_channels.TryGetValue(ChannelKey(topic, typeof(T)), out var handlers))
			handlers.Remove(handler);
	}

	public void Publish<T>(string topic, T payload)
	{
		if (!_channels.TryGetValue(ChannelKey(topic, typeof(T)), out var handlers))
			return;
		for (int i = handlers.Count - 1; i >= 0; i--)
			((Action<T>)handlers[i]).Invoke(payload);
	}

	/// <summary>
	/// Standardized generic action event emitter (actionId, source, lightweight context dictionary).
	/// Fans out to both the C# <see cref="ActionEmitted"/> event and <see cref="TopicActionEmitted"/> channel.
	/// </summary>
	public void EmitAction(string actionId, string source, IReadOnlyDictionary<string, string> context = null)
	{
		var payload = new ActionEventPayload(
			actionId ?? string.Empty,
			source ?? string.Empty,
			context ?? EmptyContext);
		ActionEmitted?.Invoke(payload);
		Publish(TopicActionEmitted, payload);
	}

	private static readonly IReadOnlyDictionary<string, string> EmptyContext = new Dictionary<string, string>();

	/// <summary>
	/// Typed + Godot-callable bridge for ZoneManager's zone-change broadcasts.
	/// Publishes a ZoneChangedEvent onto <see cref="TopicZoneChanged"/>.
	/// </summary>
	public void PublishZoneChanged(string zoneId, Godot.Collections.Array<string> tags, string description, int seed)
	{
		var tagList = new List<string>(tags?.Count ?? 0);
		if (tags != null)
		{
			foreach (string t in tags)
				tagList.Add(t);
		}
		Publish(TopicZoneChanged, new ZoneChangedEvent(zoneId, tagList, description, seed));
	}

	private static string ChannelKey(string topic, System.Type channelType) => topic + ":" + channelType.FullName;
}

/// <summary>
/// Standardized context-tagged action event payload emitted on <see cref="StarLight.TopicActionEmitted"/>.
/// </summary>
public sealed record ActionEventPayload(
	string ActionId,
	string Source,
	IReadOnlyDictionary<string, string> Context
);

/// <summary>
/// Event payload published on <see cref="StarLight.TopicZoneChanged"/> when active zone changes.
/// </summary>
public sealed record ZoneChangedEvent(string ZoneId, IReadOnlyList<string> Tags, string Description, int Seed);
