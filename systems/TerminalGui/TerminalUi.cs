using Godot;

namespace CelestialHearts2.Systems.TerminalGui;

/// <summary>
/// "Phosphor Meets Frostbite" terminal UI. Builds the cyan/orange Theme,
/// applies it to a root Control, and mounts a full-screen CRT overlay.
/// </summary>
public static class TerminalUi
{
    private const string CrtShaderPath = "res://shaders/crt_effect.gdshader";

    // Phosphor Meets Frostbite palette.
    public static readonly Color ElectricCyan = new(0x4C / 255f, 0xE8 / 255f, 0xFF / 255f);
    public static readonly Color FlareOrange = new(0xFF / 255f, 0x6A / 255f, 0x00 / 255f);
    public static readonly Color DeepSlateVoid = new(0x07 / 255f, 0x11 / 255f, 0x17 / 255f);
    public static readonly Color SteelBlueTint = new(0x1B / 255f, 0x31 / 255f, 0x42 / 255f);

    private static Theme _theme;

    /// <summary>
    /// Build (once) and return the shared terminal Theme.
    /// </summary>
    public static Theme GetTheme()
    {
        if (_theme != null)
        {
            return _theme;
        }

        var theme = new Theme();
        theme.SetColor("font_color", "Label", ElectricCyan);
        theme.SetColor("font_color", "Button", ElectricCyan);
        theme.SetColor("font_hover_color", "Button", FlareOrange);
        theme.SetColor("font_pressed_color", "Button", FlareOrange);
        theme.SetColor("font_disabled_color", "Button", SteelBlueTint);
        theme.SetColor("font_outline_color", "Label", DeepSlateVoid);

        var buttonNormal = new StyleBoxFlat();
        buttonNormal.BgColor = DeepSlateVoid;
        buttonNormal.BorderColor = ElectricCyan;
        buttonNormal.BorderWidthLeft = 2;
        buttonNormal.BorderWidthRight = 2;
        buttonNormal.BorderWidthTop = 2;
        buttonNormal.BorderWidthBottom = 2;
        buttonNormal.ContentMarginLeft = 16;
        buttonNormal.ContentMarginRight = 16;

        var buttonHover = new StyleBoxFlat();
        buttonHover.BgColor = SteelBlueTint;
        buttonHover.BorderColor = FlareOrange;
        buttonHover.BorderWidthLeft = 2;
        buttonHover.BorderWidthRight = 2;
        buttonHover.BorderWidthTop = 2;
        buttonHover.BorderWidthBottom = 2;
        buttonHover.ContentMarginLeft = 16;
        buttonHover.ContentMarginRight = 16;

        var buttonPressed = new StyleBoxFlat();
        buttonPressed.BgColor = FlareOrange;
        buttonPressed.BorderColor = FlareOrange;
        buttonPressed.BorderWidthLeft = 2;
        buttonPressed.BorderWidthRight = 2;
        buttonPressed.BorderWidthTop = 2;
        buttonPressed.BorderWidthBottom = 2;
        buttonPressed.ContentMarginLeft = 16;
        buttonPressed.ContentMarginRight = 16;

        theme.SetStylebox("normal", "Button", buttonNormal);
        theme.SetStylebox("hover", "Button", buttonHover);
        theme.SetStylebox("pressed", "Button", buttonPressed);

        var panelNormal = new StyleBoxFlat();
        panelNormal.BgColor = DeepSlateVoid;
        panelNormal.BorderColor = ElectricCyan;
        panelNormal.BorderWidthLeft = 2;
        panelNormal.BorderWidthRight = 2;
        panelNormal.BorderWidthTop = 2;
        panelNormal.BorderWidthBottom = 2;
        panelNormal.ContentMarginLeft = 24;
        panelNormal.ContentMarginRight = 24;
        panelNormal.ContentMarginTop = 24;
        panelNormal.ContentMarginBottom = 24;
        theme.SetStylebox("panel", "PanelContainer", panelNormal);

        var progressFill = new StyleBoxFlat();
        progressFill.BgColor = ElectricCyan;
        progressFill.BorderColor = ElectricCyan;
        theme.SetStylebox("fill", "ProgressBar", progressFill);

        var progressBarBackground = new StyleBoxFlat();
        progressBarBackground.BgColor = DeepSlateVoid;
        progressBarBackground.BorderColor = SteelBlueTint;
        theme.SetStylebox("background", "ProgressBar", progressBarBackground);

        _theme = theme;
        return theme;
    }

