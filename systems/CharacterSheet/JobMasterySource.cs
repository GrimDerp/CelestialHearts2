using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CelestialHearts2.Systems.CharacterSheet;

public sealed class JobProgressRecord
{
    public string JobId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int Rank { get; set; } = 1;
    public int Jp { get; set; }
    public int TotalJp { get; set; }
}

public sealed class LearnedTalentEntry
{
    public string TalentId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string SourceJobId { get; set; } = string.Empty;
    public string FluxTag { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<StatModifier> StatMods { get; set; } = new();
}

/// <summary>
/// Dual-track Job Rank 1–20 mastery, cross-job passive catalog, and Perk Point ledger
/// implementing IModifierSource. Loads res://data/jobs_and_talents.json via Godot.FileAccess.
/// </summary>
public sealed class JobMasterySource : IModifierSource
{
    public const string DefaultJobsPath = "res://data/jobs_and_talents.json";
    private const int MaxCrossJobSlots = 4;

    public string SourceId => "job_mastery_source";

    private sealed class JobsCatalogDto
    {
        [JsonPropertyName("max_level")] public int MaxLevel { get; set; } = ProgressionCalculator.MaxLevel;
        [JsonPropertyName("max_job_rank")] public int MaxJobRank { get; set; } = ProgressionCalculator.MaxJobRank;
        [JsonPropertyName("jobs")] public List<JobDefDto> Jobs { get; set; } = new();
    }

    public sealed class RankBonusDto
    {
        [JsonPropertyName("stat")] public string Stat { get; set; } = string.Empty;
        [JsonPropertyName("op")] public string Op { get; set; } = "Flat";
        [JsonPropertyName("per_rank")] public float PerRank { get; set; }
    }

    public sealed class StatModDto
    {
        [JsonPropertyName("stat")] public string Stat { get; set; } = string.Empty;
        [JsonPropertyName("op")] public string Op { get; set; } = "Flat";
        [JsonPropertyName("value")] public float Value { get; set; }
    }

