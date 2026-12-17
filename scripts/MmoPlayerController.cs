using Godot;

public partial class MmoPlayerController : CharacterBody3D
{
    [Export] public MmoPlayerCameraRig CameraRig;

    [ExportGroup("Movement")]
    [Export] public float RunSpeed = 7.5f;
    [Export] public float BackpedalMultiplier = 0.69f;
    [Export] public float KeyboardTurnSpeed = 2.6f; // Radians/sec when turning with A/D
    [Export] public float JumpVelocity = 12.5f;

    private float _gravity = ProjectSettings.GetSetting("physics/3d/default_gravity").AsSingle();

    public override void _PhysicsProcess(double delta)
    {
        if (CameraRig == null || !CameraRig.IsGameplayActive) return;

        float dt = (float)delta;
        Vector3 velocity = Velocity;

        // 1. Gravity & Jump
        if (!IsOnFloor())
        {
            velocity.Y -= _gravity * dt;
        }
        else if (Input.IsActionJustPressed("jump")) // Map Spacebar to "jump" in Input Map
        {
            velocity.Y = JumpVelocity;
        }

        // 2. Read directional inputs (map these in Project Settings -> Input Map)
        bool moveForward = Input.IsActionPressed("move_forward") || CameraRig.IsMouseRunningForward();
        bool moveBack = Input.IsActionPressed("move_back");
        bool turnOrStrafeLeft = Input.IsActionPressed("move_left");   // A
        bool turnOrStrafeRight = Input.IsActionPressed("move_right"); // D
        bool pureStrafeLeft = Input.IsActionPressed("strafe_left");   // Q
        bool pureStrafeRight = Input.IsActionPressed("strafe_right"); // E

        bool rightMouseSteering = Input.IsMouseButtonPressed(MouseButton.Right);

        // 3. Keyboard Turning (only when RMB is NOT held)
        float strafeInput = 0f;
        if (rightMouseSteering)
        {
            if (turnOrStrafeLeft) strafeInput -= 1f;
            if (turnOrStrafeRight) strafeInput += 1f;
        }
        else
        {
            float turnDir = 0f;
            if (turnOrStrafeLeft) turnDir += 1f;
            if (turnOrStrafeRight) turnDir -= 1f;

            if (Mathf.Abs(turnDir) > 0.01f)
            {
                float deltaYaw = turnDir * KeyboardTurnSpeed * dt;
                RotateY(deltaYaw);
                CameraRig.AddYaw(deltaYaw);
            }
        }

        if (pureStrafeLeft) strafeInput -= 1f;
        if (pureStrafeRight) strafeInput += 1f;

        // 4. Forward / Backpedal Velocity
        float forwardInput = 0f;
        if (moveForward) forwardInput += 1f;
        if (moveBack) forwardInput -= 1f;

        Vector3 forwardDir = -GlobalTransform.Basis.Z;
        Vector3 rightDir = GlobalTransform.Basis.X;

        Vector3 moveDir = (forwardDir * forwardInput + rightDir * strafeInput).Normalized();
        float currentSpeed = (forwardInput < 0f && Mathf.Abs(strafeInput) < 0.01f)
            ? RunSpeed * BackpedalMultiplier
            : RunSpeed;

        velocity.X = moveDir.X * currentSpeed;
        velocity.Z = moveDir.Z * currentSpeed;

        Velocity = velocity;
        MoveAndSlide();
    }
}