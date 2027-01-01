using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.CharacterSheet;
using CelestialHearts2.Ui.Theme;

namespace CelestialHearts2.Ui.Progression;

/// <summary>
/// Live IModifierSource backed by unlocked nodes from data/progression_trees.json.
/// Registered directly with CharacterSheetManager.Instance so stat deltas and unlock tags
/// flow automatically into SheetMath.Evaluate(...), CharacterSheetPanel, and StarLight/WorldBlackboard.
/// </summary>
public sealed class ProgressionPerkSource : IModifierSource
{
    public string SourceId => "progression_perk_tree";

    private readonly HashSet<string> _grantedTags = new(StringComparer.Ordinal);
    private readonly List<StatModifier> _modifiers = new();

    public IEnumerable<string> GrantedTags => _grantedTags;
    public IEnumerable<StatModifier> GetModifiers(TagContext context) => _modifiers;
    public IEnumerable<string> GetGrantedAbilityIds(TagContext context) => Array.Empty<string>();

    public void AddPerk(string unlockTag, IEnumerable<StatModifier> mods)
    {
        if (!string.IsNullOrEmpty(unlockTag))
            _grantedTags.Add(unlockTag);
        if (mods != null)
            _modifiers.AddRange(mods);
    }

    public void Clear()
    {
        _grantedTags.Clear();
        _modifiers.Clear();
    }
}

/// <summary>
/// Contained FFX-style Aero-Cyber glass-pane perk tree with Cyberpunk 45-degree elbow
/// circuit connectors and 0.55s hold-to-unlock confirmation.
/// </summary>
public partial class ProgressionTreeController : AeroCyberPanel
{
    private const string DefaultTreePath = "res://data/progression_trees.json";
    public const string OverlayNodeName = "ProgressionTreeOverlay";

