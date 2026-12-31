using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.CharacterSheet;
using SkeletonGreen.Core.Commands;

namespace CelestialHearts2.Ui.Sortie;

/// <summary>
/// Stub-first Sortie loop controller. Runs 100% offline with local template arrays (0 LLM tokens),
/// routing announcements through WorldBlackboard, events through StarLight, and bounded GM
/// actions through GmBrain.ExecuteCommand / GmCommandAllowlist.
/// </summary>
public partial class SortieManager : Node
{
    private static readonly string[] GoalPool = { "survey", "salvage", "resonance", "escort", "anomaly", "beacon" };
    private static readonly string[] LaunchLines =
    {
        "Thrusters warm. Two crisp goals pinned to the board.",
        "Sortie window green. Keep the hull shiny and the risk paid.",
        "Local telemetry online. No cloud tokens harmed in this launch."
    };

    public SortieState State { get; } = new();
    public event Action StateChanged;
    public event Action EvolutionThresholdCrossed;

    private long _tick;

    public void LaunchSortie()
    {
        string codename = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
        int seed = Math.Abs(codename.GetHashCode()) + (int)(Time.GetTicksMsec() & 0xFFFF);

        State.IsActive = true;
        State.BeatIndex = 0;
        State.ActiveCodename = codename;
        State.GoalTagA = GoalPool[seed % GoalPool.Length];
        State.GoalTagB = GoalPool[(seed + 2) % GoalPool.Length];
        State.QuirkStickerId = string.Empty;
        State.SyncCount = 0;
        State.RiskStacks = 0;
        State.PendingXpReward = 25;
        State.EvolutionProgress = 0.10f;
        State.LastLine = $"[{codename}] {LaunchLines[seed % LaunchLines.Length]}";

        GmBrain.Instance?.ExecuteCommand(new AnnounceBarkCommand(
            NextId("launch"), NextId("launch"), _tick, "Sortie launch",
            "sortie.launch", State.LastLine, TagCooldownSeconds: 1.0, IgnoreCooldown: true));

        StarLight.Instance?.EmitAction(
            "sortie_launched",
            nameof(SortieManager),
            new Dictionary<string, string>
            {
                ["codename"] = codename,
                ["goal_a"] = State.GoalTagA,
                ["goal_b"] = State.GoalTagB
            });

        StateChanged?.Invoke();
    }

    public void ResolveChoice(string action)
    {
        if (!State.IsActive) return;

        string key = (action ?? string.Empty).ToLowerInvariant();
        switch (key)
        {
            case "scan":
                State.PendingXpReward += 20;
                State.EvolutionProgress += 0.18f;
                State.LastLine = $"[{State.ActiveCodename}] Scan sweep locked {State.GoalTagA} harmonics (+20 pending XP).";
                break;
            case "build":
                State.PendingXpReward += 25;
                State.EvolutionProgress += 0.22f;
                State.LastLine = $"[{State.ActiveCodename}] Field rig patched around {State.GoalTagB} (+25 pending XP).";
                break;
            case "bond":
                State.SyncCount++;
                State.PendingXpReward += 15;
                State.EvolutionProgress += 0.25f;
                State.LastLine = $"[{State.ActiveCodename}] Crew sync humming (+1 Sync, +15 pending XP).";
                break;
            default: // jump
                State.PendingXpReward += 10;
                State.LastLine = $"[{State.ActiveCodename}] Short jump executed to next sortie beat.";
                break;
        }

        State.BeatIndex = Mathf.Min(SortieState.MaxBeatIndex, State.BeatIndex + 1);
        CheckEvolutionThreshold();

        StarLight.Instance?.EmitAction(
            "sortie_choice_resolved",
            nameof(SortieManager),
            new Dictionary<string, string>
            {
                ["action"] = key,
                ["beat"] = State.BeatIndex.ToString()
            });

        StateChanged?.Invoke();
    }

