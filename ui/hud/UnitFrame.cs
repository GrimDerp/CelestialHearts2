using Godot;
using CelestialHearts2.Systems.TerminalGui;
using CelestialHearts2.Systems.Visuals;

namespace CelestialHearts2.Ui.Hud;

/// <summary>
/// Lightweight snapshot passed into UnitFrame.Bind(...) so the HUD stays decoupled from entity classes.
/// BorderState: 0 = Cyan (self/ally), 1 = Amber (neutral), 2 = Crimson (hostile).
/// </summary>
public readonly record struct UnitFrameData(
    string Name,
    int Level,
    int Hp,
    int MaxHp,
    int BorderState = 0,
    Texture2D PortraitTexture = null,
    string SubTag = null
);

/// <summary>
/// Reusable WoW/FF14-style UnitFrame styled with TerminalUi.ApplyGlassFrame.
/// Features a 48x48 Nearest-filtered 2D portrait, Name + Lv.X header, HP readout,
/// and a real HP bar paired with a trailing damage bar easing down over ~0.35s.
/// </summary>
public partial class UnitFrame : PanelContainer
{
    private TextureRect _portraitRect;
    private ColorRect _fallbackBox;
    private Label _nameLabel;
    private Label _levelLabel;
    private Label _hpLabel;
    private Label _subTagLabel;
    private Control _barTrack;
    private ColorRect _trailBar;
    private ColorRect _hpBar;
    private ColorRect _glassBackdrop;