    /// <summary>
    /// Apply the terminal Theme to a root Control and all its descendants.
    /// </summary>
    public static void ApplyTheme(Control root)
    {
        if (root == null)
        {
            return;
        }

        root.Theme = GetTheme();
    }

    /// <summary>
    /// Mount a full-screen CRT overlay on top of the given node.
    /// Returns the CanvasLayer so callers can tweak uniforms at runtime.
    /// </summary>
    public static CanvasLayer AddCrtOverlay(Node parent)
    {
        var layer = new CanvasLayer();
        layer.Name = "CrtOverlay";
        layer.Layer = 10;

        var rect = new ColorRect();
        rect.Name = "CrtRect";
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        rect.MouseFilter = Control.MouseFilterEnum.Ignore;

        var material = new ShaderMaterial();
        material.Shader = GD.Load<Shader>(CrtShaderPath);
        rect.Material = material;

        layer.AddChild(rect);
        parent.AddChild(layer);
        return layer;
    }

    /// <summary>Returns the existing CrtOverlay on the target scene root, or mounts a new one if missing.</summary>
    public static CanvasLayer EnsureCrtOverlay(Node sceneRoot)
    {
        if (sceneRoot == null)
            return null;

        var existing = sceneRoot.GetNodeOrNull<CanvasLayer>("CrtOverlay");
        return existing ?? AddCrtOverlay(sceneRoot);
    }

    /// <summary>Returns the ShaderMaterial driving the scene's CrtOverlay, or null if absent.</summary>
    public static ShaderMaterial GetCrtMaterial(Node sceneRoot)
    {
        var rect = sceneRoot?.GetNodeOrNull<ColorRect>("CrtOverlay/CrtRect");
        return rect?.Material as ShaderMaterial;
    }

    /// <summary>
    /// Applies a reliable FFX frosted-glass + puffy wire border frame to any PanelContainer.
    /// Keeps a translucent azure StyleBoxFlat base and mounts ffx_cyber_glass.gdshader on a
    /// non-blocking ColorRect behind content.
    /// </summary>
    public static ColorRect ApplyGlassFrame(PanelContainer panel, int borderState = 0, float chamferSize = 10f)
    {
        if (panel == null)
            return null;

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
        panel.AddThemeStyleboxOverride("panel", fallback);

        var backdrop = panel.GetNodeOrNull<ColorRect>("GlassBackdrop");
        if (backdrop == null)
        {
            backdrop = new ColorRect
            {
                Name = "GlassBackdrop",
                MouseFilter = Control.MouseFilterEnum.Ignore,
                ShowBehindParent = true,
                Color = Colors.White
            };
            backdrop.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            panel.AddChild(backdrop);
            panel.MoveChild(backdrop, 0);
        }

        const string glassShaderPath = "res://ui/theme/ffx_cyber_glass.gdshader";
        if (ResourceLoader.Exists(glassShaderPath))
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>(glassShaderPath) };
            mat.SetShaderParameter("border_state", borderState);
            mat.SetShaderParameter("chamfer_size", chamferSize);
            if (panel.Size.X > 1f && panel.Size.Y > 1f)
                mat.SetShaderParameter("panel_size", panel.Size);
            backdrop.Material = mat;
            void SyncBackdropRect()
            {
                if (!GodotObject.IsInstanceValid(backdrop) || !GodotObject.IsInstanceValid(panel))
                    return;
                backdrop.Position = Vector2.Zero;
                backdrop.Size = panel.Size;
                if (panel.Size.X > 1f && panel.Size.Y > 1f)
                    mat.SetShaderParameter("panel_size", panel.Size);
            }
            panel.Resized += SyncBackdropRect;
            panel.SortChildren += SyncBackdropRect;
            panel.CallDeferred(Container.MethodName.QueueSort);
        }

        return backdrop;
    }
}
