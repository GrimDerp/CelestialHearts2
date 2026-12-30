using Godot;

namespace CelestialHearts2.Ui.Theme;

public enum AeroPanelState
{
    Normal = 0,  // Cyan
    Preview = 1, // Amber
    Alert = 2    // Crimson
}

/// <summary>
/// Reliable FFX frosted-glass + puffy wire border panel.
/// Always keeps a translucent azure StyleBoxFlat base on the PanelContainer so text
/// remains visible even if shader compilation fails, and places ffx_cyber_glass.gdshader
/// on a non-blocking ColorRect behind content.
/// </summary>
[GlobalClass]
public partial class AeroCyberPanel : PanelContainer
{
    private const string ShaderPath = "res://ui/theme/ffx_cyber_glass.gdshader";

    private ColorRect _backdrop;
    private ShaderMaterial _material;
    private AeroPanelState _state = AeroPanelState.Normal;
    private float _chamferSize = 10.0f;
    private float _glitchAmount;

    [Export]
    public AeroPanelState State
    {
        get => _state;
        set
        {
            _state = value;
            ApplyUniforms();
        }
    }

    [Export]
    public float ChamferSize
    {
        get => _chamferSize;
        set
        {
            _chamferSize = Mathf.Clamp(value, 2.0f, 32.0f);
            ApplyUniforms();
        }
    }

    public float GlitchAmount
    {
        get => _glitchAmount;
        set
        {
            _glitchAmount = Mathf.Clamp(value, 0f, 1f);
            _material?.SetShaderParameter("glitch_amount", _glitchAmount);
        }
    }

    public override void _Ready()
    {
        // Always-visible translucent azure base so panes can never turn invisible.
        var fallback = new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.10f, 0.19f, 0.80f),
            BorderColor = new Color(0.22f, 0.95f, 1.0f, 0.45f),
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6
        };
        AddThemeStyleboxOverride("panel", fallback);

        _backdrop = GetNodeOrNull<ColorRect>("GlassBackdrop");
        if (_backdrop == null)
        {
            _backdrop = new ColorRect
            {
                Name = "GlassBackdrop",
                MouseFilter = MouseFilterEnum.Ignore,
                ShowBehindParent = true,
                Color = Colors.White
            };
            _backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(_backdrop);
            MoveChild(_backdrop, 0);
        }

        var shader = ResourceLoader.Exists(ShaderPath) ? GD.Load<Shader>(ShaderPath) : null;
        if (shader != null)
        {
            _material = new ShaderMaterial { Shader = shader };
            _backdrop.Material = _material;
        }

        Resized += OnPanelResized;
        ApplyUniforms();
    }

    public void SetState(AeroPanelState state)
    {
        if (_state == state) return;
        _state = state;
        ApplyUniforms();
    }

    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == NotificationSortChildren && _backdrop != null && IsInstanceValid(_backdrop))
        {
            // Force full edge-to-edge rect so PanelContainer margins never shrink the glass backdrop.
            FitChildInRect(_backdrop, new Rect2(Vector2.Zero, Size));
        }
    }

    private void OnPanelResized()
    {
        if (_backdrop != null)
            FitChildInRect(_backdrop, new Rect2(Vector2.Zero, Size));
        if (Size.X > 1f && Size.Y > 1f)
            _material?.SetShaderParameter("panel_size", Size);
    }

    private void ApplyUniforms()
    {
        if (_material == null) return;
        Vector2 targetSize = (Size.X > 1f && Size.Y > 1f) ? Size : CustomMinimumSize;
        if (targetSize.X > 1f && targetSize.Y > 1f)
            _material.SetShaderParameter("panel_size", targetSize);
        _material.SetShaderParameter("chamfer_size", _chamferSize);
        _material.SetShaderParameter("border_state", (int)_state);
        _material.SetShaderParameter("glitch_amount", _glitchAmount);
    }
}
