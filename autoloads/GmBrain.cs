using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Systems.Tracery;
using SkeletonGreen.Core.Commands;

/// <summary>
/// Non-spatial GM Brain autoload. Subscribes to StarLight/Constellation,
/// tracks mood/patience and per-tag counters on WorldBlackboard, enforces
/// per-tag cooldowns plus a global quiet window, executes bounded IGmCommand
/// allowlist actions, and uses TraceryGmResponder as its default offline source.
/// </summary>
public partial class GmBrain : Node, IGmCommandSink
{
	public const float DefaultTagCooldownSeconds = 8.0f;
	public const float GlobalQuietWindowSeconds = 2.5f;
	public const string TopicGmSnapshot = "gm.snapshot";
	public const string TopicGmMoodCue = "gm.mood_cue";

	private static GmBrain _instance;
	public static GmBrain Instance =>
		_instance ?? (Engine.GetMainLoop() as SceneTree)?.Root?.GetNodeOrNull<GmBrain>("GmBrain");

	public event Action<string> Spoke;

	public float Patience { get; private set; } = 1.0f;
	public string LastLine { get; private set; } = string.Empty;
	public string LastCueId { get; private set; } = string.Empty;
	public string Mood => Patience >= 0.65f ? "Calm" : (Patience >= 0.30f ? "Alert" : "Weary");

	private readonly Dictionary<string, double> _lastTagTime = new();
	private readonly HashSet<string> _seenIdempotencyKeys = new();
	private double _lastGlobalSpeakTime = -999.0;
	private long _commandTick;

	public override void _Ready()
	{
		_instance = this;
		SyncMoodToBlackboard();

		StarLight.Instance?.Subscribe<ActionEventPayload>(StarLight.TopicActionEmitted, OnActionEmitted);
		StarLight.Instance?.Subscribe<ZoneChangedEvent>(StarLight.TopicZoneChanged, OnZoneChanged);

		Constellation.Instance?.RegisterHandler<Dictionary<string, string>>(
			TopicGmSnapshot,
			GetSnapshot,
			"Returns GmBrain mood, patience, and last line.",
			nameof(GmBrain));

		Constellation.Instance?.RegisterHandler<IGmCommand, GmCommandResult>(
			"gm.command.execute",
			ExecuteCommand,
			"Executes an allowlisted IGmCommand via GmBrain.",
			nameof(GmBrain));
	}

	public override void _ExitTree()
	{
		if (_instance == this)
		{
			StarLight.Instance?.Unsubscribe<ActionEventPayload>(StarLight.TopicActionEmitted, OnActionEmitted);
			StarLight.Instance?.Unsubscribe<ZoneChangedEvent>(StarLight.TopicZoneChanged, OnZoneChanged);
			_instance = null;
		}
	}