    private float _targetRatio = 1.0f;
    private float _trailRatio = 1.0f;
    private int _currentBorderState = -1;
    private Tween _popTween;
    private Tween _trailTween;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(256f, 68f);
        MouseFilter = MouseFilterEnum.Ignore;
        BuildUi();
        _glassBackdrop = TerminalUi.ApplyGlassFrame(this, borderState: 0, chamferSize: 10f);
        _currentBorderState = 0;
    }

    private void BuildUi()
    {
        var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_left", 10);
        margin.AddThemeConstantOverride("margin_top", 8);
        margin.AddThemeConstantOverride("margin_right", 10);
        margin.AddThemeConstantOverride("margin_bottom", 8);
        AddChild(margin);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 10);
        margin.AddChild(row);

        // Left: 48x48 Nearest-filtered 2D portrait with tinted fallback box.
        var portraitSlot = new Panel
        {
            CustomMinimumSize = new Vector2(48f, 48f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        _fallbackBox = new ColorRect
        {
            Color = new Color(0.18f, 0.42f, 0.56f, 0.85f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        _fallbackBox.SetAnchorsPreset(LayoutPreset.FullRect);
        portraitSlot.AddChild(_fallbackBox);

        _portraitRect = new TextureRect
        {
            CustomMinimumSize = new Vector2(48f, 48f),
            TextureFilter = TextureFilterEnum.Nearest,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _portraitRect.SetAnchorsPreset(LayoutPreset.FullRect);
        portraitSlot.AddChild(_portraitRect);
        row.AddChild(portraitSlot);

        // Right: Name + Lv.X, HP text, bar track + trailing damage bar.
        var right = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore
        };
        right.AddThemeConstantOverride("separation", 3);
        row.AddChild(right);

        var header = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _nameLabel = new Label
        {
            Text = "UNIT",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _nameLabel.AddThemeFontSizeOverride("font_size", 14);
        _nameLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.98f, 1.0f));
        header.AddChild(_nameLabel);

        _levelLabel = new Label
        {
            Text = "Lv.1",
            MouseFilter = MouseFilterEnum.Ignore
        };
        _levelLabel.AddThemeFontSizeOverride("font_size", 12);
        _levelLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.84f, 0.35f));
        header.AddChild(_levelLabel);
        right.AddChild(header);

        _barTrack = new Control
        {
            CustomMinimumSize = new Vector2(170f, 12f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _barTrack.Resized += SyncBarWidths;

        var bgBar = new ColorRect
        {
            Color = new Color(0.05f, 0.08f, 0.14f, 0.90f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        bgBar.SetAnchorsPreset(LayoutPreset.FullRect);
        _barTrack.AddChild(bgBar);

        _trailBar = new ColorRect
        {
            Color = new Color(1.0f, 0.85f, 0.55f, 0.88f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        _trailBar.SetAnchorsPreset(LayoutPreset.LeftWide);
        _barTrack.AddChild(_trailBar);

        _hpBar = new ColorRect
        {
            Color = new Color(0.22f, 0.95f, 0.72f, 0.96f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        _hpBar.SetAnchorsPreset(LayoutPreset.LeftWide);
        _barTrack.AddChild(_hpBar);
        right.AddChild(_barTrack);

        var footer = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _hpLabel = new Label
        {
            Text = "100 / 100",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _hpLabel.AddThemeFontSizeOverride("font_size", 11);
        _hpLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.93f, 1.0f));
        footer.AddChild(_hpLabel);

        _subTagLabel = new Label
        {
            Text = string.Empty,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _subTagLabel.AddThemeFontSizeOverride("font_size", 10);
        _subTagLabel.AddThemeColorOverride("font_color", new Color(0.55f, 0.88f, 1.0f));
        footer.AddChild(_subTagLabel);
        right.AddChild(footer);
    }

    public void Bind(UnitFrameData data)
    {
        if (!IsNodeReady()) return;

        _nameLabel.Text = string.IsNullOrWhiteSpace(data.Name) ? "UNIT" : data.Name;
        _levelLabel.Text = $"Lv.{Mathf.Max(1, data.Level)}";
        int maxHp = Mathf.Max(1, data.MaxHp);
        int hp = Mathf.Clamp(data.Hp, 0, maxHp);
        _hpLabel.Text = $"{hp} / {maxHp}";
        _subTagLabel.Text = data.SubTag ?? string.Empty;

        if (data.PortraitTexture != null)
        {
            _portraitRect.Texture = data.PortraitTexture;
            _portraitRect.Visible = true;
            _fallbackBox.Visible = false;
        }
        else
        {
            _portraitRect.Visible = false;
            _fallbackBox.Visible = true;
            _fallbackBox.Color = data.BorderState switch
            {
                2 => new Color(0.68f, 0.16f, 0.24f, 0.9f),
                1 => new Color(0.70f, 0.50f, 0.16f, 0.9f),
                _ => new Color(0.18f, 0.48f, 0.64f, 0.9f)
            };
        }

        if (data.BorderState != _currentBorderState)
        {
            _currentBorderState = data.BorderState;
            if (_glassBackdrop?.Material is ShaderMaterial sm)
                sm.SetShaderParameter("border_state", Mathf.Clamp(data.BorderState, 0, 2));
        }

        _hpBar.Color = data.BorderState switch
        {
            2 => new Color(1.0f, 0.28f, 0.40f, 0.96f),
            1 => new Color(1.0f, 0.78f, 0.24f, 0.96f),
            _ => new Color(0.22f, 0.95f, 0.78f, 0.96f)
        };

        float newRatio = (float)hp / maxHp;
        float prevTarget = _targetRatio;
        _targetRatio = newRatio;
        if (newRatio < prevTarget)
        {
            _trailTween?.Kill();
            _trailTween = CreateTween();
            _trailTween.TweenMethod(Callable.From<float>(v =>
            {
                _trailRatio = v;
                SyncBarWidths();
            }), _trailRatio, newRatio, 0.35f)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
        }
        else
        {
            _trailTween?.Kill();
            _trailRatio = newRatio;
        }
        SyncBarWidths();
    }

    public void SetPopVisible(bool show)
    {
        _popTween?.Kill();
        PivotOffset = Size * 0.5f;

        if (show)
        {
            Visible = true;
            Modulate = new Color(1f, 1f, 1f, 0f);
            Scale = new Vector2(0.92f, 0.92f);
            _popTween = CreateTween();
            _popTween.SetParallel(true);
            _popTween.TweenProperty(this, "modulate:a", 1.0f, 0.12f);
            _popTween.TweenProperty(this, "scale", Vector2.One, 0.12f)
                .SetTrans(Tween.TransitionType.Back)
                .SetEase(Tween.EaseType.Out);
        }
        else if (Visible)
        {
            _popTween = CreateTween();
            _popTween.SetParallel(true);
            _popTween.TweenProperty(this, "modulate:a", 0.0f, 0.10f);
            _popTween.TweenProperty(this, "scale", new Vector2(0.94f, 0.94f), 0.10f);
            _popTween.SetParallel(false);
            _popTween.TweenCallback(Callable.From(() => Visible = false));
        }
    }

    private void SyncBarWidths()
    {
        if (_barTrack == null || !IsInstanceValid(_barTrack)) return;
        float w = Mathf.Max(1f, _barTrack.Size.X);
        _hpBar.Size = new Vector2(w * Mathf.Clamp(_targetRatio, 0f, 1f), _barTrack.Size.Y);
        _trailBar.Size = new Vector2(w * Mathf.Clamp(_trailRatio, 0f, 1f), _barTrack.Size.Y);
    }

    /// <summary>Safe portrait lookup backed by RetroSprite8x8Forge.</summary>
    public static Texture2D ResolveCodenamePortrait(string codename, bool isShip, int cycleTick = 0)
    {
        try
        {
            return RetroSprite8x8Forge.BuildTexture(codename, isShip, frame: 0, cycleTick: cycleTick);
        }
        catch
        {
            return null;
        }
    }
}
