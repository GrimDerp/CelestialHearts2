using Godot;
using System;
using CelestialHearts.Combat;
using CelestialHearts2.Ui.Theme;

namespace CelestialHearts2.Ui.Battle;

/// <summary>
/// Floating Tactical Aero-Cyber callout card bound directly to a real CtbEncounterPrototype.ActiveZone.
/// Displays integrity bar, hit %, predicted damage, and break-tag preview.
/// Flips border to Alert (crimson) on lethal limb-break preview.
/// </summary>
public partial class LimbCalloutCard : AeroCyberPanel
{
    private Label _titleLabel;
    private ProgressBar _integrityBar;
    private Label _metricsLabel;
    private Label _breakLabel;

    public CtbEncounterPrototype.ActiveZone BoundZone { get; private set; }
    public int ZoneIndex { get; private set; }

    public event Action<int> Hovered;
    public event Action<int> Clicked;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(190f, 76f);
        ChamferSize = 10f;
        MouseFilter = MouseFilterEnum.Stop;

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 10);
        margin.AddThemeConstantOverride("margin_right", 10);
        margin.AddThemeConstantOverride("margin_top", 6);
        margin.AddThemeConstantOverride("margin_bottom", 6);
        AddChild(margin);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 3);
        margin.AddChild(vbox);

        _titleLabel = new Label();
        _titleLabel.AddThemeFontSizeOverride("font_size", 12);
        vbox.AddChild(_titleLabel);

        _integrityBar = new ProgressBar
        {
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0f, 6f)
        };
        vbox.AddChild(_integrityBar);

        _metricsLabel = new Label();
        _metricsLabel.AddThemeFontSizeOverride("font_size", 11);
        vbox.AddChild(_metricsLabel);

        _breakLabel = new Label();
        _breakLabel.AddThemeFontSizeOverride("font_size", 10);
        vbox.AddChild(_breakLabel);

        MouseEntered += () => Hovered?.Invoke(ZoneIndex);
        base._Ready();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
        {
            Clicked?.Invoke(ZoneIndex);
            AcceptEvent();
        }
    }

    /// <summary>Binds directly to the live ActiveZone record without copying into a duplicate DTO.</summary>
    public void Bind(
        int zoneIndex,
        CtbEncounterPrototype.ActiveZone zone,
        int hitChance,
        int predictedDmg,
        bool isSelectedOrHovered)
    {
        ZoneIndex = zoneIndex;
        BoundZone = zone;

        int maxHp = Mathf.Max(1, zone.Data.ZoneHp);
        int curHp = Mathf.Clamp(zone.CurrentZoneHp > 0 ? zone.CurrentZoneHp : maxHp, 0, maxHp);
        bool lethalBreak = !zone.IsBroken && predictedDmg >= curHp;

        _titleLabel.Text = $"{zone.Data.Label}  [{zone.Owner.Name}]";
        _integrityBar.MaxValue = maxHp;
        _integrityBar.Value = curHp;
        _metricsLabel.Text = $"HIT {hitChance}%  |  DMG {predictedDmg}  ({curHp}/{maxHp})";

        string breakTag = string.IsNullOrEmpty(zone.Data.OnBreakTag) ? "NONE" : zone.Data.OnBreakTag;
        _breakLabel.Text = lethalBreak ? $"BREAK! -> {breakTag}" : $"BREAK -> {breakTag}";

        if (lethalBreak)
            SetState(AeroPanelState.Alert);
        else if (isSelectedOrHovered)
            SetState(AeroPanelState.Preview);
        else
            SetState(AeroPanelState.Normal);
    }
}