    public sealed class MilestoneDto
    {
        [JsonPropertyName("rank")] public int Rank { get; set; }
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
        [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
        [JsonPropertyName("type")] public string Type { get; set; } = "talent";
        [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
        [JsonPropertyName("tag")] public string Tag { get; set; } = string.Empty;
        [JsonPropertyName("stat_mods")] public List<StatModDto> StatMods { get; set; } = new();
    }

    public sealed class JobDefDto
    {
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("role")] public string Role { get; set; } = string.Empty;
        [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
        [JsonPropertyName("primary_stat")] public string PrimaryStat { get; set; } = string.Empty;
        [JsonPropertyName("rank_bonuses")] public List<RankBonusDto> RankBonuses { get; set; } = new();
        [JsonPropertyName("milestones")] public List<MilestoneDto> Milestones { get; set; } = new();
    }

    private readonly Dictionary<string, JobDefDto> _jobs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, JobProgressRecord> _progress = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LearnedTalentEntry> _learnedCatalog = new(StringComparer.Ordinal);
    private readonly List<string> _equippedCrossJobTalentIds = new() { "", "", "", "" };

    private readonly List<string> _cachedTags = new();
    private readonly List<StatModifier> _cachedModifiers = new();
    private readonly List<string> _cachedAbilityIds = new();

    public string ActiveJobId { get; private set; } = "aether_blade";
    public int UnspentPerkPoints { get; private set; } = 1;
    public IReadOnlyDictionary<string, JobDefDto> Jobs => _jobs;
    public IReadOnlyDictionary<string, LearnedTalentEntry> LearnedCatalog => _learnedCatalog;
    public IReadOnlyList<string> EquippedCrossJobTalentIds => _equippedCrossJobTalentIds;

    public int ActiveJobRank => GetRank(ActiveJobId);
    public int ActiveJobJp => GetJp(ActiveJobId);
    public int ActiveCrossJobSlots => ProgressionCalculator.CrossJobSlotsForRank(ActiveJobRank);

    public JobMasterySource(string path = DefaultJobsPath)
    {
        LoadCatalog(path);
        foreach (var (id, def) in _jobs)
        {
            _progress[id] = new JobProgressRecord
            {
                JobId = id,
                DisplayName = string.IsNullOrWhiteSpace(def.Name) ? id : def.Name,
                Rank = 1,
                Jp = 0,
                TotalJp = 0
            };

            // Seed each job's Rank 1 signature talent into the cross-job catalog so players can inspect & slot immediately.
            foreach (var ms in def.Milestones)
            {
                if (ms.Rank <= 1 && ms.Type == "talent")
                    RecordCatalogTalent(BuildEntryFromMilestone(id, ms));
            }
        }

        if (!_jobs.ContainsKey(ActiveJobId) && _jobs.Count > 0)
        {
            foreach (var id in _jobs.Keys)
            {
                ActiveJobId = id;
                break;
            }
        }

        RebuildCache();
    }

    private void LoadCatalog(string path)
    {
        if (!Godot.FileAccess.FileExists(path))
        {
            GD.PushWarning($"[JobMasterySource] Missing catalog at '{path}'.");
            return;
        }

        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (file == null)
            return;

        try
        {
            string json = file.GetAsText();
            var catalog = JsonSerializer.Deserialize<JobsCatalogDto>(json);
            if (catalog?.Jobs == null)
                return;

            foreach (var job in catalog.Jobs)
            {
                if (!string.IsNullOrWhiteSpace(job.Id))
                    _jobs[job.Id] = job;
            }
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[JobMasterySource] Failed parsing '{path}': {ex.Message}");
        }
    }

    private static LearnedTalentEntry BuildEntryFromMilestone(string jobId, MilestoneDto ms)
    {
        var mods = new List<StatModifier>();
        if (ms.StatMods != null)
        {
            foreach (var sm in ms.StatMods)
            {
                if (Enum.TryParse<ModOp>(sm.Op, true, out var op))
                    mods.Add(new StatModifier(sm.Stat, op, sm.Value));
            }
        }

        return new LearnedTalentEntry
        {
            TalentId = ms.Id,
            Title = ms.Title,
            SourceJobId = jobId,
            FluxTag = ms.Tag,
            Description = ms.Description,
            StatMods = mods
        };
    }

    public JobProgressRecord GetOrCreateJob(string jobId, string displayName = "")
    {
        string key = string.IsNullOrWhiteSpace(jobId) ? ActiveJobId : jobId;
        if (!_progress.TryGetValue(key, out var rec))
        {
            string resolvedName = !string.IsNullOrWhiteSpace(displayName)
                ? displayName
                : (_jobs.TryGetValue(key, out var def) && !string.IsNullOrWhiteSpace(def.Name) ? def.Name : key);
            rec = new JobProgressRecord { JobId = key, DisplayName = resolvedName, Rank = 1, Jp = 0, TotalJp = 0 };
            _progress[key] = rec;
        }
        return rec;
    }

    public int GetUnlockedCrossJobSlotCount() =>
        Math.Clamp(ProgressionCalculator.CrossJobSlotsForRank(ActiveJobRank), 0, MaxCrossJobSlots);

    public void RecordCatalogTalent(LearnedTalentEntry entry)
    {
        if (entry == null || string.IsNullOrWhiteSpace(entry.TalentId))
            return;
        _learnedCatalog[entry.TalentId] = entry;
    }

    public bool TryEquipCrossJobTalent(int slotIndex, string talentId)
    {
        if (slotIndex < 0 || slotIndex >= GetUnlockedCrossJobSlotCount())
            return false;
        if (string.IsNullOrWhiteSpace(talentId) || !_learnedCatalog.ContainsKey(talentId))
            return false;

        while (_equippedCrossJobTalentIds.Count < MaxCrossJobSlots)
            _equippedCrossJobTalentIds.Add(string.Empty);

        // Prevent duplicate slotting across two slots.
        for (int i = 0; i < _equippedCrossJobTalentIds.Count; i++)
        {
            if (i != slotIndex && string.Equals(_equippedCrossJobTalentIds[i], talentId, StringComparison.Ordinal))
                _equippedCrossJobTalentIds[i] = string.Empty;
        }

        _equippedCrossJobTalentIds[slotIndex] = talentId;
        RebuildCache();
        return true;
    }

    public void ClearCrossJobSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _equippedCrossJobTalentIds.Count)
            return;
        _equippedCrossJobTalentIds[slotIndex] = string.Empty;
        RebuildCache();
    }

    public IEnumerable<LearnedTalentEntry> GetAvailableCrossJobPassives()
    {
        foreach (var entry in _learnedCatalog.Values)
        {
            if (string.Equals(entry.SourceJobId, ActiveJobId, StringComparison.Ordinal))
                continue;
            yield return entry;
        }
    }

