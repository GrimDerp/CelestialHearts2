using Godot;
using System.Collections.Generic;
using CelestialHearts.Combat;
using CelestialHearts2.Ui.Theme;

namespace CelestialHearts2.Ui.Battle;

public enum BattleHudState
{
    Hidden,
    CommandSelect,
    LimbSelect,
    Executing
}

/// <summary>
/// Tactical Aero-Cyber Battle HUD wrapping CtbEncounterPrototype directly.
/// Implements CommandSelect -> LimbSelect -> Executing state machine using AeroCyberPanel
/// and projects real ActiveZone 3D positions via Camera3D.UnprojectPosition.
/// </summary>
public partial class BattleHudController : CanvasLayer
{
    [Export] public NodePath BattleSystemPath { get; set; } = new();

    private CtbEncounterPrototype _battle;
    private Control _calloutLayer;
    private AeroCyberPanel _commandDock;
    private AeroCyberPanel _turnOrderPanel;
    private VBoxContainer _turnOrderList;
    private Label _stateBadge;
    private Button _attackBtn;
    private readonly List<LimbCalloutCard> _cards = new();
    private int _hoveredZoneIdx = -1;

    public BattleHudState CurrentState { get; private set; } = BattleHudState.Hidden;

    public override void _Ready()
    {
        Layer = 40;
        BuildUi();

        if (!BattleSystemPath.IsEmpty)
            BindBattleSystem(GetNodeOrNull<CtbEncounterPrototype>(BattleSystemPath));
    }

    public override void _ExitTree()
    {
        UnbindBattleSystem();
    }

    public void BindBattleSystem(CtbEncounterPrototype battle)
    {
        UnbindBattleSystem();
        _battle = battle;
        if (_battle == null) return;

        _battle.OnEncounterStarted += OnEncounterStarted;
        _battle.OnEncounterFinished += OnEncounterFinished;
        _battle.OnBattleStateChanged += SyncFromBattle;
        SyncFromBattle();
    }

    private void UnbindBattleSystem()
    {
        if (_battle == null) return;
        _battle.OnEncounterStarted -= OnEncounterStarted;
        _battle.OnEncounterFinished -= OnEncounterFinished;
        _battle.OnBattleStateChanged -= SyncFromBattle;
    }

