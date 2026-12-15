using Godot;

public partial class PlayerAvatar : CharacterBody3D
{
	[Export] public float MoveSpeed { get; set; } = 6f;
	[Export] public float JumpVelocity { get; set; } = 5.5f;

	public System.Action InteractPressed;

	// Modal UI (sheet panel) owns the pilot while it's open.
	public bool InputLocked { get; set; }

	// Mouselook-to-move: Game pushes a wish direction (camera-forward + strafe bias)
	// while right-mouse is held. Blended with WASD, so both schemes coexist.
	public Vector3 MouseWish { get; set; }

	public override void _Ready()
	{
		var bodyMesh = new MeshInstance3D();
		var capsule = new CapsuleMesh();
		capsule.Radius = 0.5f;
		capsule.Height = 1.8f;
		bodyMesh.Mesh = capsule;
		AddChild(bodyMesh);

		var shapeNode = new CollisionShape3D();
		var capsuleShape = new CapsuleShape3D();
		capsuleShape.Radius = 0.5f;
		capsuleShape.Height = 1.8f;
		shapeNode.Shape = capsuleShape;
		AddChild(shapeNode);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (InputLocked)
		{
			// Modal UI has the pilot: no input, but gravity still settles them to the floor.
			Velocity = new Vector3(0, Velocity.Y - 9.8f * (float)delta, 0);
			MoveAndSlide();
			return;
		}

		Vector3 wish = Vector3.Zero;
		if (Input.IsActionPressed("move_up")) wish -= CameraForward();
		if (Input.IsActionPressed("move_down")) wish += CameraForward();
		if (Input.IsActionPressed("strafe_right")) wish += CameraRight();
		if (Input.IsActionPressed("strafe_left")) wish -= CameraRight();
		wish += MouseWish;

		var velocity = Velocity;
		if (wish != Vector3.Zero)
			velocity = wish.Normalized() * MoveSpeed;
		else
			velocity = new Vector3(0, velocity.Y, 0);

		if (Input.IsActionJustPressed("jump") && IsOnFloor())
			velocity.Y = JumpVelocity;
		else
			velocity.Y -= 9.8f * (float)delta;

		SetVelocity(velocity);
		MoveAndSlide();

		if (Input.IsActionJustPressed("interact"))
			InteractPressed?.Invoke();
	}

	private Vector3 CameraForward()
	{
		var cam = GetViewport().GetCamera3D();
		return new Vector3(cam.GlobalBasis.Z.X, 0, cam.GlobalBasis.Z.Z).Normalized();
	}

	private Vector3 CameraRight()
	{
		var cam = GetViewport().GetCamera3D();
		return new Vector3(cam.GlobalBasis.X.X, 0, cam.GlobalBasis.X.Z).Normalized();
	}
}
