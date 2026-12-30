using Godot;

namespace CelestialHearts2.Systems.WorldBoot;

/// <summary>
/// A glowing beacon marking a zone exit or the ship's boarding point.
/// Emits Entered when the player avatar steps into its radius.
/// </summary>
public partial class ZoneMarker : Area3D
{
	[Export] public string MarkerKind { get; set; } = "zone_exit";

	public System.Action<Node3D> Entered;

	private MeshInstance3D _beaconMesh;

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
		AddChild(_beaconMesh);

		BodyEntered += OnBodyEntered;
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