	/// <summary>
	/// Single bounded execution gate for both offline Tracery commands and future LLM agents.
	/// </summary>
	public GmCommandResult ExecuteCommand(IGmCommand command)
	{
		if (!GmCommandAllowlist.IsAllowed(command, out string reason))
			return new GmCommandResult(false, command?.CommandId ?? string.Empty, reason);

		if (!string.IsNullOrEmpty(command.IdempotencyKey) && !_seenIdempotencyKeys.Add(command.IdempotencyKey))
			return new GmCommandResult(false, command.CommandId, "duplicate_idempotency_key");

		switch (command)
		{
			case AnnounceBarkCommand bark:
			{
				bool spoke = TrySpeakInternal(
					bark.Tag,
					GmCommandAllowlist.TruncateBark(bark.Line),
					bark.TagCooldownSeconds,
					bark.IgnoreCooldown);
				return new GmCommandResult(spoke, bark.CommandId, spoke ? "announced" : "rate_limited");
			}

			case GrantTagCommand grant:
			{
				string prefixed = grant.Tag.Contains(':') ? grant.Tag : $"{grant.Category}:{grant.Tag}";
				WorldBlackboard.Instance?.SetFlag($"gm.tag.{prefixed}", "1");
				CharacterSheetManager.Instance?.AddStoryTag(prefixed);
				return new GmCommandResult(true, grant.CommandId, "tag_granted");
			}

			case ShiftMoodCommand mood:
			{
				float clamped = GmCommandAllowlist.ClampMoodDelta(mood.PatienceDelta);
				Patience = Mathf.Clamp(Patience + clamped, 0f, 1f);
				SyncMoodToBlackboard();
				return new GmCommandResult(true, mood.CommandId, "mood_shifted");
			}

			case TriggerMoodCueCommand cue:
			{
				float intensity = GmCommandAllowlist.ClampCueIntensity(cue.Intensity);
				LastCueId = cue.CueId ?? string.Empty;
				StarLight.Instance?.EmitAction(
					TopicGmMoodCue,
					nameof(GmBrain),
					new Dictionary<string, string>
					{
						["cue_id"] = LastCueId,
						["intensity"] = intensity.ToString("F2", CultureInfo.InvariantCulture),
						["mood"] = Mood
					});
				return new GmCommandResult(true, cue.CommandId, "cue_emitted");
			}

			case SeedExplorationHookCommand hook:
			{
				var bb = WorldBlackboard.Instance;
				string questId = "hook_anomaly";
				bb?.SetFlag($"quest:{questId}:state", "active");
				bb?.SetFlag($"quest:{questId}:progress", "0");
				bb?.SetFlag("gm.hook.region", hook.RegionId ?? "origin_sector");
				bb?.SetFlag("gm.hook.archetype", hook.PoiArchetype ?? "relay_station");

				StarLight.Instance?.EmitAction(
					"exploration_hook_seeded",
					nameof(GmBrain),
					new Dictionary<string, string>
					{
						["quest_id"] = questId,
						["archetype"] = hook.PoiArchetype ?? "relay_station",
						["signal"] = hook.SignalSignature ?? "faint_harmonic"
					});

				string objLine = $"Objective logged: inspect the {hook.PoiArchetype ?? "relay"} beacon ({hook.SignalSignature ?? "faint_harmonic"}).";
				TrySpeakInternal($"quest.{questId}", objLine, tagCooldownSeconds: 0.0, ignoreCooldown: true);
				return new GmCommandResult(true, hook.CommandId, "hook_seeded");
			}

			default:
				return new GmCommandResult(false, command.CommandId, "unhandled");
		}
	}

	/// <summary>
	/// Convenience wrapper routing through the bounded AnnounceBarkCommand + ShiftMoodCommand schema.
	/// </summary>
	public bool TrySpeak(
		string tag,
		string line,
		float patienceDelta = 0f,
		double tagCooldownSeconds = DefaultTagCooldownSeconds,
		bool ignoreCooldown = false)
	{
		if (string.IsNullOrWhiteSpace(line))
			return false;

		long tick = ++_commandTick;
		int worldSeed = ZoneManager.Instance?.WorldSeed ?? 0;
		var bb = WorldBlackboard.Instance;
		var cmds = TraceryGmResponder.Respond(
			worldSeed,
			tick,
			tag,
			line,
			bb?.AsContext(),
			patienceDelta,
			tagCooldownSeconds,
			ignoreCooldown);

		bool spoke = false;
		for (int i = 0; i < cmds.Count; i++)
		{
			var res = ExecuteCommand(cmds[i]);
			if (cmds[i] is AnnounceBarkCommand && res.Accepted)
				spoke = true;
		}
		return spoke;
	}

	private bool TrySpeakInternal(string tag, string line, double tagCooldownSeconds, bool ignoreCooldown)
	{
		string safeTag = string.IsNullOrWhiteSpace(tag) ? "general" : tag;
		double now = Time.GetTicksMsec() / 1000.0;

		var bb = WorldBlackboard.Instance;
		bb?.IncrementCounter(safeTag);

		if (!ignoreCooldown)
		{
			if ((now - _lastGlobalSpeakTime) < GlobalQuietWindowSeconds)
				return false;

			if (_lastTagTime.TryGetValue(safeTag, out double prev) && (now - prev) < tagCooldownSeconds)
				return false;
		}

		_lastGlobalSpeakTime = now;
		_lastTagTime[safeTag] = now;
		LastLine = line;

		bb?.Announce(line, "Friday");
		Spoke?.Invoke(line);
		return true;
	}

	public Dictionary<string, string> GetSnapshot() => new()
	{
		["mood"] = Mood,
		["patience"] = Patience.ToString("F2", CultureInfo.InvariantCulture),
		["last_line"] = LastLine,
		["last_cue"] = LastCueId
	};

