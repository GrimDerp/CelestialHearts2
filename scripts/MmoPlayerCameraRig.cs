using Godot;

public partial class MmoPlayerCameraRig : SpringArm3D
{
    [Export] public Node3D CameraPivot;
    [Export] public CharacterBody3D PlayerBody;

    [ExportGroup("MMO Camera Feel")]
    [Export] public float MouseSensitivity = 0.004f;
    [Export] public bool InvertMouseX = false;
    [Export] public bool InvertMouseY = false;
    [Export] public float CameraOffsetX = -0.4f; // 1 unit to the left of the avatar
    [Export] public float MinPitchDegrees = -75f;
    [Export] public float MaxPitchDegrees = 65f;
    [Export] public float MinZoom = 1.2f;
    [Export] public float MaxZoom = 20.0f;
    [Export] public float ZoomStep = 1.0f;
    [Export] public float ZoomLerpSpeed = 12.0f;

    private float _targetZoom;
    private float _yaw;
    private float _pitch = -12f * (Mathf.Pi / 180f);
    public float Pitch { get => _pitch; set => _pitch = value; }
    private bool _leftMouseHeld;
    private bool _rightMouseHeld;
    private bool _isGameplayActive;
    private SettingsManager _settingsManager;
    private PlayerAvatar _avatar;
    private float _shakeTrauma;
    private float _shakePhase;
	

    public bool IsGameplayActive
    {
        get => _isGameplayActive;
        set
        {
            _isGameplayActive = value;
            if (!_isGameplayActive)
            {
                _leftMouseHeld = false;
                _rightMouseHeld = false;
                Input.MouseMode = Input.MouseModeEnum.Visible;
            }
        }
    }

    /// <summary>Exposed for parent (PlayerAvatar/Game) to control input without direct field access.</summary>
    public bool InputLocked { get; set; }
	
	// Inside _Ready(), assign Camera = _cam; (whatever your Camera3D field is named)
	public Camera3D Camera { get; private set; }
	
	
    public override void _Ready()
    {
		Camera = GetNodeOrNull<Camera3D>("Camera3D");
        if (Camera == null)
        {
            Camera = new Camera3D { Name = "Camera3D" };
            AddChild(Camera);
        }
		
        _targetZoom = SpringLength > 0.1f ? SpringLength : 4.0f;
        SpringLength = _targetZoom;

        var parent = GetParent();
        if (_avatar == null && parent is PlayerAvatar avatar)
            _avatar = avatar;
        if (PlayerBody == null && parent is CharacterBody3D body)
            PlayerBody = body;

        if (PlayerBody != null)
            _yaw = PlayerBody.GlobalRotation.Y;

        _settingsManager = GetNodeOrNull<SettingsManager>("/root/SettingsManager");
        if (_settingsManager != null)
        {
            _settingsManager.SettingsChanged += ApplySettingsFromManager;
            ApplySettingsFromManager();
            Position = new Vector3(CameraOffsetX, 1.5f, 0.0f);
        }
        else
        {
            CameraOffsetX = 0.0f;
            Position = new Vector3(0f, 1.5f, 0.0f);
        }

        _pitch = -12f * (Mathf.Pi / 180f); // Initial pitch ~-12°
    }

    public override void _ExitTree()
    {
        if (_settingsManager != null)
        {
            _settingsManager.SettingsChanged -= ApplySettingsFromManager;
        }
    }

    private void ApplySettingsFromManager()
    {
        if (_settingsManager == null) return;

        MouseSensitivity = _settingsManager.MouseSensitivity;
        InvertMouseX = _settingsManager.InvertMouseX;
        InvertMouseY = _settingsManager.InvertMouseY;
        CameraOffsetX = _settingsManager.CameraOffsetX;
        ApplyCameraOffset();
    }

    public void ApplyCameraOffset()
    {
        Position = new Vector3(CameraOffsetX, Position.Y, Position.Z);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsGameplayActive) return;

        if (@event is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Right)
                _rightMouseHeld = mb.Pressed;
            else if (mb.ButtonIndex == MouseButton.WheelUp && mb.Pressed)
                _targetZoom = Mathf.Clamp(_targetZoom - ZoomStep, MinZoom, MaxZoom);
            else if (mb.ButtonIndex == MouseButton.WheelDown && mb.Pressed)
                _targetZoom = Mathf.Clamp(_targetZoom + ZoomStep, MinZoom, MaxZoom);

