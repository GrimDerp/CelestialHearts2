using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Ui.Theme;

namespace CelestialHearts2.UI.Progression;

public sealed class JobJsonDef
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("name")] public string DisplayName { get; set; } = string.Empty;
    [JsonPropertyName("role")] public string Archetype { get; set; } = string.Empty;
    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
    [JsonPropertyName("primary_stat")] public string PrimaryStat { get; set; } = string.Empty;
}

public sealed class JobCatalogRoot
{
    [JsonPropertyName("jobs")] public List<JobJsonDef> Jobs { get; set; } = new();
}

public partial class JobDeckPanel : Control
{
    public const string OverlayNodeName = "JobDeckOverlay";
    public const string ScenePath = "res://ui/progression/JobDeckPanel.tscn";

    [Export] public AeroCyberPanel HeaderFrame { get; set; }
    [Export] public Label ActiveJobTelemetryLabel { get; set; }
    [Export] public VBoxContainer JobRosterContainer { get; set; }
    [Export] public VBoxContainer CrossJobSlotsContainer { get; set; }
    [Export] public VBoxContainer AvailablePassivesContainer { get; set; }
    [Export] public AeroCyberPanel DetailPanel { get; set; }
    [Export] public Label DetailTitleLabel { get; set; }
    [Export] public Label DetailBodyLabel { get; set; }

    public event Action<string> OnActiveJobChanged;
    public event Action OnLoadoutRebuilt;

    private static readonly int[] SlotUnlockRanks = { 5, 10, 15, 20 };

    private JobMasterySource _jobMastery;
    private readonly List<JobJsonDef> _jobDefs = new();
    private int _selectedCrossSlotIndex;

    public static bool ToggleOverlay(SceneTree tree)
    {
        var scene = tree?.CurrentScene;
        if (scene == null)
            return false;

        var overlay = scene.GetNodeOrNull<CanvasLayer>(OverlayNodeName);
        if (overlay == null || !IsInstanceValid(overlay))
        {
            overlay = new CanvasLayer
            {
                Name = OverlayNodeName,
                Layer = 121,
                Visible = false
            };

            var packed = GD.Load<PackedScene>(ScenePath);
            if (packed != null)
            {
                var panel = packed.Instantiate<JobDeckPanel>();
                overlay.AddChild(panel);
                if (CharacterSheetManager.Instance != null)
                {
                    panel.BindJobMastery(CharacterSheetManager.Instance.JobMastery);
                    panel.OnLoadoutRebuilt += () => CharacterSheetManager.Instance?.Rebuild();
                }
            }
            scene.AddChild(overlay);
        }

        overlay.Visible = !overlay.Visible;
        if (overlay.Visible)
            overlay.GetNodeOrNull<JobDeckPanel>("JobDeckPanel")?.RefreshAll();
        return overlay.Visible;
    }

    public override void _Ready()
    {
        LoadJobDefinitions("res://data/jobs_and_talents.json");
        if (ActiveJobTelemetryLabel?.GetParent() is BoxContainer headerRow &&
            headerRow.GetNodeOrNull<Button>("BackButton") == null)
        {
            var backBtn = new Button { Name = "BackButton", Text = "← BACK [ESC]" };
            backBtn.Pressed += () =>
            {
                var overlay = GetTree()?.CurrentScene?.GetNodeOrNull<CanvasLayer>(OverlayNodeName);
                if (overlay != null) overlay.Visible = false;
                else Visible = false;
            };
            headerRow.AddChild(backBtn);
        }
        if (_jobMastery == null && CharacterSheetManager.Instance != null)
        {
            BindJobMastery(CharacterSheetManager.Instance.JobMastery);
            OnLoadoutRebuilt += () => CharacterSheetManager.Instance?.Rebuild();
        }
        if (CharacterSheetManager.Instance != null)
            CharacterSheetManager.Instance.Changed += RefreshAll;
        VisibilityChanged += OnVisibilityChanged;
    }

    public override void _ExitTree()
    {
        VisibilityChanged -= OnVisibilityChanged;
        if (CharacterSheetManager.Instance != null)
            CharacterSheetManager.Instance.Changed -= RefreshAll;
    }

    private void OnVisibilityChanged()
    {
        if (IsVisibleInTree())
            RefreshAll();
    }

