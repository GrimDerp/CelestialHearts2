using Godot;
using System.Collections.Generic;
using CelestialHearts.Combat;
using CelestialHearts2.Ui.Hud;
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
/// Unified Tactical Aero-Cyber Battle HUD wrapping CtbEncounterPrototype directly.
/// Includes contextual top help banner, Self &amp; Target UnitFrames with limb pips,
/// sandboxed 8-step CTB turn-order timeline, bottom-right party vitals + Risk gauge,
/// expanded Command Deck (ATTACK/SKILL/GUARD + ITEM/SWAP stubs), and Executing declutter fade.
/// </summary>
public partial class BattleHudController : CanvasLayer
{
    [Export] public NodePath BattleSystemPath { get; set; } = new();

    private CtbEncounterPrototype _battle;
    private Control _calloutLayer;
    private AeroCyberPanel _helpBanner;
    private Label _helpLabel;
    private UnitFrame _selfFrame;
    private UnitFrame _targetFrame;
    private HBoxContainer _targetLimbPips;
    private AeroCyberPanel _commandDock;
    private AeroCyberPanel _turnOrderPanel;
    private VBoxContainer _turnOrderList;
    private AeroCyberPanel _partyStrip;
    private VBoxContainer _partyList;
    private ProgressBar _riskBar;
    private Label _riskLabel;
    private Label _stateBadge;
    private Button _attackBtn;
    private Button _skillBtn;
    private Button _guardBtn;
    private readonly List<LimbCalloutCard> _cards = new();
    private int _hoveredZoneIdx = -1;
    private bool _hoveringGuard;
    private bool _useSkillForNextConfirm;
    private Tween _declutterTween;