            // Capture and hide cursor while dragging RMB (LMB is reserved for shooting)
            Input.MouseMode = _rightMouseHeld ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        }

        if (@event is InputEventMouseMotion motion && _rightMouseHeld)
        {
            // Only process look when avatar is visible (not locked during intro or with sheet open).
            if (InputLocked == false)
            {
                float yawSign = InvertMouseX ? 1f : -1f;
                float pitchSign = InvertMouseY ? 1f : -1f;
                _yaw += motion.Relative.X * MouseSensitivity * yawSign;
                _pitch = Mathf.Clamp(
                    _pitch + motion.Relative.Y * MouseSensitivity * pitchSign,
                    Mathf.DegToRad(MinPitchDegrees),
                    Mathf.DegToRad(MaxPitchDegrees)
                );
            }
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        SpringLength = Mathf.Lerp(SpringLength, _targetZoom, dt * ZoomLerpSpeed);

        if (!IsGameplayActive) return;

        if (_rightMouseHeld && PlayerBody != null)
        {
            PlayerBody.GlobalRotation = new Vector3(0f, _yaw, 0f);
        }

        // Rotate the SpringArm3D rig directly so Camera3D orbits around shoulder height
        GlobalRotation = new Vector3(_pitch, _yaw, 0f);

        // Optional subtle trauma-based screen shake for high-intensity GM mood spikes.
        if (Camera != null)
        {
            if (_shakeTrauma > 0.001f)
            {
                _shakePhase += dt * 42f;
                float mag = _shakeTrauma * _shakeTrauma * 0.14f;
                Camera.HOffset = Mathf.Sin(_shakePhase) * mag;
                Camera.VOffset = Mathf.Cos(_shakePhase * 1.37f) * mag * 0.7f;
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - dt * 2.8f);
            }
            else if (Camera.HOffset != 0f || Camera.VOffset != 0f)
            {
                Camera.HOffset = 0f;
                Camera.VOffset = 0f;
            }
        }
    }

    /// <summary>Subtle trauma-based camera shake triggered only on high-excitement/annoyance mood spikes.</summary>
    public void AddMoodShake(float intensity)
    {
        if (AudioManager.Instance != null && AudioManager.Instance.MoodJuiceMuted)
            return;
        _shakeTrauma = Mathf.Clamp(_shakeTrauma + Mathf.Clamp(intensity, 0f, 1f), 0f, 1f);
    }

    /// <summary>
    /// Safely retargets the shared camera rig onto a new active CharacterBody3D,
    /// syncing yaw cleanly while preserving zoom and mouse-capture state.
    /// </summary>
    public float TargetZoom => _targetZoom;

    /// <summary>
    /// Applies ControlProfile zoom/pitch/target-height limits without overwriting
    /// the player's saved SettingsManager CameraOffsetX.
    /// </summary>
    public void ApplyProfileLimits(
        float minZoom,
        float maxZoom,
        float defaultZoom,
        float targetOffsetY,
        float minPitchDeg,
        float maxPitchDeg)
    {
        MinZoom = Mathf.Max(0.5f, minZoom);
        MaxZoom = Mathf.Max(MinZoom + 1.0f, maxZoom);
        MinPitchDegrees = minPitchDeg;
        MaxPitchDegrees = maxPitchDeg;
        _targetZoom = Mathf.Clamp(defaultZoom, MinZoom, MaxZoom);
        SpringLength = _targetZoom;
        Position = new Vector3(CameraOffsetX, targetOffsetY, Position.Z);
    }

    public void RetargetBody(CharacterBody3D nextBody)
    {
        if (nextBody == null || !IsInstanceValid(nextBody))
            return;

        PlayerBody = nextBody;
        _yaw = nextBody.GlobalRotation.Y;

        if (GetParent() != nextBody)
        {
            GetParent()?.RemoveChild(this);
            nextBody.AddChild(this);
            Position = new Vector3(CameraOffsetX, 1.5f, 0.0f);
        }

        if (Camera != null && IsInstanceValid(Camera))
            Camera.Current = true;
    }

    public void AddYaw(float deltaYaw)
    {
        if (!_leftMouseHeld)
        {
            _yaw += deltaYaw;
        }
    }

    // Helper for your Player movement script: true when holding LMB + RMB together
    public bool IsMouseRunningForward() => IsGameplayActive && _leftMouseHeld && _rightMouseHeld;
}