    /// <summary>
    /// Creates (if missing) and toggles the shared ProgressionTreeOverlay CanvasLayer
    /// on the current scene so [P], CharacterSheetPanel, and F9 GmDebugDeck stay in sync.
    /// </summary>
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
                Layer = 120,
                Visible = false
            };
            var center = new CenterContainer();
            center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            var treeView = new ProgressionTreeController
            {
                Name = "ProgressionTreeController"
            };
            center.AddChild(treeView);
            overlay.AddChild(center);
            scene.AddChild(overlay);
        }

        overlay.Visible = !overlay.Visible;
        if (overlay.Visible)
            overlay.GetNodeOrNull<ProgressionTreeController>("CenterContainer/ProgressionTreeController")?.RefreshNodeVisuals();
        return overlay.Visible;
    }
    private const float HoldDurationSeconds = 0.55f;

    private sealed class TreeData
    {
        [JsonPropertyName("tree_id")] public string TreeId { get; set; } = "";
        [JsonPropertyName("title")] public string Title { get; set; } = "PROGRESSION GRID";
        [JsonPropertyName("nodes")] public List<NodeDef> Nodes { get; set; } = new();
    }

    private sealed class NodeDef
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("label")] public string Label { get; set; } = "";
        [JsonPropertyName("description")] public string Description { get; set; } = "";
        [JsonPropertyName("col")] public int Col { get; set; }
        [JsonPropertyName("row")] public int Row { get; set; }
        [JsonPropertyName("prereqs")] public List<string> Prereqs { get; set; } = new();
        [JsonPropertyName("unlock_tag")] public string UnlockTag { get; set; } = "";
        [JsonPropertyName("stat_mods")] public List<ModDef> StatMods { get; set; } = new();
    }

    private sealed class ModDef
    {
        [JsonPropertyName("stat")] public string Stat { get; set; } = "";
        [JsonPropertyName("op")] public string Op { get; set; } = "Flat";
        [JsonPropertyName("value")] public float Value { get; set; }
    }

    private readonly ProgressionPerkSource _perkSource = new();
    private readonly HashSet<string> _unlockedIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Button> _buttons = new(StringComparer.Ordinal);
    private readonly Dictionary<string, NodeDef> _defs = new(StringComparer.Ordinal);

    private TreeData _tree = new();
    private Control _canvas;
    private Label _detailLabel;
    private ProgressBar _holdBar;
    private string _holdingId;
    private float _holdElapsed;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(620f, 360f);
        ChamferSize = 14f;
        LoadTree(DefaultTreePath);
        BuildUi();

        CharacterSheetManager.Instance?.RegisterModifierSource(_perkSource);
        if (CharacterSheetManager.Instance != null)
            CharacterSheetManager.Instance.Changed += RefreshNodeVisuals;
        VisibilityChanged += OnVisibilityChanged;
        base._Ready();
    }

    public override void _ExitTree()
    {
        VisibilityChanged -= OnVisibilityChanged;
        if (CharacterSheetManager.Instance != null)
        {
            CharacterSheetManager.Instance.Changed -= RefreshNodeVisuals;
            CharacterSheetManager.Instance.UnregisterModifierSource(_perkSource);
        }
    }

    private void OnVisibilityChanged()
    {
        if (IsVisibleInTree())
            RefreshNodeVisuals();
    }

    private void LoadTree(string path)
    {
        if (!FileAccess.FileExists(path))
            return;

        string json = FileAccess.GetFileAsString(path);
        var parsed = JsonSerializer.Deserialize<TreeData>(json);
        if (parsed == null) return;

        _tree = parsed;
        _defs.Clear();
        foreach (var n in _tree.Nodes)
            _defs[n.Id] = n;
    }

    private void BuildUi()
    {
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 16);
        margin.AddThemeConstantOverride("margin_right", 16);
        margin.AddThemeConstantOverride("margin_top", 12);
        margin.AddThemeConstantOverride("margin_bottom", 12);
        AddChild(margin);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 8);
        margin.AddChild(vbox);

        var headerRow = new HBoxContainer();
        var title = new Label { Text = _tree.Title, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var backBtn = new Button { Text = "← BACK [ESC]" };
        backBtn.Pressed += () =>
        {
            var overlay = GetTree()?.CurrentScene?.GetNodeOrNull<CanvasLayer>(OverlayNodeName);
            if (overlay != null) overlay.Visible = false;
            else Visible = false;
        };
        headerRow.AddChild(title);
        headerRow.AddChild(backBtn);
        vbox.AddChild(headerRow);

        _canvas = new Control
        {
            Name = "CircuitCanvas",
            CustomMinimumSize = new Vector2(580f, 230f),
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        _canvas.Draw += OnDrawConnectors;
        vbox.AddChild(_canvas);

        foreach (var n in _tree.Nodes)
        {
            var btn = new Button
            {
                Text = n.Label,
                CustomMinimumSize = new Vector2(142f, 44f),
                Position = NodePos(n)
            };
            string id = n.Id;
            btn.ButtonDown += () => BeginHold(id);
            btn.ButtonUp += EndHold;
            btn.MouseEntered += () => _detailLabel.Text = $"{n.Label}: {n.Description}";
            _canvas.AddChild(btn);
            _buttons[id] = btn;
        }

        _holdBar = new ProgressBar
        {
            MinValue = 0.0,
            MaxValue = HoldDurationSeconds,
            Value = 0.0,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0f, 8f)
        };
        vbox.AddChild(_holdBar);

        _detailLabel = new Label { Text = "Hold any unlocked-path node for 0.55s to install perk." };
        vbox.AddChild(_detailLabel);

        RefreshNodeVisuals();
    }

    private static Vector2 NodePos(NodeDef n) => new(20f + n.Col * 195f, 16f + n.Row * 76f);

    private bool CanUnlock(NodeDef def)
    {
        if (_unlockedIds.Contains(def.Id)) return false;
        var sheet = CharacterSheetManager.Instance;
        if (sheet != null && sheet.JobMastery.UnspentPerkPoints <= 0) return false;
        foreach (var req in def.Prereqs)
            if (!_unlockedIds.Contains(req))
                return false;
        return true;
    }

    private void BeginHold(string id)
    {
        if (!_defs.TryGetValue(id, out var def) || !CanUnlock(def))
            return;

        _holdingId = id;
        _holdElapsed = 0f;
        SetState(AeroPanelState.Preview);
    }

    private void EndHold()
    {
        _holdingId = null;
        _holdElapsed = 0f;
        _holdBar.Value = 0f;
        SetState(AeroPanelState.Normal);
    }

    public override void _Process(double delta)
    {
        if (string.IsNullOrEmpty(_holdingId))
            return;

        _holdElapsed += (float)delta;
        _holdBar.Value = Mathf.Min(_holdElapsed, HoldDurationSeconds);

        if (_holdElapsed >= HoldDurationSeconds)
        {
            string completed = _holdingId;
            EndHold();
            UnlockNode(completed);
        }
    }

    private void UnlockNode(string id)
    {
        if (!_defs.TryGetValue(id, out var def) || !CanUnlock(def))
            return;

        var sheet = CharacterSheetManager.Instance;
        if (sheet != null && !sheet.JobMastery.TrySpendPerkPoint(1))
        {
            _detailLabel.Text = "No unspent Perk Points available.";
            return;
        }

        _unlockedIds.Add(id);

        var mods = new List<StatModifier>();
        foreach (var m in def.StatMods)
        {
            if (Enum.TryParse<ModOp>(m.Op, true, out var op))
                mods.Add(new StatModifier(m.Stat, op, m.Value));
        }

        _perkSource.AddPerk(def.UnlockTag, mods);
        if (sheet != null)
        {
            sheet.RegisterModifierSource(_perkSource);
            sheet.AddStoryTag(def.UnlockTag);
            sheet.Rebuild();
            sheet.LogProgressionSnapshot($"Unlock:{id}");
        }

        if (!string.IsNullOrEmpty(def.UnlockTag))
        {
            WorldBlackboard.Instance?.SetFlag($"perk:{id}", "unlocked");
            StarLight.Instance?.EmitAction(
                "perk_unlocked",
                nameof(ProgressionTreeController),
                new Dictionary<string, string>
                {
                    ["perk_id"] = id,
                    ["unlock_tag"] = def.UnlockTag
                });
        }

        int remaining = sheet?.JobMastery.UnspentPerkPoints ?? 0;
        _detailLabel.Text = $"UNLOCKED: {def.Label} ({def.UnlockTag}) | Perk Pts: {remaining}";
        RefreshNodeVisuals();
        _canvas.QueueRedraw();
    }

    public void RefreshNodeVisuals()
    {
        var sheet = CharacterSheetManager.Instance;
        if (_detailLabel != null && sheet != null)
        {
            var jm = sheet.JobMastery;
            _detailLabel.Text = $"LV {sheet.Level} | {jm.ActiveJobId} Rank {jm.ActiveJobRank}/{ProgressionCalculator.MaxJobRank} | Perk Pts: {jm.UnspentPerkPoints} — Hold node 0.55s to unlock";
        }
        foreach (var (id, btn) in _buttons)
        {
            var def = _defs[id];
            bool unlocked = _unlockedIds.Contains(id);
            bool available = CanUnlock(def);
            btn.Text = unlocked ? $"[ON] {def.Label}" : def.Label;
            btn.Disabled = !unlocked && !available;
        }
    }

    // Draws 45-degree elbow circuit connectors between prerequisite nodes.
    private void OnDrawConnectors()
    {
        foreach (var n in _tree.Nodes)
        {
            Vector2 end = NodePos(n) + new Vector2(0f, 22f);
            foreach (var reqId in n.Prereqs)
            {
                if (!_defs.TryGetValue(reqId, out var req)) continue;
                Vector2 start = NodePos(req) + new Vector2(142f, 22f);

                bool active = _unlockedIds.Contains(reqId) && _unlockedIds.Contains(n.Id);
                Color col = active
                    ? new Color(0.31f, 0.82f, 0.91f, 0.95f)
                    : new Color(0.35f, 0.50f, 0.65f, 0.45f);

                float dy = end.Y - start.Y;
                float elbowX = start.X + Mathf.Abs(dy);
                if (elbowX > end.X)
                {
                    Vector2 mid = (start + end) * 0.5f;
                    _canvas.DrawLine(start, mid, col, active ? 2.5f : 1.5f, true);
                    _canvas.DrawLine(mid, end, col, active ? 2.5f : 1.5f, true);
                }
                else
                {
                    Vector2 knee = new(elbowX, end.Y);
                    _canvas.DrawLine(start, knee, col, active ? 2.5f : 1.5f, true);
                    _canvas.DrawLine(knee, end, col, active ? 2.5f : 1.5f, true);
                }
            }
        }
    }
}
