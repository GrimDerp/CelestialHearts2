using Godot;
using CelestialHearts2.Systems.SpitefulCartography;

namespace CelestialHearts2.Systems.Audio;

/// <summary>
/// Lightweight F8-toggled debug dock for auditioning CelestialMusicConductor and
/// CelestialFoleyEngine cues live via /root/StarLight (no direct audio mutation needed).
/// </summary>
public partial class ProceduralAudioDebugDock : PanelContainer
{
	[Export] public NodePath MusicConductorPath { get; set; } = new();
	[Export] public NodePath FoleyEnginePath { get; set; } = new();

	private CelestialMusicConductor? _music;
	private CelestialFoleyEngine? _foley;
	private Label _status = null!;
	private bool _combatActive;

	public override void _Ready()
	{
		Visible = false;
		ProcessMode = ProcessModeEnum.Always;

		_music = !MusicConductorPath.IsEmpty ? GetNodeOrNull<CelestialMusicConductor>(MusicConductorPath) : null;
		_foley = !FoleyEnginePath.IsEmpty ? GetNodeOrNull<CelestialFoleyEngine>(FoleyEnginePath) : null;

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 6);
		AddChild(vbox);

		vbox.AddChild(new Label { Text = "Procedural Audio Debug [F8]" });
		_status = new Label
		{
			Text = $"Music={(_music != null ? "OK" : "Missing")} | Foley={(_foley != null ? "OK" : "Missing")}"
		};
		vbox.AddChild(_status);

		AddButton(vbox, "Test Jump", () =>
			GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("player.jumped", Vector3.Zero));
		AddButton(vbox, "Test Land (Heavy)", () =>
			GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("player.landed", new PlayerLandedEvent(Vector3.Zero, 18f, PhysicalMaterialType.Stone)));
		AddButton(vbox, "Test Buster Shot", () =>
			GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("buster.fired", Vector3.Zero));
		AddButton(vbox, "Test Mining Carve (Crystal)", () =>
			GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("terrain.carved", new TerrainCarveEvent(Vector3.Zero, PhysicalMaterialType.Crystal, 1.2f)));
		AddButton(vbox, "Test Combat Hit", () =>
			GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("combat.hit", Vector3.Zero));
		AddButton(vbox, "Toggle Combat Tension", () =>
		{
			_combatActive = !_combatActive;
			GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("combat.state_changed", new CombatTensionEvent(_combatActive, _combatActive ? 0.65f : 0f));
			_status.Text = $"Combat={_combatActive} | Music={(_music != null ? "OK" : "Missing")} | Foley={(_foley != null ? "OK" : "Missing")}";
		});
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.F8)
		{
			Visible = !Visible;
		}
	}

	private static void AddButton(VBoxContainer parent, string text, System.Action onPressed)
	{
		var btn = new Button { Text = text };
		btn.Pressed += onPressed;
		parent.AddChild(btn);
	}
}