    public bool SetActiveJob(string jobId)
    {
        if (string.IsNullOrWhiteSpace(jobId) || !_jobs.ContainsKey(jobId))
            return false;

        ActiveJobId = jobId;
        GetOrCreateJob(jobId);
        RebuildCache();
        return true;
    }

    public int GetRank(string jobId) =>
        _progress.TryGetValue(jobId ?? string.Empty, out var s) ? s.Rank : 1;

    public int GetJp(string jobId) =>
        _progress.TryGetValue(jobId ?? string.Empty, out var s) ? s.Jp : 0;

    public void AddPerkPoints(int amount)
    {
        if (amount <= 0) return;
        UnspentPerkPoints += amount;
    }

    public bool TrySpendPerkPoint(int cost = 1)
    {
        if (cost <= 0) return true;
        if (UnspentPerkPoints < cost) return false;
        UnspentPerkPoints -= cost;
        return true;
    }

    /// <summary>Awards JP to the active job and returns how many ranks were gained.</summary>
    public int AwardJobJp(int amount, out int newRank)
    {
        newRank = ActiveJobRank;
        if (amount <= 0 || string.IsNullOrEmpty(ActiveJobId))
            return 0;

        var state = GetOrCreateJob(ActiveJobId);
        if (state.Rank >= ProgressionCalculator.MaxJobRank)
        {
            newRank = state.Rank;
            return 0;
        }

        state.Jp += amount;
        state.TotalJp += amount;
        int ranksGained = 0;
        while (state.Rank < ProgressionCalculator.MaxJobRank)
        {
            int needed = ProgressionCalculator.JpRequiredForRank(state.Rank);
            if (state.Jp < needed)
                break;

            state.Jp -= needed;
            state.Rank++;
            ranksGained++;

            if (_jobs.TryGetValue(ActiveJobId, out var def))
            {
                foreach (var ms in def.Milestones)
                {
                    if (ms.Rank == state.Rank && !string.IsNullOrEmpty(ms.Id))
                        RecordCatalogTalent(BuildEntryFromMilestone(ActiveJobId, ms));
                }
            }
        }

        newRank = state.Rank;
        if (ranksGained > 0)
            RebuildCache();
        return ranksGained;
    }

    /// <summary>Rebuilds cached tags, stat modifiers, and granted ability IDs from active job + equipped cross-job passives.</summary>
    public void RebuildCache()
    {
        _cachedTags.Clear();
        _cachedModifiers.Clear();
        _cachedAbilityIds.Clear();

        if (_jobs.TryGetValue(ActiveJobId, out var job))
        {
            int rank = ActiveJobRank;
            _cachedTags.Add($"job:{job.Id}");

            foreach (var rb in job.RankBonuses)
            {
                if (Enum.TryParse<ModOp>(rb.Op, true, out var op))
                    _cachedModifiers.Add(new StatModifier(rb.Stat, op, rb.PerRank * (rank - 1)));
            }

            foreach (var ms in job.Milestones)
            {
                if (rank < ms.Rank) continue;
                if (!string.IsNullOrEmpty(ms.Tag))
                    _cachedTags.Add(ms.Tag);
                if (ms.Type == "talent" && !string.IsNullOrEmpty(ms.Id))
                    _cachedAbilityIds.Add(ms.Id);
                if (ms.StatMods != null)
                {
                    foreach (var sm in ms.StatMods)
                    {
                        if (Enum.TryParse<ModOp>(sm.Op, true, out var op))
                            _cachedModifiers.Add(new StatModifier(sm.Stat, op, sm.Value));
                    }
                }
            }
        }

        int unlockedSlots = GetUnlockedCrossJobSlotCount();
        for (int i = 0; i < unlockedSlots && i < _equippedCrossJobTalentIds.Count; i++)
        {
            string tid = _equippedCrossJobTalentIds[i];
            if (string.IsNullOrEmpty(tid) || !_learnedCatalog.TryGetValue(tid, out var entry))
                continue;

            if (!string.IsNullOrEmpty(entry.FluxTag))
                _cachedTags.Add(entry.FluxTag);
            if (!string.IsNullOrEmpty(entry.TalentId))
                _cachedAbilityIds.Add(entry.TalentId);
            if (entry.StatMods != null)
                _cachedModifiers.AddRange(entry.StatMods);
        }
    }

    public IEnumerable<string> GrantedTags => _cachedTags;
    public IEnumerable<StatModifier> GetModifiers(TagContext context) => _cachedModifiers;
    public IEnumerable<string> GetGrantedAbilityIds(TagContext context) => _cachedAbilityIds;
}