    private void BuildUi()
    {
        // One Viewport BackBufferCopy so overlapping frosted glass panels sample live scene/HUD cleanly.
        AddChild(new BackBufferCopy
        {
            Name = "GlassBackBuffer",
            CopyMode = BackBufferCopy.CopyModeEnum.Viewport
        });

        _calloutLayer = new Control
        {
            Name = "LimbCalloutLayer",
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _calloutLayer.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_calloutLayer);

        // Command Dock (bottom-left) — ATTACK active; SKILL/ITEM/GUARD locked placeholders.
        _commandDock = new AeroCyberPanel
        {
            Name = "CommandDock",
            Visible = false,
            ChamferSize = 12f,
            CustomMinimumSize = new Vector2(210f, 160f)
        };
        _commandDock.AnchorTop = 1f;
        _commandDock.AnchorBottom = 1f;
        _commandDock.OffsetLeft = 24f;
        _commandDock.OffsetRight = 234f;
        _commandDock.OffsetTop = -210f;
        _commandDock.OffsetBottom = -30f;
        AddChild(_commandDock);

        var cmdMargin = new MarginContainer();
        cmdMargin.AddThemeConstantOverride("margin_left", 12);
        cmdMargin.AddThemeConstantOverride("margin_right", 12);
        cmdMargin.AddThemeConstantOverride("margin_top", 10);
        cmdMargin.AddThemeConstantOverride("margin_bottom", 10);
        _commandDock.AddChild(cmdMargin);

        var cmdBox = new VBoxContainer();
        cmdBox.AddThemeConstantOverride("separation", 6);
        cmdMargin.AddChild(cmdBox);

        _stateBadge = new Label { Text = "COMMAND SELECT" };
        _stateBadge.AddThemeFontSizeOverride("font_size", 11);
        cmdBox.AddChild(_stateBadge);

        _attackBtn = new Button { Text = "ATTACK" };
        _attackBtn.Pressed += OnAttackPressed;
        cmdBox.AddChild(_attackBtn);

        cmdBox.AddChild(new Button { Text = "SKILL [LOCKED]", Disabled = true });
        cmdBox.AddChild(new Button { Text = "ITEM [LOCKED]", Disabled = true });
        cmdBox.AddChild(new Button { Text = "GUARD [LOCKED]", Disabled = true });

        // CTB Turn-Order Preview Stack (top-right).
        _turnOrderPanel = new AeroCyberPanel
        {
            Name = "TurnOrderStack",
            Visible = false,
            ChamferSize = 10f,
            CustomMinimumSize = new Vector2(220f, 150f)
        };
        _turnOrderPanel.AnchorLeft = 1f;
        _turnOrderPanel.AnchorRight = 1f;
        _turnOrderPanel.OffsetLeft = -244f;
        _turnOrderPanel.OffsetRight = -24f;
        _turnOrderPanel.OffsetTop = 24f;
        _turnOrderPanel.OffsetBottom = 190f;
        AddChild(_turnOrderPanel);

        var turnMargin = new MarginContainer();
        turnMargin.AddThemeConstantOverride("margin_left", 12);
        turnMargin.AddThemeConstantOverride("margin_right", 12);
        turnMargin.AddThemeConstantOverride("margin_top", 8);
        turnMargin.AddThemeConstantOverride("margin_bottom", 8);
        _turnOrderPanel.AddChild(turnMargin);

        _turnOrderList = new VBoxContainer();
        _turnOrderList.AddThemeConstantOverride("separation", 3);
        turnMargin.AddChild(_turnOrderList);
    }

    private void OnEncounterStarted()
    {
        _hoveredZoneIdx = -1;
        CurrentState = BattleHudState.CommandSelect;
        SyncFromBattle();
    }

    private void OnEncounterFinished(EncounterResult _)
    {
        _hoveredZoneIdx = -1;
        CurrentState = BattleHudState.Hidden;
        SyncFromBattle();
    }

    private void OnAttackPressed()
    {
        if (_battle == null || !_battle.IsPlayerTurnActive) return;

        if (CurrentState == BattleHudState.CommandSelect)
        {
            CurrentState = BattleHudState.LimbSelect;
            SyncFromBattle();
        }
        else if (CurrentState == BattleHudState.LimbSelect)
        {
            CurrentState = BattleHudState.Executing;
            _battle.TriggerPlayerAttack();
            SyncFromBattle();
        }
    }

    private void SyncFromBattle()
    {
        bool visible = _battle != null && _battle.IsBattleVisible;
        _commandDock.Visible = visible;
        _turnOrderPanel.Visible = visible;
        _calloutLayer.Visible = visible;

        if (!visible)
        {
            CurrentState = BattleHudState.Hidden;
            return;
        }

        if (!_battle.IsPlayerTurnActive)
            CurrentState = BattleHudState.Executing;
        else if (CurrentState == BattleHudState.Hidden || CurrentState == BattleHudState.Executing)
            CurrentState = BattleHudState.CommandSelect;

        _stateBadge.Text = CurrentState switch
        {
            BattleHudState.CommandSelect => "COMMAND SELECT",
            BattleHudState.LimbSelect => "SELECT LIMB -> ATTACK",
            _ => "EXECUTING..."
        };

        _commandDock.SetState(CurrentState == BattleHudState.LimbSelect
            ? AeroPanelState.Preview
            : AeroPanelState.Normal);

        _attackBtn.Disabled = !_battle.IsPlayerTurnActive;
        _attackBtn.Text = CurrentState == BattleHudState.LimbSelect ? "CONFIRM ATTACK" : "ATTACK";

        RebuildTurnOrderPreview();
        GD.Print($"[BattleHud] Bound {_battle.ActiveZones.Count} active zones, Visible={visible}, State={CurrentState}, Cam={_battle.BattleCamera?.Name ?? "null"}");
    }

