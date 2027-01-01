using Godot;
using CelestialHearts2.Systems.Zones;

namespace CelestialHearts2.Systems.WorldBoot;

/// <summary>
/// A glowing beacon marking a zone exit, return portal, or the ship's boarding point.
/// Emits Entered when the player avatar steps into its radius.
/// </summary>
public partial class ZoneMarker : Area3D
{
	[Export] public string MarkerKind { get; set; } = "zone_exit";
	[Export] public string ExitId { get; set; } = string.Empty;
	[Export] public bool IsReturnPortal { get; set; } = false;
	[Export] public string BiomeKind { get; set; } = string.Empty;

	public System.Action<Node3D> Entered;
	public ZoneExitSpec? ExitSpec { get; private set; }

	private MeshInstance3D _beaconMesh;
	private StandardMaterial3D _beaconMat;

	public override void _Ready()
	{
		Monitoring = true;
		CollisionLayer = 0;
		CollisionMask = 1;

		bool isExit = MarkerKind == "zone_exit";

		var shapeNode = new CollisionShape3D();
		var sphere = new SphereShape3D();
		sphere.Radius = isExit ? 5.0f : 2.5f;
		shapeNode.Shape = sphere;
		AddChild(shapeNode);

		_beaconMesh = new MeshInstance3D();
		var box = new BoxMesh();
		// zone_exit monoliths are 5x taller and 2x wider so they read clearly on the horizon.
		box.Size = isExit ? new Vector3(0.8f, 30f, 0.8f) : new Vector3(0.4f, 6f, 0.4f);
		_beaconMesh.Mesh = box;
		if (isExit)
			_beaconMesh.Position = new Vector3(0f, 15f, 0f);

		_beaconMat = new StandardMaterial3D
		{
			EmissionEnabled = true,
			EmissionEnergyMultiplier = isExit ? 2.2f : 1.4f,
			Roughness = 0.25f
		};
		_beaconMesh.MaterialOverride = _beaconMat;
		AddChild(_beaconMesh);

		ApplyPortalVisualTint();
		BodyEntered += OnBodyEntered;
	}

	public void ConfigureExit(ZoneExitSpec spec)
	{
		ExitSpec = spec;
		ExitId = spec.ExitId;
		BiomeKind = spec.BiomeKind;
		IsReturnPortal = spec.IsReturn;
		ApplyPortalVisualTint();
	}

	public void ApplyPortalVisualTint()
	{
		if (_beaconMat == null) return;

		Color tint;
		if (IsReturnPortal)
		{
			tint = new Color("#F5B971"); // Warm amber/gold return portal
		}
		else if (MarkerKind == "ship_entry")
		{
			tint = new Color("#C8F6FF"); // Subtle white/cyan ship dock
		}
		else
		{
			tint = (BiomeKind ?? string.Empty).Trim().ToLowerInvariant() switch
			{
				"solar" => new Color("#F5B971"),
				"terra" => new Color("#6EE7B7"),
				"void" => new Color("#D13438"),
				"astral" => new Color("#F09CA5"),
				_ => new Color("#4FD1E8") // lunar / default cyan
			};
		}

		_beaconMat.AlbedoColor = tint;
		_beaconMat.Emission = tint;
	}

	private void OnBodyEntered(Node3D body)
	{
		if (body != null && (
			body is PlayerAvatar ||
			body is CelestialHearts2.Scripts.ShipController ||
			body is CelestialHearts2.Scripts.CubeController ||
			body.IsInGroup("player")))
			Entered?.Invoke(this);
	}
}
