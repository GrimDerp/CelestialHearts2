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
    private float _entryHeat;
    private Vector3 _shockwaveBaseScale = Vector3.One;
    private readonly System.Collections.Generic.List<ShaderMaterial> _heatMaterials = new();

    /// <summary>Trigger re-entry visual effects (shaders, particles).</summary>
    private void TriggerReEntryEffects()
    {
        GD.Print("[Ship] Re-entry at Y=" + GlobalPosition.Y);
        CollectHeatMaterials(this);
        _entryHeat = 0.25f;
        ApplyEntryHeat(_entryHeat);

        if (ThrusterPlumeNode != null && IsInstanceValid(ThrusterPlumeNode))
            ThrusterPlumeNode.Visible = true;
        if (ThrusterParticles != null && IsInstanceValid(ThrusterParticles))
        {
            ThrusterParticles.AmountRatio = 0.55f;
            ThrusterParticles.SpeedScale = 1.15f;
            ThrusterParticles.Emitting = true;
        }
    }

    private void CollectHeatMaterials(Node root)
    {
        _heatMaterials.Clear();
        CollectHeatMaterialsRecursive(root);
    }

    private void CollectHeatMaterialsRecursive(Node node)
    {
        if (node is GeometryInstance3D gi)
        {
            TryAddHeatMaterial(gi.MaterialOverride);
            if (gi is MeshInstance3D mi && mi.Mesh != null)
            {
                int surfCount = mi.Mesh.GetSurfaceCount();
                for (int s = 0; s < surfCount; s++)
                    TryAddHeatMaterial(mi.GetActiveMaterial(s));
            }
        }
        for (int i = 0; i < node.GetChildCount(); i++)
            CollectHeatMaterialsRecursive(node.GetChild(i));
    }

    private void TryAddHeatMaterial(Material mat)
    {
        if (mat is ShaderMaterial sm && sm.Shader != null && !_heatMaterials.Contains(sm))
        {
            var code = sm.Shader.Code;
            if (!string.IsNullOrEmpty(code) && code.Contains("entry_heat"))
                _heatMaterials.Add(sm);
        }
    }

    private void ApplyEntryHeat(float heat)
    {
        float clamped = Mathf.Clamp(heat, 0f, 1f);
        for (int i = 0; i < _heatMaterials.Count; i++)
        {
            var sm = _heatMaterials[i];
            if (sm != null && IsInstanceValid(sm))
                sm.SetShaderParameter("entry_heat", clamped);
        }
    }

    public override void _Ready()
    {
        Vector3 pos = GlobalPosition;
        pos.Y = StartY;
        GlobalPosition = pos;
        RotationDegrees = new Vector3(EntryPitchDegrees, RotationDegrees.Y, 0f);

        if (ShockwaveQuad != null && IsInstanceValid(ShockwaveQuad))
            _shockwaveBaseScale = ShockwaveQuad.Scale;

        CollectHeatMaterials(this);
        ApplyEntryHeat(0f);

        if (ThrusterPlumeNode != null) ThrusterPlumeNode.Visible = false;
        if (ThrusterParticles != null) ThrusterParticles.Emitting = false;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (_hasLanded)
        {
            // Cool entry_heat quickly after touchdown.
            if (_entryHeat > 0.001f)
            {
                _entryHeat = Mathf.MoveToward(_entryHeat, 0f, dt * 1.4f);
                ApplyEntryHeat(_entryHeat);
            }
            return;
        }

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

            if (_reEntryTriggered)
            {
                float span = Mathf.Max(1f, SkyboxEntryY - RetroBurnStartY);
                float progress = Mathf.Clamp((SkyboxEntryY - GlobalPosition.Y) / span, 0f, 1f);
                _entryHeat = Mathf.Lerp(0.25f, 0.92f, progress);
                ApplyEntryHeat(_entryHeat);
            }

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

            _entryHeat = Mathf.Lerp(1.0f, 0.45f, eased);
            ApplyEntryHeat(_entryHeat);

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
        _entryHeat = 1.0f;
        ApplyEntryHeat(_entryHeat);

        if (ThrusterPlumeNode != null && IsInstanceValid(ThrusterPlumeNode))
            ThrusterPlumeNode.Visible = true;
        if (ThrusterParticles != null && IsInstanceValid(ThrusterParticles))
        {
            ThrusterParticles.AmountRatio = 1.0f;
            ThrusterParticles.SpeedScale = 2.2f;
            ThrusterParticles.Emitting = true;
        }

        // Big initial thruster ignition kick on the camera
        CameraRig?.TriggerShake(0.35f, 0.25f);
    }

    private void CompleteLanding()
    {
        _hasLanded = true;
        if (ThrusterPlumeNode != null && IsInstanceValid(ThrusterPlumeNode))
            ThrusterPlumeNode.Visible = false;
        if (ThrusterParticles != null && IsInstanceValid(ThrusterParticles))
            ThrusterParticles.Emitting = false;

        if (ShockwaveQuad != null && IsInstanceValid(ShockwaveQuad))
        {
            ShockwaveQuad.Visible = true;
            ShockwaveQuad.Scale = _shockwaveBaseScale * 0.5f;
            var pulse = CreateTween();
            pulse.TweenProperty(ShockwaveQuad, "scale", _shockwaveBaseScale * 2.15f, 0.28f)
                .SetTrans(Tween.TransitionType.Quad)
                .SetEase(Tween.EaseType.Out);
        }

        if (LandingDustRing != null && IsInstanceValid(LandingDustRing))
        {
            LandingDustRing.Restart();
            LandingDustRing.Emitting = true;
        }

        CameraRig?.OnShipLanded(ShockwaveQuad, LandingDustRing);
    }
}