using System;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.SpitefulCartography;

public enum DeltaResult
{
	Applied,
	BlockedIndestructible,
	BlockedProtectedAnchor,
	InsufficientTier
}

[Flags]
public enum TerrainStatusFlags
{
	None           = 0,
	Wet            = 1 << 0,
	AetherSoaked   = 1 << 1,
	UnstableGround = 1 << 2,
	Exposed        = 1 << 3,
	HeatHazard     = 1 << 4,
	AlarmActive    = 1 << 5
}

public readonly record struct ProtectedAnchorVolume(
	string SiteId,
	float CenterX,
	float CenterY,
	float CenterZ,
	float Radius,
	string Kind = "anchor"
);

public readonly record struct TerrainEditOutcome(
	DeltaResult Result,
	float EffectiveStrength,
	string BlockedById,
	int RequiredTier,
	TerrainStatusFlags TriggeredHazard
);

public readonly record struct TerrainTelegraphEvent(
	float WorldX,
	float WorldY,
	float WorldZ,
	string Kind,
	TerrainStatusFlags StatusFlag,
	float Severity,
	string SiteId
);

public enum SiteEncounterPhase
{
	Prep,
	ActiveTimer,
	ResolvedSuccess,
	ResolvedFailed
}

/// <summary>
/// Teardown-style two-phase timed encounter state machine for vault/ruin/trial sites:
///   Prep -> ActiveTimer -> ResolvedSuccess / ResolvedFailed.
/// Preserves carved prep routes during the timed run and signals delta reset on retry.
/// </summary>
public sealed class TimedSiteEncounter
{
	public string SiteId { get; }
	public SiteEncounterPhase Phase { get; private set; } = SiteEncounterPhase.Prep;
	public int TotalTargets { get; }
	public int CollectedTargets { get; private set; }
	public float RemainingSeconds { get; private set; }
	public int PrepCarvesCount { get; private set; }
	public bool NeedsDeltaFlush { get; private set; }

	public TimedSiteEncounter(string siteId, int totalTargets)
	{
		SiteId = siteId ?? string.Empty;
		TotalTargets = Math.Max(1, totalTargets);
	}

	public void RecordPrepCarve()
	{
		if (Phase == SiteEncounterPhase.Prep || Phase == SiteEncounterPhase.ActiveTimer)
			PrepCarvesCount++;
	}

	public void TriggerAlarm(float countdownSeconds)
	{
		if (Phase != SiteEncounterPhase.Prep)
			return;

		RemainingSeconds = MathF.Max(1f, countdownSeconds);
		Phase = SiteEncounterPhase.ActiveTimer;
	}

	public void CollectTarget()
	{
		if (Phase == SiteEncounterPhase.Prep)
			TriggerAlarm(60f);

		if (Phase == SiteEncounterPhase.ActiveTimer && CollectedTargets < TotalTargets)
			CollectedTargets++;
	}

	public bool TryCompleteEscape()
	{
		if (Phase != SiteEncounterPhase.ActiveTimer || CollectedTargets < TotalTargets)
			return false;

		Phase = SiteEncounterPhase.ResolvedSuccess;
		return true;
	}

	public void Tick(float deltaSeconds)
	{
		if (Phase != SiteEncounterPhase.ActiveTimer)
			return;

		RemainingSeconds = MathF.Max(0f, RemainingSeconds - MathF.Max(0f, deltaSeconds));
		if (RemainingSeconds <= 0f)
		{
			Phase = SiteEncounterPhase.ResolvedFailed;
			NeedsDeltaFlush = true;
		}
	}

	public void Reset()
	{
		Phase = SiteEncounterPhase.Prep;
		CollectedTargets = 0;
		RemainingSeconds = 0f;
		PrepCarvesCount = 0;
		NeedsDeltaFlush = true;
	}

	public void AcknowledgeDeltaFlush() => NeedsDeltaFlush = false;
}

/// <summary>
/// Pure C# authority enforcing protected site anchors, tool-tier gating,
/// debris fairness cap, and hazard/telegraph classification for TerrainDeltaRegistry.
/// </summary>
public sealed class TerrainGuardrailCore
{
	/// <summary>Erratic terrain-debris collision damage against the player is disabled for fairness.</summary>
	public const float MaxDebrisPlayerDamage = 0f;

	private readonly List<ProtectedAnchorVolume> _anchors = new();

