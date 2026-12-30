using Godot;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Lightweight F3 debug overlay summarizing active chunk mode counts
/// (Green = Ruin Blueprint, Cyan = Puffed Vault, Yellow = Organic, Gray = Dormant),
/// Chebyshev &lt;= 1 local radius, pool quotas, and settings state.
/// </summary>
public partial class CartographyDebugOverlay : CanvasLayer
{
	private Label _label;
	private float _refreshTimer;

	public override void _Ready()
	{
		Layer = 120;
		_label = new Label
		{
			Position = new Vector2(14f, 14f),
			Visible = CartographySettings.Instance.ShowCartographyDebugOverlay
		};
		_label.AddThemeColorOverride("font_color", new Color(0.92f, 0.98f, 1.0f));
		_label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.85f));
		_label.AddThemeConstantOverride("shadow_offset_x", 1);
		_label.AddThemeConstantOverride("shadow_offset_y", 1);
		AddChild(_label);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.F3)
		{
			var s = CartographySettings.Instance;
			s.ShowCartographyDebugOverlay = !s.ShowCartographyDebugOverlay;
			s.Save();
			_label.Visible = s.ShowCartographyDebugOverlay;
		}
	}

	public override void _Process(double delta)
	{
		var s = CartographySettings.Instance;
		if (_label.Visible != s.ShowCartographyDebugOverlay)
			_label.Visible = s.ShowCartographyDebugOverlay;

		if (!_label.Visible)
			return;

		_refreshTimer += (float)delta;
		if (_refreshTimer < 0.25f)
			return;
		_refreshTimer = 0f;

		_label.Text =
			"[F3] SpitefulCartography Debug\n" +
			"Modes: [GREEN] Ruin Blueprint | [CYAN] Puffed Vault | [YELLOW] Organic | [GRAY] Dormant\n" +
			$"Split: Ruin={s.RuinBlueprintRatio:P0} | Vault(rem)={s.VaultOvergrowthRatio:P0} | Float={s.FloatingMonolithsEnabled} ({s.FloatingMonolithDensity:P0})\n" +
			$"PhysicsHullRadius={s.PhysicsHullRadius} | MicroScatter={s.GetClampedMicroScatterCount()} | DebrisCap={s.DebrisPoolCap} | Guardrails={s.DestructionGuardrails}";
	}
}