    public void SubmitCustomComms(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        string trimmed = text.Trim();
        var brain = GmBrain.Instance;
        if (brain != null)
        {
            if (trimmed.StartsWith('('))
            {
                brain.SubmitLispProgram(trimmed, "sortie_custom_comms");
                State.LastLine = $"[{State.ActiveCodename}] Lisp comms dispatched through GmBrain.";
            }
            else
            {
                brain.ExecuteCommand(new AnnounceBarkCommand(
                    NextId("comms"), NextId("comms"), _tick, "Sortie custom comms",
                    "sortie.comms", $"[{State.ActiveCodename}] {trimmed}",
                    TagCooldownSeconds: 1.0, IgnoreCooldown: true));
                State.LastLine = $"[{State.ActiveCodename}] Comms logged: {trimmed}";
            }
        }
        StateChanged?.Invoke();
    }

    public void StampQuirk(string stickerId)
    {
        if (string.IsNullOrWhiteSpace(stickerId)) return;

        State.QuirkStickerId = stickerId;
        State.EvolutionProgress += 0.12f;
        WorldBlackboard.Instance?.SetFlag($"ship:{State.ActiveCodename.ToLowerInvariant()}:quirk", stickerId);

        StarLight.Instance?.EmitAction(
            "sortie_quirk_stamped",
            nameof(SortieManager),
            new Dictionary<string, string>
            {
                ["codename"] = State.ActiveCodename,
                ["sticker"] = stickerId
            });

        State.LastLine = $"[{State.ActiveCodename}] Quirk badge stamped: {stickerId}.";
        CheckEvolutionThreshold();
        StateChanged?.Invoke();
    }

    public void CompleteSyncResonance(bool hit)
    {
        if (hit)
        {
            State.SyncCount++;
            State.EvolutionProgress += 0.20f;
            State.PendingXpReward += 20;
            State.LastLine = $"[{State.ActiveCodename}] SYNC LOCK! Harmonic flash fired (+20 pending XP).";
            GmBrain.Instance?.ExecuteCommand(new TriggerMoodCueCommand(
                NextId("sync"), NextId("sync"), _tick, "Sortie sync lock", "pulse_cyan", 0.65f));
        }
        else
        {
            State.LastLine = $"[{State.ActiveCodename}] Sync drifted slightly—re-tuning next beat.";
        }

        StarLight.Instance?.EmitAction(
            "sortie_sync_resonance",
            nameof(SortieManager),
            new Dictionary<string, string> { ["hit"] = hit ? "1" : "0" });

        CheckEvolutionThreshold();
        StateChanged?.Invoke();
    }

    public void BankRewardsOrPushRisk(bool push)
    {
        if (push)
        {
            State.RiskStacks++;
            State.PendingXpReward += 30 * State.RiskStacks;
            State.BeatIndex = Mathf.Max(0, State.BeatIndex - 1);
            State.LastLine = $"[{State.ActiveCodename}] Risk pushed (x{State.RiskStacks})! Dilemma queued (+{30 * State.RiskStacks} pending XP).";
            StateChanged?.Invoke();
            return;
        }

        int payout = State.PendingXpReward;
        CharacterSheetManager.Instance?.AwardXp(payout);
        SaveManager.Instance?.SaveProgress(0f);
        WorldBlackboard.Instance?.Announce($"[{State.ActiveCodename}] Sortie banked +{payout} XP (Sync {State.SyncCount}, Risk x{State.RiskStacks}).");

        State.IsActive = false;
        State.PendingXpReward = 0;
        State.LastLine = $"Banked +{payout} XP. Ready for next launch.";
        StateChanged?.Invoke();
    }

    private void CheckEvolutionThreshold()
    {
        if (State.EvolutionProgress < 1.0f) return;
        State.EvolutionProgress = 1.0f;
        EvolutionThresholdCrossed?.Invoke();
        GmBrain.Instance?.ExecuteCommand(new TriggerMoodCueCommand(
            NextId("evo"), NextId("evo"), _tick, "Sortie evolution threshold", "pulse_amber", 0.72f));
    }

    private string NextId(string prefix)
    {
        _tick++;
        return $"sortie:{prefix}:{_tick}";
    }
}