    // Minimal diegetic rhythm-timing follow-up strip (stays visible during Executing declutter).
    private AeroCyberPanel _rhythmBar;
    private Control _rhythmTrack;
    private ColorRect _rhythmMarker;
    private Label _rhythmLabel;
    private Tween _rhythmFadeTween;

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
        _battle.RhythmPromptChanged += OnRhythmPromptChanged;
        SyncFromBattle();
    }

    private void UnbindBattleSystem()
    {
        if (_battle == null) return;
        _battle.OnEncounterStarted -= OnEncounterStarted;
        _battle.OnEncounterFinished -= OnEncounterFinished;
        _battle.OnBattleStateChanged -= SyncFromBattle;
        _battle.RhythmPromptChanged -= OnRhythmPromptChanged;
    }

    private void BuildUi()
    {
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

        // Top-center contextual help banner.
        _helpBanner = new AeroCyberPanel
        {
            Name = "HelpBanner",
            Visible = false,
            ChamferSize = 8f,
            CustomMinimumSize = new Vector2(420f, 34f)
        };
        _helpBanner.AnchorLeft = 0.5f;
        _helpBanner.AnchorRight = 0.5f;
        _helpBanner.OffsetLeft = -260f;
        _helpBanner.OffsetRight = 260f;
        _helpBanner.OffsetTop = 14f;
        _helpBanner.OffsetBottom = 48f;
        var helpMargin = new MarginContainer();
        helpMargin.AddThemeConstantOverride("margin_left", 14);
        helpMargin.AddThemeConstantOverride("margin_right", 14);
        _helpBanner.AddChild(helpMargin);
        _helpLabel = new Label
        {
            Text = "SELECT COMMAND",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _helpLabel.AddThemeFontSizeOverride("font_size", 11);
        helpMargin.AddChild(_helpLabel);
        AddChild(_helpBanner);

        // Top-left combat UnitFrames (Self + Target with limb silhouette pips).
        _selfFrame = new UnitFrame { Name = "CombatSelfUnitFrame", Position = new Vector2(18f, 18f), Visible = false };
        AddChild(_selfFrame);

        _targetFrame = new UnitFrame { Name = "CombatTargetUnitFrame", Position = new Vector2(288f, 18f), Visible = false };
        AddChild(_targetFrame);

        _targetLimbPips = new HBoxContainer { Name = "TargetLimbPips", Position = new Vector2(292f, 90f), Visible = false };
        _targetLimbPips.AddThemeConstantOverride("separation", 4);
        AddChild(_targetLimbPips);

        // Bottom-left Command Dock.
        _commandDock = new AeroCyberPanel
        {
            Name = "CommandDock",
            Visible = false,
            ChamferSize = 12f,
            CustomMinimumSize = new Vector2(220f, 200f)
        };
        _commandDock.AnchorTop = 1f;
        _commandDock.AnchorBottom = 1f;
        _commandDock.OffsetLeft = 24f;
        _commandDock.OffsetRight = 244f;
        _commandDock.OffsetTop = -234f;
        _commandDock.OffsetBottom = -26f;
        AddChild(_commandDock);

        var cmdMargin = new MarginContainer();
        cmdMargin.AddThemeConstantOverride("margin_left", 12);
        cmdMargin.AddThemeConstantOverride("margin_right", 12);
        cmdMargin.AddThemeConstantOverride("margin_top", 10);
        cmdMargin.AddThemeConstantOverride("margin_bottom", 10);
        _commandDock.AddChild(cmdMargin);

        var cmdBox = new VBoxContainer();
        cmdBox.AddThemeConstantOverride("separation", 5);
        cmdMargin.AddChild(cmdBox);

        _stateBadge = new Label { Text = "COMMAND SELECT" };
        _stateBadge.AddThemeFontSizeOverride("font_size", 11);
        cmdBox.AddChild(_stateBadge);

        _attackBtn = new Button { Text = "ATTACK" };
        _attackBtn.Pressed += OnAttackPressed;
        cmdBox.AddChild(_attackBtn);

        _skillBtn = new Button { Text = "SKILL [Q/E]" };
        _skillBtn.Pressed += () =>
        {
            if (_battle == null || !_battle.IsPlayerTurnActive) return;
            _battle.SelectSkill(_battle.SelectedSkillIndex + 1);
            _useSkillForNextConfirm = true;
            CurrentState = BattleHudState.LimbSelect;
            SyncFromBattle();
        };
        cmdBox.AddChild(_skillBtn);

        _guardBtn = new Button { Text = "GUARD [R]" };
        _guardBtn.MouseEntered += () => { _hoveringGuard = true; RebuildTurnOrderPreview(); UpdateHelpBanner(); };
        _guardBtn.MouseExited += () => { _hoveringGuard = false; RebuildTurnOrderPreview(); UpdateHelpBanner(); };
        _guardBtn.Pressed += () =>
        {
            _hoveringGuard = false;
            _battle?.ExecutePlayerGuard();
        };
        cmdBox.AddChild(_guardBtn);

        var itemBtn = new Button { Text = "ITEM [STUB]" };
        itemBtn.Pressed += () => _battle?.UseItemStub();
        cmdBox.AddChild(itemBtn);

        var swapBtn = new Button { Text = "SWAP [STUB]" };
        swapBtn.Pressed += () => _battle?.RotateBenchStub();
        cmdBox.AddChild(swapBtn);

        // Right-edge 8-step sandboxed CTB Turn-Order Timeline.
        _turnOrderPanel = new AeroCyberPanel
        {
            Name = "TurnOrderStack",
            Visible = false,
            ChamferSize = 10f,
            CustomMinimumSize = new Vector2(236f, 210f)
        };
        _turnOrderPanel.AnchorLeft = 1f;
        _turnOrderPanel.AnchorRight = 1f;
        _turnOrderPanel.OffsetLeft = -256f;
        _turnOrderPanel.OffsetRight = -20f;
        _turnOrderPanel.OffsetTop = 20f;
        _turnOrderPanel.OffsetBottom = 232f;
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

        // Bottom-right Party Vitals & Risk/Momentum Strip.
        _partyStrip = new AeroCyberPanel
        {
            Name = "PartyVitalsStrip",
            Visible = false,
            ChamferSize = 10f,
            CustomMinimumSize = new Vector2(256f, 130f)
        };
        _partyStrip.AnchorLeft = 1f;
        _partyStrip.AnchorRight = 1f;
        _partyStrip.AnchorTop = 1f;
        _partyStrip.AnchorBottom = 1f;
        _partyStrip.OffsetLeft = -276f;
        _partyStrip.OffsetRight = -20f;
        _partyStrip.OffsetTop = -156f;
        _partyStrip.OffsetBottom = -26f;
        AddChild(_partyStrip);

        var pMargin = new MarginContainer();
        pMargin.AddThemeConstantOverride("margin_left", 12);
        pMargin.AddThemeConstantOverride("margin_right", 12);
        pMargin.AddThemeConstantOverride("margin_top", 8);
        pMargin.AddThemeConstantOverride("margin_bottom", 8);
        _partyStrip.AddChild(pMargin);

        var pVbox = new VBoxContainer();
        pVbox.AddThemeConstantOverride("separation", 4);
        pMargin.AddChild(pVbox);

        _riskLabel = new Label { Text = "RISK 0% // STEADY" };
        _riskLabel.AddThemeFontSizeOverride("font_size", 11);
        pVbox.AddChild(_riskLabel);

        _riskBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 0, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 7) };
        pVbox.AddChild(_riskBar);

        _partyList = new VBoxContainer();
        _partyList.AddThemeConstantOverride("separation", 4);
        pVbox.AddChild(_partyList);

        // Centered diegetic rhythm timing bar near lower-center (independent of Executing declutter fade).
        _rhythmBar = new AeroCyberPanel
        {
            Name = "RhythmTimingBar",
            Visible = false,
            ChamferSize = 8f,
            CustomMinimumSize = new Vector2(320f, 38f)
        };
        _rhythmBar.AnchorLeft = 0.5f;
        _rhythmBar.AnchorRight = 0.5f;
        _rhythmBar.AnchorTop = 1f;
        _rhythmBar.AnchorBottom = 1f;
        _rhythmBar.OffsetLeft = -160f;
        _rhythmBar.OffsetRight = 160f;
        _rhythmBar.OffsetTop = -126f;
        _rhythmBar.OffsetBottom = -84f;

        var rMargin = new MarginContainer();
        rMargin.AddThemeConstantOverride("margin_left", 10);
        rMargin.AddThemeConstantOverride("margin_right", 10);
        rMargin.AddThemeConstantOverride("margin_top", 5);
        rMargin.AddThemeConstantOverride("margin_bottom", 5);
        _rhythmBar.AddChild(rMargin);

        var rVbox = new VBoxContainer();
        rVbox.AddThemeConstantOverride("separation", 3);
        rMargin.AddChild(rVbox);

        _rhythmLabel = new Label
        {
            Text = "TIMING [SPACE / J / ENTER]",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _rhythmLabel.AddThemeFontSizeOverride("font_size", 10);
        rVbox.AddChild(_rhythmLabel);

        _rhythmTrack = new Control
        {
            CustomMinimumSize = new Vector2(296f, 10f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        rVbox.AddChild(_rhythmTrack);

        var trackBg = new ColorRect
        {
            Color = new Color(0.06f, 0.10f, 0.18f, 0.85f),
            AnchorRight = 1f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _rhythmTrack.AddChild(trackBg);

        // GOOD zone (0.28 .. 0.72)
        var goodZone = new ColorRect
        {
            Color = new Color(0.22f, 0.95f, 1.0f, 0.28f),
            AnchorLeft = 0.28f,
            AnchorRight = 0.72f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _rhythmTrack.AddChild(goodZone);

        // PERFECT sweet spot (0.42 .. 0.58)
        var perfectZone = new ColorRect
        {
            Color = new Color(1.0f, 0.84f, 0.25f, 0.58f),
            AnchorLeft = 0.42f,
            AnchorRight = 0.58f,
            AnchorBottom = 1f,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _rhythmTrack.AddChild(perfectZone);

        _rhythmMarker = new ColorRect
        {
            Color = Colors.White,
            CustomMinimumSize = new Vector2(4f, 12f),
            Position = new Vector2(0f, -1f),
            Size = new Vector2(4f, 12f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _rhythmTrack.AddChild(_rhythmMarker);

        AddChild(_rhythmBar);
    }

    private void OnRhythmPromptChanged(string state)
    {
        if (_rhythmBar == null || !IsInstanceValid(_rhythmBar)) return;
        _rhythmFadeTween?.Kill();

        if (string.IsNullOrEmpty(state))
        {
            _rhythmBar.Visible = false;
            return;
        }

        if (state == "ACTIVE" || state == "PARRY")
        {
            _rhythmBar.Visible = true;
            _rhythmBar.Modulate = Colors.White;
            _rhythmBar.SetState(state == "PARRY" ? AeroPanelState.Alert : AeroPanelState.Normal);
            _rhythmLabel.Text = state == "PARRY" ? "PARRY [SPACE / J / ENTER]" : "TIMING [SPACE / J / ENTER]";
            _rhythmLabel.Modulate = Colors.White;
            UpdateRhythmMarker();
            return;
        }

        _rhythmBar.Visible = true;
        if (state == "PERFECT")
        {
            _rhythmBar.SetState(AeroPanelState.Preview);
            _rhythmLabel.Text = "PERFECT +25%";
            _rhythmLabel.Modulate = new Color("#FFD84D");
        }
        else if (state == "GOOD")
        {
            _rhythmBar.SetState(AeroPanelState.Normal);
            _rhythmLabel.Text = "GOOD +12%";
            _rhythmLabel.Modulate = new Color("#38F2FF");
        }
        else
        {
            _rhythmBar.SetState(AeroPanelState.Normal);
            _rhythmLabel.Text = "NORMAL";
            _rhythmLabel.Modulate = new Color("#8A9AB0");
        }

        _rhythmFadeTween = CreateTween();
        _rhythmFadeTween.TweenProperty(_rhythmBar, "modulate:a", 0.0f, 0.21f);
        _rhythmFadeTween.TweenCallback(Callable.From(() =>
        {
            if (_rhythmBar != null && IsInstanceValid(_rhythmBar))
                _rhythmBar.Visible = false;
        }));
    }

    private void UpdateRhythmMarker()
    {
        if (_battle == null || _rhythmMarker == null || _rhythmTrack == null) return;
        float trackW = Mathf.Max(1f, _rhythmTrack.Size.X > 1f ? _rhythmTrack.Size.X : 296f);
        float p = Mathf.Clamp(_battle.RhythmProgress, 0f, 1f);
        _rhythmMarker.Position = new Vector2(p * (trackW - _rhythmMarker.Size.X), -1f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_battle == null || !_battle.IsBattleVisible)
            return;

        if (@event is InputEventKey key && key.Pressed && !key.Echo)
        {
            if (CurrentState == BattleHudState.Executing &&
                (key.Keycode == Key.Space || key.Keycode == Key.J || key.Keycode == Key.Enter || key.Keycode == Key.KpEnter))
            {
                _battle.TryTriggerRhythmInput();
                return;
            }
            if (!_battle.IsPlayerTurnActive) return;

            if (key.Keycode == Key.Q)
            {
                _useSkillForNextConfirm = true;
                _battle.SelectSkill(_battle.SelectedSkillIndex - 1);
            }
            else if (key.Keycode == Key.E)
            {
                _useSkillForNextConfirm = true;
                _battle.SelectSkill(_battle.SelectedSkillIndex + 1);
            }
            else if (key.Keycode == Key.R)
                _battle.ExecutePlayerGuard();
        }
    }

    private void OnEncounterStarted()
    {
        _hoveredZoneIdx = -1;
        _hoveringGuard = false;
        _useSkillForNextConfirm = false;
        CurrentState = BattleHudState.CommandSelect;
        SyncFromBattle();
    }

    private void OnEncounterFinished(EncounterResult _)
    {
        _hoveredZoneIdx = -1;
        _hoveringGuard = false;
        _useSkillForNextConfirm = false;
        CurrentState = BattleHudState.Hidden;
        SyncFromBattle();
    }

    private void OnAttackPressed()
    {
        if (_battle == null || !_battle.IsPlayerTurnActive) return;

        if (CurrentState == BattleHudState.CommandSelect)
        {
            _useSkillForNextConfirm = false;
            CurrentState = BattleHudState.LimbSelect;
            SyncFromBattle();
        }
        else if (CurrentState == BattleHudState.LimbSelect)
        {
            CurrentState = BattleHudState.Executing;
            bool useSkill = _useSkillForNextConfirm;
            _useSkillForNextConfirm = false;
            _battle.TriggerPlayerAttack(useSkill);
            SyncFromBattle();
        }
    }

    private void SyncFromBattle()
    {
        bool visible = _battle != null && _battle.IsBattleVisible;
        _commandDock.Visible = visible;
        _turnOrderPanel.Visible = visible;
        _helpBanner.Visible = visible;
        _partyStrip.Visible = visible;
        _selfFrame.Visible = visible;
        _targetFrame.Visible = visible;
        _targetLimbPips.Visible = visible;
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

        float targetAlpha = CurrentState == BattleHudState.Executing ? 0.0f : 1.0f;
        _declutterTween?.Kill();
        _declutterTween = CreateTween();
        _declutterTween.SetParallel(true);
        _declutterTween.TweenProperty(_commandDock, "modulate:a", targetAlpha, 0.18f);
        _declutterTween.TweenProperty(_turnOrderPanel, "modulate:a", targetAlpha, 0.18f);
        _declutterTween.TweenProperty(_helpBanner, "modulate:a", targetAlpha, 0.18f);
        _declutterTween.TweenProperty(_partyStrip, "modulate:a", targetAlpha, 0.18f);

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
        _skillBtn.Disabled = !_battle.IsPlayerTurnActive;
        _skillBtn.Text = _battle.SelectedSkill != null ? $"SKILL: {_battle.SelectedSkill.Name}" : "SKILL [Q/E]";
        _guardBtn.Disabled = !_battle.IsPlayerTurnActive;

        RefreshUnitFrames();
        RefreshPartyStrip();
        UpdateHelpBanner();
        RebuildTurnOrderPreview();
    }

    private void RefreshUnitFrames()
    {
        var active = _battle.ActivePartyMember;
        string codename = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
        if (active != null)
        {
            var portrait = UnitFrame.ResolveCodenamePortrait(codename, isShip: false);
            _selfFrame.Bind(new UnitFrameData(active.Name, 1, active.Hp, active.MaxHp, 0, portrait, codename));
        }

        var zones = _battle.ActiveZones;
        int idx = _hoveredZoneIdx >= 0 ? _hoveredZoneIdx : _battle.SelectedZoneIndex;
        var hovered = zones.Count > 0 ? zones[((idx % zones.Count) + zones.Count) % zones.Count] : null;
        if (hovered != null)
        {
            var enemy = hovered.Owner;
            _targetFrame.Bind(new UnitFrameData(enemy.Name, 1, enemy.Hp, enemy.MaxHp, 2, null, hovered.Data.Label));
            _targetFrame.Visible = true;
            foreach (Node c in _targetLimbPips.GetChildren()) c.QueueFree();
            foreach (var ez in enemy.Zones)
            {
                _targetLimbPips.AddChild(new ColorRect
                {
                    CustomMinimumSize = new Vector2(18f, 6f),
                    Color = LimbCalloutCard.ConditionColor(ez),
                    TooltipText = ez.Data.Label
                });
            }
        }
        else
        {
            _targetFrame.Visible = false;
        }
    }

    private void RefreshPartyStrip()
    {
        _riskBar.Value = _battle.RiskMeter;
        _riskLabel.Text = $"RISK {(int)_battle.RiskMeter}% // {_battle.RiskTierLabel}";
        _partyStrip.SetState(_battle.RiskMeter >= 70f ? AeroPanelState.Alert : (_battle.RiskMeter >= 35f ? AeroPanelState.Preview : AeroPanelState.Normal));

        foreach (Node c in _partyList.GetChildren()) c.QueueFree();
        var active = _battle.ActivePartyMember;
        foreach (var member in _battle.PartyMembers)
        {
            string marker = member == active ? "▶ " : "  ";
            string guardTag = member.IsGuarding ? " [GRD]" : "";
            var lbl = new Label
            {
                Text = $"{marker}{member.Name}{guardTag}  HP {member.Hp}/{member.MaxHp}  MP {member.Mp}/{member.MaxMp}  OD {(int)member.Overdrive}%"
            };
            lbl.AddThemeFontSizeOverride("font_size", 10);
            _partyList.AddChild(lbl);
        }
    }

    private void UpdateHelpBanner()
    {
        if (_hoveringGuard)
        {
            _helpLabel.Text = "GUARD: 0.7x AV recovery, -20 Risk";
            return;
        }
        if (_battle.SelectedSkill != null && (_useSkillForNextConfirm || CurrentState == BattleHudState.LimbSelect))
        {
            var s = _battle.SelectedSkill;
            string desc = string.IsNullOrWhiteSpace(s.Description) ? $"PWR {(int)s.BasePower}" : s.Description;
            string mpTag = _useSkillForNextConfirm ? $"{s.MpCost} MP" : "0 MP (ATK)";
            _helpLabel.Text = $"{s.Name} [{mpTag} | {s.TargetShape.ToUpperInvariant()}] — {desc}";
            return;
        }
        var zones = _battle.ActiveZones;
        int idx = _hoveredZoneIdx >= 0 ? _hoveredZoneIdx : _battle.SelectedZoneIndex;
        var z = zones.Count > 0 ? zones[((idx % zones.Count) + zones.Count) % zones.Count] : null;
        if (z != null && !string.IsNullOrEmpty(z.Data.SpiritHint))
            _helpLabel.Text = z.Data.SpiritHint;
        else if (_battle.SelectedSkill != null)
        {
            var s = _battle.SelectedSkill;
            string desc = string.IsNullOrWhiteSpace(s.Description) ? $"PWR {(int)s.BasePower}" : s.Description;
            _helpLabel.Text = $"{s.Name} [{s.MpCost} MP] — {desc}";
        }
        else
            _helpLabel.Text = "SELECT TARGET ZONE";
    }

    public override void _Process(double delta)
    {
        if (_battle == null || !_battle.IsBattleVisible)
            return;
        if (_battle.RhythmWindowActive && !_battle.RhythmResolved)
            UpdateRhythmMarker();
        UpdateProjectedCallouts();
    }

    private void UpdateProjectedCallouts()
    {
        var cam = _battle.BattleCamera;
        var zones = _battle.ActiveZones;
        if (cam == null || !IsInstanceValid(cam)) return;

        while (_cards.Count < zones.Count)
        {
            var card = new LimbCalloutCard();
            card.Hovered += idx =>
            {
                _hoveredZoneIdx = idx;
                _battle.SelectZone(idx);
                RefreshUnitFrames();
                UpdateHelpBanner();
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

        var header = new Label { Text = "CTB TIMELINE (8-STEP)" };
        header.AddThemeFontSizeOverride("font_size", 11);
        _turnOrderList.AddChild(header);

        var zones = _battle.ActiveZones;
        int previewIdx = _hoveredZoneIdx >= 0 ? _hoveredZoneIdx : _battle.SelectedZoneIndex;
        CtbEncounterPrototype.ActiveZone hoveredZone = zones.Count > 0
            ? zones[((previewIdx % zones.Count) + zones.Count) % zones.Count]
            : null;

        var preview = _battle.PredictTurnOrderPreview(hoveredZone, _hoveringGuard, steps: 8);
        bool anyBreak = false;
        for (int i = 0; i < preview.Count; i++)
        {
            var entry = preview[i];
            if (entry.IsBreakPreview) anyBreak = true;
            string tag = entry.IsBreakPreview ? " [BREAK!]" : (entry.IsDelayed ? " [DELAY]" : "");
            var row = new Label { Text = $"{i + 1}. {entry.Actor.Name} ({entry.ProjectedAv:F1}){tag}" };
            row.AddThemeFontSizeOverride("font_size", 11);
            if (entry.IsBreakPreview)
                row.AddThemeColorOverride("font_color", new Color("#FF3B5C"));
            _turnOrderList.AddChild(row);
        }

        _turnOrderPanel.SetState(anyBreak ? AeroPanelState.Alert : (_hoveringGuard ? AeroPanelState.Preview : AeroPanelState.Normal));
    }
}