    public void BindJobMastery(JobMasterySource jobMastery)
    {
        _jobMastery = jobMastery;
        _selectedCrossSlotIndex = 0;
        RefreshAll();
    }

    private void LoadJobDefinitions(string resPath)
    {
        if (!Godot.FileAccess.FileExists(resPath))
            return;

        using var file = Godot.FileAccess.Open(resPath, Godot.FileAccess.ModeFlags.Read);
        if (file == null)
        {
            GD.PushError($"[JobDeckPanel] Could not load {resPath}");
            return;
        }

        var root = JsonSerializer.Deserialize<JobCatalogRoot>(file.GetAsText());
        _jobDefs.Clear();
        if (root?.Jobs != null)
            _jobDefs.AddRange(root.Jobs);
    }

    public void RefreshAll()
    {
        if (_jobMastery == null) return;

        var activeRecord = _jobMastery.GetOrCreateJob(_jobMastery.ActiveJobId, _jobMastery.ActiveJobId);
        int nextRankJp = ProgressionCalculator.TotalJpForJobRank(Mathf.Min(ProgressionCalculator.MaxJobRank, activeRecord.Rank + 1));

        if (ActiveJobTelemetryLabel != null)
        {
            ActiveJobTelemetryLabel.Text =
                $"JOB.DECK // {activeRecord.DisplayName.ToUpperInvariant()}  |  RK {activeRecord.Rank:D2}/20  |  JP {activeRecord.TotalJp}/{nextRankJp}";
        }

        if (HeaderFrame != null) HeaderFrame.State = AeroPanelState.Normal;
        RebuildJobRoster();
        RebuildCrossJobSlots();
        RebuildAvailablePassivePool();
    }

    private void RebuildJobRoster()
    {
        ClearChildren(JobRosterContainer);
        if (JobRosterContainer == null) return;

        foreach (var def in _jobDefs)
        {
            var rec = _jobMastery.GetOrCreateJob(def.Id, def.DisplayName);
            bool isActive = def.Id == _jobMastery.ActiveJobId;

            var card = new AeroCyberPanel
            {
                ChamferSize = 10.0f,
                CustomMinimumSize = new Vector2(280.0f, 64.0f),
                State = isActive ? AeroPanelState.Preview : AeroPanelState.Normal
            };

            var btn = new Button
            {
                Flat = true,
                Alignment = HorizontalAlignment.Left,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ExpandFill,
                Text = isActive
                    ? $"▶ {def.DisplayName.ToUpperInvariant()}  [RK {rec.Rank:D2}]\n   {def.Archetype}  •  {def.PrimaryStat}"
                    : $"   {def.DisplayName.ToUpperInvariant()}  [RK {rec.Rank:D2}]\n   {def.Archetype}  •  {def.PrimaryStat}"
            };

            string capturedId = def.Id;
            btn.MouseEntered += () => ShowJobPreview(def, rec);
            btn.Pressed += () => SwitchToJob(capturedId);

            card.AddChild(btn);
            JobRosterContainer.AddChild(card);
        }
    }