	/// <summary>
	/// Builds a lightweight string context dictionary from a <see cref="TerrainTelegraphEvent"/>
	/// for StarLight's standardized action event contract (keeps TerrainGuardrails Godot-free).
	/// </summary>
	public static Dictionary<string, string> BuildTelegraphActionContext(in TerrainTelegraphEvent evt) => new()
	{
		["kind"] = evt.Kind ?? string.Empty,
		["status"] = evt.StatusFlag.ToString(),
		["severity"] = evt.Severity.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
		["site_id"] = evt.SiteId ?? string.Empty,
		["x"] = evt.WorldX.ToString("F1", System.Globalization.CultureInfo.InvariantCulture),
		["y"] = evt.WorldY.ToString("F1", System.Globalization.CultureInfo.InvariantCulture),
		["z"] = evt.WorldZ.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)
	};

	/// <summary>Optional hook fired whenever a telegraph is emitted (e.g. wired to StarLight.EmitAction).</summary>
	public Action<string, string, IReadOnlyDictionary<string, string>>? OnTelegraphAction { get; set; }

	public void NotifyTelegraph(in TerrainTelegraphEvent evt)
	{
		OnTelegraphAction?.Invoke(
			$"terrain.telegraph.{evt.Kind}",
			nameof(TerrainGuardrailCore),
			BuildTelegraphActionContext(evt));
	}

	public IReadOnlyList<ProtectedAnchorVolume> Anchors => _anchors;

	public void RegisterProtectedAnchor(ProtectedAnchorVolume anchor) => _anchors.Add(anchor);

	public int ClearAnchorsForSite(string siteId) =>
		_anchors.RemoveAll(a => a.SiteId == siteId);

	public TerrainEditOutcome EvaluateEdit(
		float worldX,
		float worldY,
		float worldZ,
		float radius,
		float toolPower,
		int toolTier,
		MaterialEntry material,
		bool isCarve)
	{
		if (isCarve)
		{
			// 1. Protected WorldFeatureSite anchors cannot be deleted or buried.
			for (int i = 0; i < _anchors.Count; i++)
			{
				var a = _anchors[i];
				float dx = worldX - a.CenterX;
				float dy = worldY - a.CenterY;
				float dz = worldZ - a.CenterZ;
				float rSum = a.Radius + MathF.Max(0f, radius);
				if (dx * dx + dy * dy + dz * dz <= rSum * rSum)
				{
					return new TerrainEditOutcome(
						DeltaResult.BlockedProtectedAnchor,
						0f,
						a.SiteId,
						(int)DestructibilityTier.Indestructible,
						TerrainStatusFlags.None);
				}
			}

			// 2. Indestructible materials (e.g. bedrock index 15) reject all tools.
			if (material.Destructibility == DestructibilityTier.Indestructible)
			{
				return new TerrainEditOutcome(
					DeltaResult.BlockedIndestructible,
					0f,
					string.Empty,
					(int)DestructibilityTier.Indestructible,
					TerrainStatusFlags.None);
			}

			// 3. Tool-tier gating against DestructibilityTier.
			int requiredTier = (int)material.Destructibility;
			if (toolTier < requiredTier)
			{
				return new TerrainEditOutcome(
					DeltaResult.InsufficientTier,
					0f,
					string.Empty,
					requiredTier,
					TerrainStatusFlags.None);
			}
		}

		// 4. Derive effective carve strength and environmental hazard telegraphs.
		float effective = isCarve
			? toolPower / MathF.Max(0.25f, material.Hardness)
			: toolPower;

		TerrainStatusFlags hazard = TerrainStatusFlags.None;
		if (material.ReactiveFlags.HasFlag(MaterialReactiveFlags.HeatHazard))
			hazard |= TerrainStatusFlags.HeatHazard;
		if (material.ReactiveFlags.HasFlag(MaterialReactiveFlags.AetherReactive))
			hazard |= TerrainStatusFlags.AetherSoaked;
		if (material.ReactiveFlags.HasFlag(MaterialReactiveFlags.Conductive))
			hazard |= TerrainStatusFlags.Wet;
		if (isCarve && material.Destructibility == DestructibilityTier.Brittle)
			hazard |= TerrainStatusFlags.UnstableGround;

		return new TerrainEditOutcome(DeltaResult.Applied, effective, string.Empty, 0, hazard);
	}
}
