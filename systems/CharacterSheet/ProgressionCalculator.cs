using System;

namespace CelestialHearts2.Systems.CharacterSheet;

/// <summary>
/// Input snapshot from a completed encounter for dual-track Level 100 / Job Rank 20 rewards.
/// Pure C#: zero Godot types.
/// </summary>
public readonly record struct CombatRewardInput(
    bool Victory,
    int BrokenLimbCount,
    int ReactionTriggers,
    int TurnCount,
    int BaseXp = 60,
    int BaseJobJp = 35
);

/// <summary>
/// Calculated reward totals ready to apply to CharacterSheetManager and JobMasterySource.
/// </summary>
public readonly record struct CombatRewardOutput(
    int XpGained,
    int JobJpGained,
    int PerkPointsGained
);

/// <summary>
/// Pure math for Level 1–100 XP curves, Job Rank 1–20 JP curves, and tactical combat reward scaling.
/// </summary>
public static class ProgressionCalculator
{
    public const int MaxLevel = 100;
    public const int MaxJobRank = 20;

    /// <summary>Smooth quadratic XP curve: Level 1 -> 100, Level 50 -> 5,200, Level 99 -> 14,900.</summary>
    public static int XpRequiredForLevel(int level)
    {
        int clamped = Math.Clamp(level, 1, MaxLevel);
        if (clamped >= MaxLevel) return int.MaxValue;
        return 100 + ((clamped - 1) * 80) + (((clamped - 1) * (clamped - 1)) / 2) * 3;
    }

    /// <summary>Job Rank JP curve: Rank 1 -> 50, Rank 10 -> 410, Rank 19 -> 950.</summary>
    public static int JpRequiredForRank(int rank)
    {
        int clamped = Math.Clamp(rank, 1, MaxJobRank);
        if (clamped >= MaxJobRank) return int.MaxValue;
        return 50 + ((clamped - 1) * 35) + (((clamped - 1) * (clamped - 1)) / 2) * 1;
    }

    /// <summary>Cumulative JP required from Rank 1 to reach the given job rank.</summary>
    public static int TotalJpForJobRank(int rank)
    {
        int clamped = Math.Clamp(rank, 1, MaxJobRank);
        int total = 0;
        for (int r = 1; r < clamped; r++)
            total += JpRequiredForRank(r);
        return total;
    }

    /// <summary>Alias matching Aero-Cyber combat bridge naming.</summary>
    public static CombatRewardOutput ComputeCombatRewards(in CombatRewardInput input) =>
        CalculateCombatRewards(input);

    /// <summary>
    /// Computes tactical XP and Job JP bonuses for broken limbs, elemental reactions, and fast clears.
    /// Defeats still award a small consolation JP amount for experimentation.
    /// </summary>
    public static CombatRewardOutput CalculateCombatRewards(in CombatRewardInput input)
    {
        int limbs = Math.Max(0, input.BrokenLimbCount);
        int reactions = Math.Max(0, input.ReactionTriggers);
        int turns = Math.Max(1, input.TurnCount);

        if (!input.Victory)
        {
            return new CombatRewardOutput(
                XpGained: Math.Max(0, (limbs * 5) + (reactions * 4)),
                JobJpGained: Math.Max(5, (limbs * 6) + (reactions * 5)),
                PerkPointsGained: 0);
        }

        int speedBonusXp = turns <= 4 ? 25 : (turns <= 8 ? 10 : 0);
        int xp = Math.Max(0, input.BaseXp + (limbs * 15) + (reactions * 12) + speedBonusXp);
        int jp = Math.Max(0, input.BaseJobJp + (limbs * 12) + (reactions * 10) + (turns <= 5 ? 10 : 0));

        return new CombatRewardOutput(
            XpGained: xp,
            JobJpGained: jp,
            PerkPointsGained: 0);
    }

    /// <summary>Grants 1 perk point per level gained, plus +1 bonus milestone point every 5th level.</summary>
    public static int PerkPointsForLevelUp(int newLevel) =>
        (newLevel > 0 && newLevel % 5 == 0) ? 2 : 1;

    /// <summary>Cross-job talent slots unlock at job ranks 5, 10, 15, and 20.</summary>
    public static int CrossJobSlotsForRank(int rank) =>
        Math.Clamp(rank / 5, 0, 4);
}
