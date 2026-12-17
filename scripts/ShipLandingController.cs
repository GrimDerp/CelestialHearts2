using Godot;

public partial class ShipLandingController : Node3D
{
    [Export] public float StartY = 600f;
    [Export] public float RetroBurnStartY = 50f;
    [Export] public float LandingTargetY = 0f;

    // Skybox entry boundary for re-entry effects
    private const float SkyboxEntryY = 350.0f;

    [Export] public float FreeFallSpeed = 95f;
    [Export] public float RetroBurnDuration = 1.6f;
    [Export] public float EntryPitchDegrees = -35f; // Nose angled down during re-entry

    [ExportGroup("Visuals & Handoff")]
    [Export] public Node3D ThrusterPlumeNode;
    [Export] public GpuParticles3D ThrusterParticles;
    [Export] public IntroCameraRig CameraRig;
    [Export] public MeshInstance3D ShockwaveQuad;
    [Export] public GpuParticles3D LandingDustRing;

    private bool _isRetroBurning;
    private bool _hasLanded;
    private float _burnTimer;
    private float _burnStartY;
    private bool _reEntryTriggered = false;

    /// <summary>Trigger re-entry visual effects (shaders, particles)</summary>
    private void TriggerReEntryEffects()
    {
        GD.Print("[Ship] Re-entry at Y=" + GlobalPosition.Y);
        // TODO: Set shader uniforms for entry_heat, spawn thruster particles
    }

    public override void _Ready()
    {
        Vector3 pos = GlobalPosition;
        pos.Y = StartY;
        GlobalPosition = pos;
        RotationDegrees = new Vector3(EntryPitchDegrees, RotationDegrees.Y, 0f);

        if (ThrusterPlumeNode != null) ThrusterPlumeNode.Visible = false;
        if (ThrusterParticles != null) ThrusterParticles.Emitting = false;
    }

    public override void _Process(double delta)
    {
        if (_hasLanded) return;
        float dt = (float)delta;

        // Check for re-entry boundary crossing (Y=350)
        if (!_reEntryTriggered && GlobalPosition.Y <= SkyboxEntryY)
        {
            TriggerReEntryEffects();
            _reEntryTriggered = true;
        }

        if (!_isRetroBurning)
        {
            // Phase 1: Fast linear free-fall
            Vector3 pos = GlobalPosition;
            pos.Y -= FreeFallSpeed * dt;
            GlobalPosition = pos;

            if (GlobalPosition.Y <= RetroBurnStartY)
            {
                StartRetroBurn();
            }
        }
        else
        {
            // Phase 2: Last 50 units cubic ease-out retro-burn
            _burnTimer += dt;
            float t = Mathf.Clamp(_burnTimer / RetroBurnDuration, 0f, 1f);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // Cubic ease-out

            Vector3 pos = GlobalPosition;
            pos.Y = Mathf.Lerp(_burnStartY, LandingTargetY, eased);
            GlobalPosition = pos;

            // Pitch ship nose back up to horizontal (0 deg) as thrusters arrest descent
            float currentPitch = Mathf.Lerp(EntryPitchDegrees, 0f, eased);
            RotationDegrees = new Vector3(currentPitch, RotationDegrees.Y, 0f);

            // Pulse thruster plume scale for a chunky 16-bit engine roar
            if (ThrusterPlumeNode != null)
            {
                float flicker = 1.0f + (float)GD.RandRange(-0.15, 0.25);
                ThrusterPlumeNode.Scale = new Vector3(flicker, flicker * (1.2f - eased * 0.4f), flicker);
            }

            if (t >= 1f)
            {
                CompleteLanding();
            }
        }
    }

    private void StartRetroBurn()
    {
        _isRetroBurning = true;
        _burnStartY = GlobalPosition.Y;

        if (ThrusterPlumeNode != null) ThrusterPlumeNode.Visible = true;
        if (ThrusterParticles != null) ThrusterParticles.Emitting = true;

        // Big initial thruster ignition kick on the camera
        CameraRig?.TriggerShake(0.35f, 0.25f);
    }

    private void CompleteLanding()
    {
        _hasLanded = true;
        if (ThrusterPlumeNode != null) ThrusterPlumeNode.Visible = false;
        if (ThrusterParticles != null) ThrusterParticles.Emitting = false;

        CameraRig?.OnShipLanded(ShockwaveQuad, LandingDustRing);
    }
}