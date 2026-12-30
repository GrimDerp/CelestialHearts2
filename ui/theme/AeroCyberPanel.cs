using Godot;

namespace CelestialHearts2.Ui.Theme;

public enum AeroPanelState
{
    Normal = 0,  // Cyan
    Preview = 1, // Amber
    Alert = 2    // Crimson
}

/// <summary>
/// Translucent FFX-glass + Cyberpunk chamfered border panel backed by aero_cyber_panel.gdshader.
/// Automatically keeps the panel_size shader uniform synced on Resized.
/// Compatible with TerminalUi (does not mutate global Theme resources).
/// </summary>
[GlobalClass]
public partial class AeroCyberPanel : PanelContainer
{
    private const string ShaderPath = "res://ui/theme/aero_cyber_panel.gdshader";

    private ShaderMaterial _material;
    private AeroPanelState _state = AeroPanelState.Normal;
    private float _chamferSize = 12.0f;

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
            _chamferSize = Mathf.Clamp(value, 2.0f, 40.0f);
            ApplyUniforms();
        }
    }

    public override void _Ready()
    {
        var shader = ResourceLoader.Exists(ShaderPath) ? GD.Load<Shader>(ShaderPath) : null;
        if (shader != null)
        {
            _material = new ShaderMaterial { Shader = shader };
            Material = _material;
        }

        // Transparent StyleBox so only the SDF shader renders the chamfered glass frame.
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        Resized += OnPanelResized;
        ApplyUniforms();
    }

    public void SetState(AeroPanelState state)
    {
        if (_state == state) return;
        _state = state;
        ApplyUniforms();
    }

    private void OnPanelResized()
    {
        _material?.SetShaderParameter("panel_size", Size);
    }

    private void ApplyUniforms()
    {
        if (_material == null) return;
        _material.SetShaderParameter("panel_size", Size.LengthSquared() > 1f ? Size : CustomMinimumSize);
        _material.SetShaderParameter("chamfer_size", _chamferSize);
        _material.SetShaderParameter("border_state", (int)_state);
    }
}