	private void OnActionEmitted(ActionEventPayload evt)
	{
		// Avoid reacting to our own mood cues.
		if (evt.ActionId == TopicGmMoodCue)
			return;

		// Two-key quest loop: advance quest:hook_anomaly on reaching beacon or hitting anomaly.
		var bb = WorldBlackboard.Instance;
		if (bb != null && bb.GetFlag("quest:hook_anomaly:state") == "active" &&
			(evt.ActionId == "hook_reached" || evt.ActionId == "anomaly_blasted"))
		{
			bb.SetFlag("quest:hook_anomaly:progress", "1");
			bb.SetFlag("quest:hook_anomaly:state", "done");

			long t = ++_commandTick;
			ExecuteCommand(new ShiftMoodCommand($"q:{t}:mood", $"q:{t}:mood", t, "Quest completed", 0.15f));
			ExecuteCommand(new TriggerMoodCueCommand($"q:{t}:cue", $"q:{t}:cue", t, "Quest chime", "chime_soft", 0.45f));
			ExecuteCommand(new GrantTagCommand($"q:{t}:tag", $"q:{t}:tag", t, "Quest title", "anomaly_scout", "title"));
			TrySpeakInternal("quest.hook_anomaly.done", "Beacon logged. Nice work, Anomaly Scout.", tagCooldownSeconds: 0.0, ignoreCooldown: true);
			return;
		}

		// Ship-swap roast + Indecisive Admiral Easter egg.
		if (evt.ActionId == "ship_swapped")
		{
			int swaps = bb?.IncrementCounter("ship_swapped") ?? 1;
			TrySpeak("ship_swapped", "Hull swap logged. Same pilot, shinier silhouette.", patienceDelta: 0f, tagCooldownSeconds: 0.0, ignoreCooldown: true);
			if (swaps >= 3 && bb != null && bb.GetFlag("gm.tag.gag:indecisive_admiral") != "1")
			{
				long t = ++_commandTick;
				ExecuteCommand(new ShiftMoodCommand($"ia:{t}:mood", $"ia:{t}:mood", t, "Indecisive Admiral gag", -0.08f));
				ExecuteCommand(new TriggerMoodCueCommand($"ia:{t}:cue", $"ia:{t}:cue", t, "Indecisive Admiral cue", "pulse_amber", 0.65f));
				ExecuteCommand(new GrantTagCommand($"ia:{t}:tag", $"ia:{t}:tag", t, "Indecisive Admiral title", "indecisive_admiral", "gag"));
				TrySpeakInternal("gag.indecisive_admiral", "Three hulls before lunch. Officially logging you as Indecisive Admiral.", tagCooldownSeconds: 0.0, ignoreCooldown: true);
			}
			return;
		}

		if (evt.ActionId.StartsWith("terrain.telegraph.", StringComparison.Ordinal))
		{
			TrySpeak(evt.ActionId, "Watch your footing. That ground just shifted.", patienceDelta: -0.05f);
		}
		else if (evt.Source == "CombatNarrativeBridge")
		{
			string line = evt.Context.TryGetValue("bark", out var bark) && !string.IsNullOrEmpty(bark)
				? bark
				: $"Reaction logged: {evt.ActionId}.";
			TrySpeak($"combat.{evt.ActionId}", line, patienceDelta: -0.02f);
		}
		else
		{
			WorldBlackboard.Instance?.IncrementCounter(evt.ActionId);
		}
	}

	private void OnZoneChanged(ZoneChangedEvent evt)
	{
		var bb = WorldBlackboard.Instance;
		if (bb != null)
			bb.SetFlag("zone_id", evt.ZoneId);

		long tick = ++_commandTick;
		int worldSeed = evt.Seed != 0 ? evt.Seed : (ZoneManager.Instance?.WorldSeed ?? 0);
		var cmds = TraceryGmResponder.Respond(
			worldSeed,
			tick,
			$"zone.{evt.ZoneId}",
			$"Entering {evt.ZoneId}.",
			bb?.AsContext(),
			patienceDelta: 0.1f,
			tagCooldownSeconds: 20.0);

		for (int i = 0; i < cmds.Count; i++)
			ExecuteCommand(cmds[i]);
	}

	private void SyncMoodToBlackboard()
	{
		var bb = WorldBlackboard.Instance;
		if (bb == null) return;
		bb.SetFlag("gm.patience", Patience.ToString("F2", CultureInfo.InvariantCulture));
		bb.SetFlag("gm.mood", Mood);
	}
}
