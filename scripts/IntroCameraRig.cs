using Godot;

public partial class IntroCameraRig : Camera3D
{
    public enum CameraPhase
    {
        OrbitIdle,
        TrackReentry,
        LandingImpact,
        SwoopToPlayer,
        OverShoulderGameplay
    }

    [Export] public CameraPhase CurrentPhase { get; private set; } = CameraPhase.OrbitIdle;

    [ExportGroup("Orbit Settings")]
    [Export] public Vector3 OrbitCenter = new Vector3(0f, 100f, 0f); // ~100u up
    [Export] public float OrbitRadius = 10f;                           // 20u diameter
    [Export] public float OrbitAngularSpeed = 0.35f;

    [ExportGroup("Sequence Thresholds")]
    [Export] public float SkyboxBreakY = 500f;
    [Export] public Node3D ShipNode;
    [Export] public PackedScene PlayerScene;
    [Export] public Marker3D PlayerSpawnPoint;

    private float _orbitAngle;
    private float _shakeTimer;
    private float _shakeIntensity;
    private Node3D _spawnedPlayer;
    private Marker3D _shoulderTarget;
    private Marker3D _lookTarget;

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        switch (CurrentPhase)
        {
            case CameraPhase.OrbitIdle:
                UpdateOrbitIdle(dt);
                break;
            case CameraPhase.TrackReentry:
                UpdateTrackReentry(dt);
                break;
            case CameraPhase.LandingImpact:
                UpdateLandingImpact(dt);
                break;
            case CameraPhase.SwoopToPlayer:
                UpdateSwoopToPlayer(dt);
                break;
            case CameraPhase.OverShoulderGameplay:
                UpdateGameplayFollow(dt);
                break;
        }

        ApplyCameraShake(dt);
    }

    private void UpdateOrbitIdle(float dt)
    {
        _orbitAngle += OrbitAngularSpeed * dt;
        Vector3 offset = new Vector3(
            Mathf.Cos(_orbitAngle) * OrbitRadius,
            0f,
            Mathf.Sin(_orbitAngle) * OrbitRadius
        );

        GlobalPosition = OrbitCenter + offset;
        LookAt(OrbitCenter + new Vector3(0f, 45f, 0f), Vector3.Up);

        if (ShipNode != null && ShipNode.GlobalPosition.Y <= SkyboxBreakY)
        {
            CurrentPhase = CameraPhase.TrackReentry;
        }
    }

    private void UpdateTrackReentry(float dt)
    {
        if (ShipNode == null) return;

        // Frame the descending ship from an elevated heroic angle
        Vector3 desiredPos = ShipNode.GlobalPosition + new Vector3(16f, 10f, 20f);
        GlobalPosition = GlobalPosition.Lerp(desiredPos, dt * 2.5f);
        LookAt(ShipNode.GlobalPosition, Vector3.Up);
    }

    private void UpdateLandingImpact(float dt)
    {
        if (ShipNode == null) return;

        // Low, wide framing to capture the ship and expanding ground shockwave
        Vector3 impactPos = ShipNode.GlobalPosition + new Vector3(11f, 5.5f, 15f);
        GlobalPosition = GlobalPosition.Lerp(impactPos, dt * 4.0f);
        LookAt(ShipNode.GlobalPosition + new Vector3(0f, 1.5f, 0f), Vector3.Up);
    }

    private void UpdateSwoopToPlayer(float dt)
    {
        if (_shoulderTarget == null || _lookTarget == null) return;

        GlobalPosition = GlobalPosition.Lerp(_shoulderTarget.GlobalPosition, dt * 3.2f);

        // Smooth rotational interpolation via Quaternion Slerp
        Transform3D targetXform = GlobalTransform.LookingAt(_lookTarget.GlobalPosition, Vector3.Up);
        Quaternion currentQuat = GlobalTransform.Basis.GetRotationQuaternion();
        Quaternion targetQuat = targetXform.Basis.GetRotationQuaternion();
        GlobalBasis = new Basis(currentQuat.Slerp(targetQuat, dt * 4.5f));

        if (GlobalPosition.DistanceTo(_shoulderTarget.GlobalPosition) < 0.08f)
        {
            GlobalTransform = targetXform;
            CurrentPhase = CameraPhase.OverShoulderGameplay;
        }
    }

    private void UpdateGameplayFollow(float dt)
    {
        if (_shoulderTarget == null || _lookTarget == null) return;

        GlobalPosition = GlobalPosition.Lerp(_shoulderTarget.GlobalPosition, dt * 15.0f);
        LookAt(_lookTarget.GlobalPosition, Vector3.Up);
    }

    // Call this from your Ship's touchdown signal/method
    public async void OnShipLanded(MeshInstance3D shockwaveQuad, GpuParticles3D dustRing)
    {
        CurrentPhase = CameraPhase.LandingImpact;
        TriggerShake(0.4f, 0.35f);

        // 1. Trigger retro dust ring burst
        if (dustRing != null)
        {
            dustRing.Restart();
            dustRing.Emitting = true;
        }

        // 2. Animate ground shockwave shader uniform
        if (shockwaveQuad != null && shockwaveQuad.GetActiveMaterial(0) is ShaderMaterial mat)
        {
            shockwaveQuad.Visible = true;
            Tween waveTween = CreateTween();
            waveTween.TweenMethod(
                Callable.From<float>(val => mat.SetShaderParameter("progress", val)),
                0.0f, 1.0f, 0.85f
            ).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            waveTween.TweenCallback(Callable.From(() => shockwaveQuad.Visible = false));
        }

        // 3. Hold on the smoking ship briefly before spawning the player
        await ToSignal(GetTree().CreateTimer(1.3f), SceneTreeTimer.SignalName.Timeout);

        SpawnPlayerAndStartSwoop();
    }

    private void SpawnPlayerAndStartSwoop()
    {
        if (PlayerScene == null || PlayerSpawnPoint == null) return;

        _spawnedPlayer = PlayerScene.Instantiate<Node3D>();
        GetTree().CurrentScene.AddChild(_spawnedPlayer);
        _spawnedPlayer.GlobalTransform = PlayerSpawnPoint.GlobalTransform;

        // Expects two Marker3D children on the Player scene:
        // "ShoulderCameraAnchor" (e.g., X: 0.75, Y: 1.75, Z: 2.6)
        // "CameraLookTarget" (e.g., X: 0.4, Y: 1.5, Z: -4.0)
        _shoulderTarget = _spawnedPlayer.GetNode<Marker3D>("ShoulderCameraAnchor");
        _lookTarget = _spawnedPlayer.GetNode<Marker3D>("CameraLookTarget");

        CurrentPhase = CameraPhase.SwoopToPlayer;
    }

    public void TriggerShake(float duration, float intensity)
    {
        _shakeTimer = duration;
        _shakeIntensity = intensity;
    }

    private void ApplyCameraShake(float dt)
    {
        if (_shakeTimer <= 0f) return;

        _shakeTimer -= dt;
        float decay = Mathf.Max(0f, _shakeTimer);
        HOffset = (float)GD.RandRange(-1.0, 1.0) * _shakeIntensity * decay;
        VOffset = (float)GD.RandRange(-1.0, 1.0) * _shakeIntensity * decay;

        if (_shakeTimer <= 0f)
        {
            HOffset = 0f;
            VOffset = 0f;
        }
    }
}
