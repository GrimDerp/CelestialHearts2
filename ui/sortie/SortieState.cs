namespace CelestialHearts2.Ui.Sortie;

/// <summary>
/// Lightweight state for the active 10-minute Sortie Loop (zero duplicate DTOs).
/// </summary>
public sealed class SortieState
{
    public const int MaxBeatIndex = 7;

    public bool IsActive { get; set; }
    public int BeatIndex { get; set; }
    public string ActiveCodename { get; set; } = "KEEL-0";
    public string GoalTagA { get; set; } = "survey";
    public string GoalTagB { get; set; } = "anomaly";
    public string QuirkStickerId { get; set; } = string.Empty;
    public int SyncCount { get; set; }
    public int RiskStacks { get; set; }
    public int PendingXpReward { get; set; }
    public float EvolutionProgress { get; set; }
    public string LastLine { get; set; } = "Pre-flight ready. Zero-token local loop standing by.";
}
