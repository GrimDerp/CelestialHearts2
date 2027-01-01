using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts.Combat;
using CelestialHearts2.Ui.Theme;

namespace CelestialHearts2.Ui.Battle;

/// <summary>
/// Floating Tactical Aero-Cyber callout card bound directly to a real CtbEncounterPrototype.ActiveZone.
/// Displays integrity bar, hit %, predicted damage, affinity badges, and break-tag preview.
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

    /// <summary>
    /// Shared condition color palette reused by UnitFrame limb silhouette pips:
    /// Cyan = healthy (&gt;=50%), Amber = damaged (&lt;50%), Dim Crimson = broken.
    /// </summary>
    public static Color ConditionColor(CtbEncounterPrototype.ActiveZone zone)
    {
        if (zone == null) return new Color(0.45f, 0.50f, 0.58f, 0.7f);
        if (zone.IsBroken) return new Color(0.75f, 0.18f, 0.28f, 0.75f);
        int maxHp = Mathf.Max(1, zone.Data.ZoneHp);
        int curHp = zone.CurrentZoneHp > 0 ? zone.CurrentZoneHp : maxHp;
        return curHp < maxHp * 0.5f
            ? new Color("#FFBE3B")
            : new Color("#38F2FF");
    }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(198f, 80f);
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
        int curHp = zone.IsBroken ? 0 : Mathf.Clamp(zone.CurrentZoneHp > 0 ? zone.CurrentZoneHp : maxHp, 0, maxHp);
        bool lethalBreak = !zone.IsBroken && predictedDmg >= curHp;

        _titleLabel.Text = $"{zone.Data.Label}  [{zone.Owner.Name}]";
        _integrityBar.MaxValue = maxHp;
        _integrityBar.Value = curHp;

        string badges = BuildAffinityBadges(zone);
        _metricsLabel.Text = $"HIT {hitChance}%  |  DMG {predictedDmg}  ({curHp}/{maxHp}){badges}";

        string breakTag = string.IsNullOrEmpty(zone.Data.OnBreakTag) ? "NONE" : zone.Data.OnBreakTag;
        if (zone.IsBroken)
        {
            _breakLabel.Text = $"[BROKEN: {breakTag}]";
            Modulate = new Color(0.82f, 0.72f, 0.76f, 0.85f);
            SetState(AeroPanelState.Alert);
        }
        else if (lethalBreak)
        {
            _breakLabel.Text = $"BREAK! -> {breakTag}";
            Modulate = Colors.White;
            SetState(AeroPanelState.Alert);
        }
        else
        {
            _breakLabel.Text = $"BREAK -> {breakTag}";
            Modulate = Colors.White;
            SetState(isSelectedOrHovered ? AeroPanelState.Preview : AeroPanelState.Normal);
        }
    }

    private static string BuildAffinityBadges(CtbEncounterPrototype.ActiveZone zone)
    {
        var list = new List<string>(3);
        void Check(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return;
            string u = raw.ToUpperInvariant();
            if (u.Contains("WEAK") && !list.Contains("WEAK")) list.Add("WEAK");
            else if (u.Contains("ARMOR") && !list.Contains("ARMOR")) list.Add("ARMOR");
            else if (u.Contains("COND") && !list.Contains("COND")) list.Add("COND");
            else if (u.Contains("UNDEAD") && !list.Contains("UNDEAD")) list.Add("UNDEAD");
            else if (u.Contains("IGNIS") && !list.Contains("IGNIS")) list.Add("IGNIS");
            else if (u.Contains("LUNAR") && !list.Contains("LUNAR")) list.Add("LUNAR");
            else if (u.Contains("VOID") && !list.Contains("VOID")) list.Add("VOID");
        }
        foreach (var t in zone.Data.ZoneTags) Check(t);
        foreach (var t in zone.Owner.Tags) Check(t);
        return list.Count > 0 ? $"  [{string.Join("·", list)}]" : string.Empty;
    }
}