    public override void _Process(double delta)
    {
        if (_battle == null || !_battle.IsBattleVisible)
            return;

        UpdateProjectedCallouts();
    }

    private void UpdateProjectedCallouts()
    {
        var cam = _battle.BattleCamera;
        var zones = _battle.ActiveZones;
        if (cam == null || !IsInstanceValid(cam))
            return;

        while (_cards.Count < zones.Count)
        {
            var card = new LimbCalloutCard();
            card.Hovered += idx =>
            {
                _hoveredZoneIdx = idx;
                _battle.SelectZone(idx);
                RebuildTurnOrderPreview();
            };
            card.Clicked += idx =>
            {
                _battle.SelectZone(idx);
                if (CurrentState == BattleHudState.CommandSelect)
                    CurrentState = BattleHudState.LimbSelect;
                else
                    _battle.TriggerPlayerAttack();
                SyncFromBattle();
            };
            _calloutLayer.AddChild(card);
            _cards.Add(card);
        }

        Vector2 vpSize = GetViewport().GetVisibleRect().Size;
        for (int i = 0; i < _cards.Count; i++)
        {
            var card = _cards[i];
            if (i >= zones.Count || CurrentState == BattleHudState.Executing)
            {
                card.Visible = false;
                continue;
            }

            var z = zones[i];
            if (z.Node == null || !IsInstanceValid(z.Node) || cam.IsPositionBehind(z.Node.GlobalPosition))
            {
                card.Visible = false;
                continue;
            }

            Vector2 screenPos = cam.UnprojectPosition(z.Node.GlobalPosition);
            Vector2 half = card.Size * 0.5f;
            float x = Mathf.Clamp(screenPos.X - half.X, 12f, Mathf.Max(12f, vpSize.X - card.Size.X - 12f));
            float y = Mathf.Clamp(screenPos.Y - half.Y - 28f, 12f, Mathf.Max(12f, vpSize.Y - card.Size.Y - 12f));
            card.Position = new Vector2(x, y);
            card.Visible = true;

            int hit = _battle.ComputeHitChance(z);
            int dmg = _battle.ComputePredictedDamage(z);
            bool highlighted = i == _hoveredZoneIdx || i == (_battle.SelectedZoneIndex % zones.Count);
            card.Bind(i, z, hit, dmg, highlighted);
        }
    }

    private void RebuildTurnOrderPreview()
    {
        foreach (Node child in _turnOrderList.GetChildren())
            child.QueueFree();

        var header = new Label { Text = "CTB TURN ORDER" };
        header.AddThemeFontSizeOverride("font_size", 11);
        _turnOrderList.AddChild(header);

        var zones = _battle.ActiveZones;
        int previewIdx = _hoveredZoneIdx >= 0 ? _hoveredZoneIdx : _battle.SelectedZoneIndex;
        CtbEncounterPrototype.ActiveZone hoveredZone = zones.Count > 0
            ? zones[((previewIdx % zones.Count) + zones.Count) % zones.Count]
            : null;
        bool lethalHover = hoveredZone != null && !hoveredZone.IsBroken &&
                           _battle.ComputePredictedDamage(hoveredZone) >= Mathf.Max(1, hoveredZone.CurrentZoneHp > 0 ? hoveredZone.CurrentZoneHp : hoveredZone.Data.ZoneHp);

        _turnOrderPanel.SetState(lethalHover ? AeroPanelState.Alert : AeroPanelState.Normal);

        var upcoming = _battle.GetPredictedTurnOrder(6);
        for (int i = 0; i < upcoming.Count; i++)
        {
            var actor = upcoming[i];
            string marker = lethalHover && hoveredZone.Owner == actor ? " [BREAK!]" : "";
            var row = new Label { Text = $"{i + 1}. {actor.Name}{marker}" };
            row.AddThemeFontSizeOverride("font_size", 11);
            _turnOrderList.AddChild(row);
        }
    }
}
