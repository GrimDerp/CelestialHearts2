using Godot;

/// <summary>
/// Data-driven movement, collider, camera, and combat preset applied to the single
/// runtime MmoPlayerController. Keeps humanoid physics at 1:1 world units (1m/yd)
/// while scaling ship hulls and cube rigs cleanly via collider + camera distance.
/// </summary>
public sealed record ControlProfile(
    Game.ActiveControlMode Mode,
    string DisplayName,
    // Motion
    float RunSpeed,
    float BackpedalMultiplier,
    float KeyboardTurnSpeed,
    float Acceleration,
    float Deceleration,
    float JumpVelocity,
    float GravityScale,
    float HoverHeight,
    bool CanFly,
    float BoostMultiplier,
    // Feel
    float PulseAmplitude,
    float PulseFrequencyHz,
    float SpinSpeedRadians,
    bool AlignToSurfaceNormal,
    // Collider (bottom anchored at local Y = 0)
    float ColliderHalfHeight,
    float ColliderRadius,
    float VisualScale,
    // Camera
    float MinZoom,
    float MaxZoom,
    float DefaultZoom,
    float TargetOffsetY,
    float MinPitchDegrees,
    float MaxPitchDegrees,
    // Combat
    float MuzzleForwardOffset,
    float MuzzleHeightOffset)
{
    public static ControlProfile HumanoidPreset() => new(
        Mode: Game.ActiveControlMode.Humanoid,
        DisplayName: "Humanoid",
        RunSpeed: 6.9f, // Base walk speed; Shift sprint = 2x (13.8 base, 41.4 with Chrono-Strider Greaves 3x)
        BackpedalMultiplier: 0.69f,
        KeyboardTurnSpeed: 2.6f,
        Acceleration: 60.0f,
        Deceleration: 60.0f,
        JumpVelocity: 17.0f,
        GravityScale: 1.0f,
        HoverHeight: 0.0f,
        CanFly: false,
        BoostMultiplier: 2.0f,
        PulseAmplitude: 0.0f,
        PulseFrequencyHz: 0.0f,
        SpinSpeedRadians: 0.0f,
        AlignToSurfaceNormal: false,
        ColliderHalfHeight: 0.95f,
        ColliderRadius: 0.45f,
        VisualScale: 1.0f,
        MinZoom: 1.2f,
        MaxZoom: 20.0f,
        DefaultZoom: 5.5f,
        TargetOffsetY: 1.5f,
        MinPitchDegrees: -75.0f,
        MaxPitchDegrees: 65.0f,
        MuzzleForwardOffset: 0.85f,
        MuzzleHeightOffset: 1.1f);

    public static ControlProfile ShipCapsulePreset(float partScaleBonus = 0.0f)
    {
        float scale = 1.0f + Mathf.Max(0.0f, partScaleBonus);
        return new ControlProfile(
            Mode: Game.ActiveControlMode.ShipCapsule,
            DisplayName: "Ship Capsule",
            RunSpeed: 16.0f,
            BackpedalMultiplier: 0.72f,
            KeyboardTurnSpeed: 2.1f,
            Acceleration: 24.0f,
            Deceleration: 18.0f,
            JumpVelocity: 25.5f, // 1.5x base vertical lift (still works with double-jump item)
            GravityScale: 0.65f,
            HoverHeight: 1.35f * scale,
            CanFly: true,
            BoostMultiplier: 1.75f,
            PulseAmplitude: 0.0f,
            PulseFrequencyHz: 0.0f,
            SpinSpeedRadians: 0.0f,
            AlignToSurfaceNormal: false,
            ColliderHalfHeight: 1.25f * scale,
            ColliderRadius: 0.95f * scale,
            VisualScale: scale,
            MinZoom: 3.5f * scale,
            MaxZoom: 32.0f * scale,
            DefaultZoom: 11.0f * scale,
            TargetOffsetY: 2.1f * scale,
            MinPitchDegrees: -70.0f,
            MaxPitchDegrees: 60.0f,
            MuzzleForwardOffset: 1.65f * scale,
            MuzzleHeightOffset: 0.95f * scale);
    }

    public static ControlProfile CubePreset() => new(
        Mode: Game.ActiveControlMode.Cube,
        DisplayName: "Cube Rig",
        RunSpeed: 6.5f,
        BackpedalMultiplier: 0.85f,
        KeyboardTurnSpeed: 3.0f,
        Acceleration: 24.0f,
        Deceleration: 28.0f,
        JumpVelocity: 7.5f,
        GravityScale: 1.0f,
        HoverHeight: 0.0f,
        CanFly: false,
        BoostMultiplier: 1.25f,
        PulseAmplitude: 0.08f,
        PulseFrequencyHz: 3.2f,
        SpinSpeedRadians: 2.6f,
        AlignToSurfaceNormal: true,
        ColliderHalfHeight: 0.80f,
        ColliderRadius: 0.80f,
        VisualScale: 1.0f,
        MinZoom: 2.0f,
        MaxZoom: 22.0f,
        DefaultZoom: 7.0f,
        TargetOffsetY: 1.35f,
        MinPitchDegrees: -75.0f,
        MaxPitchDegrees: 65.0f,
        MuzzleForwardOffset: 1.05f,
        MuzzleHeightOffset: 0.80f);
}
