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

	[Export] public float SpawnIntervalSeconds { get; set; } = 25f;
	[Export] public int MaxActiveRoamingEnemies { get; set; } = 8;
	[Export] public float AgentTickIntervalSeconds { get; set; } = 5.5f;
	private const int MaxActiveAgents = 4;

	private readonly List<CelestialHearts2.ShipAi.ShipAiAgentProfile> _activeAgents = new();
	private int _agentCursor;
	private float _agentTimer;

	/// <summary>Optional external live LLM / heliotrope_enterprise bridge using the exact same IGmCommand schema.</summary>
	public IResonanceBridge ExternalBridge { get; set; }

	public IReadOnlyList<CelestialHearts2.ShipAi.ShipAiAgentProfile> ActiveAgents => _activeAgents;

	public Func<int> ActiveRoamingEnemyCountProvider { get; set; }
	public Func<bool> IsInCombatOrMenuProvider { get; set; }
	public event Action<SpawnEncounterCommand> EncounterSpawnRequested;

	private float _spawnTimer;

	/// <summary>Refreshes slot 0 (Friday) and slot 1 (active player ship) in the bounded agent roster.</summary>
	public void SyncActiveShipAgent(string codename)
	{
		int seed = ZoneManager.Instance?.WorldSeed ?? 1337;
		if (_activeAgents.Count == 0)
			_activeAgents.Add(CelestialHearts2.ShipAi.ShipAiAgentProfile.FromCodename("FRIDAY", seed));

		var shipProfile = CelestialHearts2.ShipAi.ShipAiAgentProfile.FromCodename(codename, seed);
		if (_activeAgents.Count == 1)
			_activeAgents.Add(shipProfile);
		else
			_activeAgents[1] = shipProfile;

		while (_activeAgents.Count > MaxActiveAgents)
			_activeAgents.RemoveAt(_activeAgents.Count - 1);
	}

	/// <summary>Phase D seam: external async agents submit bounded IGmCommand records through the exact same allowlist.</summary>
	public GmCommandResult TrySubmitExternalCommand(IGmCommand command) => ExecuteCommand(command);

	/// <summary>
	/// Phase D Lisp seam: parses a single S-expression or (progn ...) program from an external
	/// heliotrope_enterprise / LLM core and runs every command through ExecuteCommand.
	/// </summary>
	public List<GmCommandResult> SubmitLispProgram(string sexp, string rationale = "lisp_bridge")
	{
		var results = new List<GmCommandResult>();
		var commands = LispCommandParser.ParseProgram(sexp, _commandTick, rationale);
		_commandTick += commands.Count;
		for (int i = 0; i < commands.Count; i++)
			results.Add(ExecuteCommand(commands[i]));
		return results;
	}

	public override void _Process(double delta)
	{
		if (GetTree().Paused)
			return;
		if (IsInCombatOrMenuProvider != null)
		{
			try
			{
				if (IsInCombatOrMenuProvider())
					return;
			}
			catch (ObjectDisposedException)
			{
				IsInCombatOrMenuProvider = null;
				return;
			}
		}

		float dt = (float)delta;

		// Phase B: Round-robin utility tick over <= 4 active StarShipAI personas (zero extra threads).
		if (_activeAgents.Count > 0)
		{
			_agentTimer += dt;
			if (_agentTimer >= AgentTickIntervalSeconds)
			{
				_agentTimer = 0f;
				TickNextShipAgent();
			}
		}

		if (ActiveRoamingEnemyCountProvider != null)
		{
			try
			{
				if (ActiveRoamingEnemyCountProvider() >= MaxActiveRoamingEnemies)
					return;
			}
			catch (ObjectDisposedException)
			{
				ActiveRoamingEnemyCountProvider = null;
				return;
			}
		}

		_spawnTimer += dt;
		if (_spawnTimer >= SpawnIntervalSeconds)
		{
			_spawnTimer = 0f;
			ForceTagSpawnNow();
		}
	}

	private void TickNextShipAgent()
	{
		if (_activeAgents.Count == 0) return;
		var agent = _activeAgents[_agentCursor % _activeAgents.Count];
		_agentCursor = (_agentCursor + 1) % _activeAgents.Count;

		var bb = WorldBlackboard.Instance;
		var zone = ZoneManager.Instance?.CurrentZone;
		string zoneTag = zone?.PrimaryTag?.TagId ?? "frontier";
		long tick = ++_commandTick;

		// Deterministic utility pick: Banter / Survey / Escalate / Buff.
		float banterScore = agent.GoalWeightBanter;
		float surveyScore = agent.GoalWeightSurvey + (bb?.GetFlag($"quest:find_exit:{zone?.Id}:state", "") == "active" ? 0.15f : 0f);
		float buffScore = agent.GoalWeightBuff;

		if (surveyScore >= banterScore && surveyScore >= buffScore)
		{
			bb?.SetFlag($"{agent.KeyPrefix}:last_goal", "survey");
			ExecuteCommand(new TriggerMoodCueCommand(
				$"agent:{agent.Codename}:{tick}:cue",
				$"agent:{agent.Codename}:{tick}:cue",
				tick,
				$"{agent.Codename} survey ping",
				"pulse_cyan",
				0.35f));
		}
		else if (buffScore >= banterScore)
		{
			bb?.SetFlag($"{agent.KeyPrefix}:last_goal", "buff");
			ExecuteCommand(new AnnounceBarkCommand(
				$"agent:{agent.Codename}:{tick}:bark",
				$"agent:{agent.Codename}:{tick}:bark",
				tick,
				$"{agent.Codename} ambient check-in",
				$"ship.{agent.Codename.ToLowerInvariant()}",
				$"[{agent.Codename}] Telemetry nominal across {zoneTag}.",
				TagCooldownSeconds: 30.0,
				IgnoreCooldown: false));
		}
		else
		{
			bb?.SetFlag($"{agent.KeyPrefix}:last_goal", "banter");
			ExecuteCommand(new AnnounceBarkCommand(
				$"agent:{agent.Codename}:{tick}:banter",
				$"agent:{agent.Codename}:{tick}:banter",
				tick,
				$"{agent.Codename} ambient banter",
				$"ship.{agent.Codename.ToLowerInvariant()}",
				$"[{agent.Codename}] Holding vector in {zone?.Name ?? "the sector"} ({zoneTag}).",
				TagCooldownSeconds: 35.0,
				IgnoreCooldown: false));
		}
	}

	/// <summary>
	/// Derives next-zone narrative/biome tags from accumulated Cradle history on WorldBlackboard.
	/// </summary>
	public List<string> DeriveNextZoneTags()
	{
		var tags = new List<string>();
		var bb = WorldBlackboard.Instance;
		if (bb != null)
		{
			bool combatHeavy =
				bb.GetCounter("anomaly_blasted") > 0 ||
				bb.GetCounter("kills") > 0 ||
				bb.GetCounter("encounters") > 0;
			if (combatHeavy)
			{
				tags.Add("volatile");
				tags.Add("hunter_active");
			}

			bool shipFlux =
				bb.GetCounter("ship_swapped") >= 2 ||
				bb.GetFlag("gm.tag.gag:indecisive_admiral", "") == "1";
			if (shipFlux)
			{
				tags.Add("flux_unstable");
				tags.Add("chromatic");
			}

			if (bb.GetFlag("quest:hook_anomaly:state", "") == "done")
			{
				tags.Add("aether_awakened");
				tags.Add("ruin_rich");
			}
		}

		if (tags.Count == 0)
		{
			tags.Add("frontier");
			tags.Add("quiet");
		}
		return tags;
	}

	/// <summary>Dispatches one zone/AetherWeave tag-driven SpawnEncounterCommand through ExecuteCommand.</summary>
	public GmCommandResult ForceTagSpawnNow()
	{
		var zone = ZoneManager.Instance?.CurrentZone;
		string sectorId = zone?.Id ?? "origin_planet";
		string primaryTag = zone?.PrimaryTag?.TagId ?? "void_tag";
		string fluxTag = zone?.PrimaryTag?.FluxAbilityName ?? "VoidFlux";
		string encType = $"{primaryTag}_roam";
		long tick = ++_commandTick;
		int threat = Math.Clamp(1 + (int)(Math.Abs((1f - Patience)) * 2f), 1, 5);

		return ExecuteCommand(new SpawnEncounterCommand(
			$"gm_spawn:{tick}",
			$"gm_spawn:{tick}:{sectorId}",
			tick,
			"Periodic zone/AetherWeave encounter check",
			sectorId,
			encType,
			threat,
			new[] { primaryTag, fluxTag },
			300));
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

			case SpawnEncounterCommand spawn:
			{
				if (IsInCombatOrMenuProvider != null && IsInCombatOrMenuProvider())
					return new GmCommandResult(false, spawn.CommandId, "paused_in_combat_or_menu");
				if (ActiveRoamingEnemyCountProvider != null && ActiveRoamingEnemyCountProvider() >= MaxActiveRoamingEnemies)
					return new GmCommandResult(false, spawn.CommandId, "roaming_cap_reached");

				EncounterSpawnRequested?.Invoke(spawn);
				StarLight.Instance?.EmitAction(
					"encounter_spawn_dispatched",
					nameof(GmBrain),
					new Dictionary<string, string>
					{
						["sector_id"] = spawn.SectorId ?? "origin_planet",
						["encounter_type"] = spawn.EncounterType ?? "roam"
					});

				string tagSummary = (spawn.EntityTags != null && spawn.EntityTags.Length > 0)
					? string.Join("/", spawn.EntityTags)
					: "ambient";
				TrySpeakInternal(
					"gm.spawn_bark",
					$"Sensors caught {tagSummary} signatures nearby. Don't say I didn't warn you.",
					tagCooldownSeconds: 45.0,
					ignoreCooldown: false);
				return new GmCommandResult(true, spawn.CommandId, "encounter_spawned");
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
