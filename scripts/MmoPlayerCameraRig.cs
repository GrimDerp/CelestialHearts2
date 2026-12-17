using Godot;

public partial class MmoPlayerCameraRig : SpringArm3D
{
    [Export] public Node3D CameraPivot;
    [Export] public CharacterBody3D PlayerBody;

    [ExportGroup("MMO Camera Feel")]
    [Export] public float MouseSensitivity = 0.004f;
    [Export] public float MinPitchDegrees = -75f;
    [Export] public float MaxPitchDegrees = 65f;
    [Export] public float MinZoom = 1.2f;
    [Export] public float MaxZoom = 14.0f;
    [Export] public float ZoomStep = 1.0f;
    [Export] public float ZoomLerpSpeed = 12.0f;

    private float _targetZoom;
    private float _yaw;
    private float _pitch = -12f * (Mathf.Pi / 180f);
    private bool _leftMouseHeld;
    private bool _rightMouseHeld;

    public bool IsGameplayActive { get; set; } = false;

    public override void _Ready()
    {
        _targetZoom = SpringLength;
        if (PlayerBody != null)
        {
            _yaw = PlayerBody.Rotation.Y;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsGameplayActive) return;

        if (@event is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Left)
                _leftMouseHeld = mb.Pressed;
            else if (mb.ButtonIndex == MouseButton.Right)
                _rightMouseHeld = mb.Pressed;
            else if (mb.ButtonIndex == MouseButton.WheelUp && mb.Pressed)
                _targetZoom = Mathf.Clamp(_targetZoom - ZoomStep, MinZoom, MaxZoom);
            else if (mb.ButtonIndex == MouseButton.WheelDown && mb.Pressed)
                _targetZoom = Mathf.Clamp(_targetZoom + ZoomStep, MinZoom, MaxZoom);

            // Capture and hide cursor while dragging either mouse button (classic WoW/FFXIV)
            bool anyMouseOrbit = _leftMouseHeld || _rightMouseHeld;
            Input.MouseMode = anyMouseOrbit ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        }

        if (@event is InputEventMouseMotion motion && (_leftMouseHeld || _rightMouseHeld))
        {
            _yaw -= motion.Relative.X * MouseSensitivity;
            _pitch = Mathf.Clamp(
                _pitch - motion.Relative.Y * MouseSensitivity,
                Mathf.DegToRad(MinPitchDegrees),
                Mathf.DegToRad(MaxPitchDegrees)
            );
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        SpringLength = Mathf.Lerp(SpringLength, _targetZoom, dt * ZoomLerpSpeed);

        if (!IsGameplayActive || CameraPivot == null || PlayerBody == null) return;

        if (_rightMouseHeld)
        {
            // Right-drag steers the player character's facing yaw directly
            PlayerBody.Rotation = new Vector3(0f, _yaw, 0f);
            CameraPivot.Rotation = new Vector3(_pitch, 0f, 0f);
        }
        else
        {
            // Left-drag (or idle) orbits the camera independently of player facing
            CameraPivot.GlobalRotation = new Vector3(_pitch, _yaw, 0f);
        }
    }

    // Helper for your Player movement script: true when holding LMB + RMB together
    public bool IsMouseRunningForward() => IsGameplayActive && _leftMouseHeld && _rightMouseHeld;
}