    private void RebuildCrossJobSlots()
    {
        ClearChildren(CrossJobSlotsContainer);
        if (CrossJobSlotsContainer == null) return;
        int unlockedSlots = _jobMastery.GetUnlockedCrossJobSlotCount();

        for (int i = 0; i < SlotUnlockRanks.Length; i++)
        {
            int reqRank = SlotUnlockRanks[i];
            bool isUnlocked = i < unlockedSlots;

            string equippedId = (i < _jobMastery.EquippedCrossJobTalentIds.Count)
                ? _jobMastery.EquippedCrossJobTalentIds[i]
                : string.Empty;

            bool hasEquipped = isUnlocked && !string.IsNullOrEmpty(equippedId) &&
                               _jobMastery.LearnedCatalog.TryGetValue(equippedId, out _);

            var slotCard = new AeroCyberPanel
            {
                ChamferSize = 10.0f,
                CustomMinimumSize = new Vector2(310.0f, 58.0f),
                Modulate = isUnlocked ? Colors.White : new Color(0.55f, 0.65f, 0.75f, 0.55f),
                State = hasEquipped ? AeroPanelState.Preview : AeroPanelState.Normal
            };

            string labelText;
            if (!isUnlocked)
            {
                labelText = $"SLOT 0{i + 1} // LOCKED  [REQUIRES JOB RK {reqRank:D2}]";
            }
            else if (hasEquipped && _jobMastery.LearnedCatalog.TryGetValue(equippedId, out var entry))
            {
                labelText = $"SLOT 0{i + 1} // {entry.Title.ToUpperInvariant()}  ({entry.SourceJobId})\n   [CLICK TO SELECT  •  RIGHT-CLICK TO UNEQUIP]";
            }
            else
            {
                labelText = $"SLOT 0{i + 1} // [EMPTY FLUX SOCKET]\n   Select a learned cross-job passive on the right";
            }

            var btn = new Button
            {
                Flat = true,
                Disabled = !isUnlocked,
                Alignment = HorizontalAlignment.Left,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                Text = labelText
            };

            int slotIdx = i;
            btn.GuiInput += (InputEvent ev) =>
            {
                if (!isUnlocked) return;
                if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Right)
                {
                    _jobMastery.ClearCrossJobSlot(slotIdx);
                    OnLoadoutRebuilt?.Invoke();
                    RefreshAll();
                }
            };

            btn.Pressed += () =>
            {
                _selectedCrossSlotIndex = slotIdx;
                RefreshAll();
            };

            slotCard.AddChild(btn);
            CrossJobSlotsContainer.AddChild(slotCard);
        }
    }

    private void RebuildAvailablePassivePool()
    {
        ClearChildren(AvailablePassivesContainer);
        if (AvailablePassivesContainer == null) return;

        foreach (var entry in _jobMastery.GetAvailableCrossJobPassives())
        {
            var rowPanel = new AeroCyberPanel
            {
                ChamferSize = 8.0f,
                CustomMinimumSize = new Vector2(290.0f, 52.0f),
                State = AeroPanelState.Normal
            };

            var btn = new Button
            {
                Flat = true,
                Alignment = HorizontalAlignment.Left,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                Text = $"+ {entry.Title.ToUpperInvariant()}  [{entry.SourceJobId}]\n   #{entry.FluxTag}"
            };

            var capturedEntry = entry;
            btn.MouseEntered += () => ShowPassivePreview(capturedEntry);
            btn.Pressed += () =>
            {
                if (_jobMastery.TryEquipCrossJobTalent(_selectedCrossSlotIndex, capturedEntry.TalentId))
                {
                    OnLoadoutRebuilt?.Invoke();
                    RefreshAll();
                }
            };

            rowPanel.AddChild(btn);
            AvailablePassivesContainer.AddChild(rowPanel);
        }
    }

    private void SwitchToJob(string jobId)
    {
        if (_jobMastery.ActiveJobId == jobId) return;

        _jobMastery.SetActiveJob(jobId);

        int allowed = _jobMastery.GetUnlockedCrossJobSlotCount();
        for (int i = allowed; i < _jobMastery.EquippedCrossJobTalentIds.Count; i++)
            _jobMastery.ClearCrossJobSlot(i);

        _selectedCrossSlotIndex = 0;
        OnActiveJobChanged?.Invoke(jobId);
        OnLoadoutRebuilt?.Invoke();
        RefreshAll();
    }

    private void ShowJobPreview(JobJsonDef def, JobProgressRecord rec)
    {
        if (DetailTitleLabel == null || DetailBodyLabel == null) return;
        if (DetailPanel != null) DetailPanel.State = AeroPanelState.Normal;
        DetailTitleLabel.Text = $"{def.DisplayName.ToUpperInvariant()}  //  {def.Archetype}";
        DetailBodyLabel.Text =
            $"Rank: {rec.Rank} / 20  (Total JP: {rec.TotalJp})\n" +
            $"Primary Stat: {def.PrimaryStat}\n" +
            $"{def.Description}";
    }

    private void ShowPassivePreview(LearnedTalentEntry entry)
    {
        if (DetailTitleLabel == null || DetailBodyLabel == null) return;
        if (DetailPanel != null) DetailPanel.State = AeroPanelState.Preview;
        DetailTitleLabel.Text = $"{entry.Title.ToUpperInvariant()}  //  CROSS-JOB PASSIVE";
        DetailBodyLabel.Text =
            $"Origin Job: {entry.SourceJobId}  |  Flux Tag: #{entry.FluxTag}\n" +
            $"{entry.Description}";
    }

    private static void ClearChildren(Node container)
    {
        if (container == null) return;
        foreach (Node child in container.GetChildren())
            child.QueueFree();
    }
}
