// Drop-in path: res://scripts/CubeController.cs
// CelestialHearts2 — Godot 4.7.2 C# (.NET 8), zero extra NuGet packages.

using Godot;
using System;
using CelestialHearts2.Systems.Combat;
using CelestialHearts2.Systems.MarchingHex;

namespace CelestialHearts2.Scripts;

/// <summary>
/// CharacterBody3D controller for PlayerAvatar operating at 1 world unit = 1 meter.
/// Moves cleanly across the marching-hex surface, tracks the current HexCoord,
/// relays lightweight StarLight.EmitAction signals on hex crossings, and drives a
/// Rubik-style cube pulse/rotation on the assigned visual mesh when moving.
/// </summary>
[GlobalClass]
public partial class CubeController : CharacterBody3D
{
    [Signal]
    public delegate void HexChangedEventHandler(int previousQ, int previousR, int nextQ, int nextR);

    [Signal]
    public delegate void StarLightEmitActionEventHandler(string actionName, int q, int r, Vector3 worldPos);

    [ExportGroup("Movement (1 world unit = 1 meter)")]
    [Export] public float MoveSpeedMetersPerSec { get; set; } = 6.5f;
    [Export] public float Acceleration { get; set; } = 24.0f;
    [Export] public float Deceleration { get; set; } = 28.0f;
    [Export] public float Gravity { get; set; } = 20.0f;
    [Export] public float JumpVelocity { get; set; } = 7.5f;
    [Export] public float HexRadiusMeters { get; set; } = HexCoord.DefaultRadiusMeters;

    [ExportGroup("Input Actions")]
    [Export] public string MoveLeftAction { get; set; } = "move_left";
    [Export] public string MoveRightAction { get; set; } = "move_right";
    [Export] public string MoveForwardAction { get; set; } = "move_forward";
    [Export] public string MoveBackAction { get; set; } = "move_back";
    [Export] public string JumpAction { get; set; } = "ui_accept";

    [ExportGroup("Rubik Cube Visual Feedback")]
    [Export] public NodePath CubeVisualPath { get; set; } = new();
    [Export] public float PulseAmplitude { get; set; } = 0.08f;
    [Export] public float PulseFrequencyHz { get; set; } = 3.2f;
    [Export] public float SpinSpeedRadians { get; set; } = 2.6f;
    [Export] public bool AlignToSurfaceNormal { get; set; } = true;
    [Export] public NodePath HexFieldPath { get; set; } = new();
    [Export] public float AvatarHalfHeight { get; set; } = 0.8f;

    public HexCoord CurrentHex { get; private set; }
    public bool IsMoving { get; private set; }

    /// <summary>
    /// Optional direct hook for StarLight.EmitAction(action, payload).
    /// </summary>
    public Action<string, Vector3, HexCoord>? StarLightActionSink { get; set; }

    private Node3D? _cubeVisual;
    private MarchingHexField? _hexField;
    private BusterEmitter? _buster;
    private Vector3 _baseVisualScale = Vector3.One;
    private float _pulsePhase;

    public BusterEmitter? Buster => _buster;
    public event Action<ShotFiredEvent>? ShotFired;
    public event Action? AltFirePressed;
    public event Action? GrenadePressed;

    public override void _Ready()
    {
        if (!CubeVisualPath.IsEmpty)
        {
            _cubeVisual = GetNodeOrNull<Node3D>(CubeVisualPath);
        }
        else
        {
            _cubeVisual = GetNodeOrNull<Node3D>("CubeVisual");
        }

        if (_cubeVisual is not null)
        {
            _baseVisualScale = _cubeVisual.Scale;
        }

        if (!HexFieldPath.IsEmpty)
            _hexField = GetNodeOrNull<MarchingHexField>(HexFieldPath);
        else
            _hexField = GetParent()?.GetNodeOrNull<MarchingHexField>("MarchingHexField");

        CurrentHex = HexCoord.FromWorld(GlobalPosition, HexRadiusMeters);
        if (_hexField is not null)
        {
            float hexY = _hexField.SampleHexHeight(CurrentHex);
            GlobalPosition = new Vector3(GlobalPosition.X, hexY + AvatarHalfHeight + 0.5f, GlobalPosition.Z);
        }

        _buster = GetNodeOrNull<BusterEmitter>("BusterEmitter");
        if (_buster == null)
        {
            _buster = new BusterEmitter
            {
                Name = "BusterEmitter",
                MuzzleForwardOffset = 0.95f,
                MuzzleHeightOffset = AvatarHalfHeight
            };
            AddChild(_buster);
        }
        _buster.ShotFired += evt => ShotFired?.Invoke(evt);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector2 input = ReadMoveInput();

        // Camera-relative movement so turning the camera turns forward/strafe direction cleanly.
        Vector3 wishDir;
        Camera3D? cam = GetViewport()?.GetCamera3D();
        if (cam != null && IsInstanceValid(cam))
        {
            Vector3 fwd = -cam.GlobalBasis.Z;
            fwd.Y = 0f;
            Vector3 right = cam.GlobalBasis.X;
            right.Y = 0f;
            fwd = fwd.LengthSquared() > 1e-6f ? fwd.Normalized() : Vector3.Forward;
            right = right.LengthSquared() > 1e-6f ? right.Normalized() : Vector3.Right;
            wishDir = right * input.X + fwd * input.Y;
        }
        else
        {
            wishDir = new(input.X, 0f, -input.Y);
        }

        if (wishDir.LengthSquared() > 1f)
        {
            wishDir = wishDir.Normalized();
        }

        // Smoothly yaw-align cube body toward movement direction.
        if (wishDir.LengthSquared() > 0.01f)
        {
            float targetYaw = Mathf.Atan2(-wishDir.X, -wishDir.Z);
            float nextYaw = Mathf.LerpAngle(Rotation.Y, targetYaw, Mathf.Clamp(dt * 10f, 0f, 1f));
            Rotation = new Vector3(Rotation.X, nextYaw, Rotation.Z);
        }

        Vector3 vel = Velocity;
        Vector3 targetHoriz = wishDir * MoveSpeedMetersPerSec;
        float accel = wishDir.LengthSquared() > 0.001f ? Acceleration : Deceleration;

        vel.X = Mathf.MoveToward(vel.X, targetHoriz.X, accel * dt);
        vel.Z = Mathf.MoveToward(vel.Z, targetHoriz.Z, accel * dt);

        if (IsOnFloor())
        {
            if (InputMap.HasAction(JumpAction) && Input.IsActionJustPressed(JumpAction))
            {
                vel.Y = JumpVelocity;
            }
            else if (vel.Y < 0f)
            {
                vel.Y = 0f;
            }
        }
        else
        {
            vel.Y -= Gravity * dt;
        }

        Velocity = vel;
        MoveAndSlide();
        Game.RecordObstacleHit(this);

        // Lightweight fall-through clamp: snap cleanly above current hex surface if >5m below.
        if (_hexField is not null)
        {
            float hexY = _hexField.SampleHexHeightAtWorld(GlobalPosition);
            if (GlobalPosition.Y < hexY - 5.0f)
            {
                GlobalPosition = new Vector3(GlobalPosition.X, hexY + AvatarHalfHeight + 0.5f, GlobalPosition.Z);
                if (Velocity.Y < 0f)
                    Velocity = new Vector3(Velocity.X, 0f, Velocity.Z);
            }
        }

        Vector3 horizVel = new(Velocity.X, 0f, Velocity.Z);
        IsMoving = horizVel.LengthSquared() > 0.04f;

        TrackHexCrossing();
        UpdateCubeVisual(dt, horizVel);
    }

    private void TrackHexCrossing()
    {
        HexCoord nextHex = HexCoord.FromWorld(GlobalPosition, HexRadiusMeters);
        if (nextHex == CurrentHex)
        {
            return;
        }

        HexCoord prevHex = CurrentHex;
        CurrentHex = nextHex;

        EmitSignal(SignalName.HexChanged, prevHex.Q, prevHex.R, nextHex.Q, nextHex.R);
        EmitSignal(SignalName.StarLightEmitAction, "avatar.hex_crossed", nextHex.Q, nextHex.R, GlobalPosition);
        StarLightActionSink?.Invoke("avatar.hex_crossed", GlobalPosition, nextHex);
    }

    private void UpdateCubeVisual(float dt, Vector3 horizVel)
    {
        if (_cubeVisual is null || !IsInstanceValid(_cubeVisual))
        {
            return;
        }

        if (IsMoving)
        {
            float speedNorm = Mathf.Clamp(horizVel.Length() / Mathf.Max(MoveSpeedMetersPerSec, 0.01f), 0f, 1.5f);
            _pulsePhase += dt * PulseFrequencyHz * Mathf.Tau;

            float pulse = 1f + Mathf.Sin(_pulsePhase) * PulseAmplitude * speedNorm;
            _cubeVisual.Scale = _baseVisualScale * new Vector3(pulse, 2f - pulse, pulse);

            // Roll/twist cue reminiscent of a Rubik layer shifting as the avatar traverses hexes.
            Vector3 rollAxis = Vector3.Up.Cross(horizVel.Normalized());
            if (rollAxis.LengthSquared() > 1e-4f)
            {
                _cubeVisual.Rotate(rollAxis.Normalized(), SpinSpeedRadians * speedNorm * dt);
            }
            else
            {
                _cubeVisual.RotateY(SpinSpeedRadians * 0.5f * dt);
            }
        }
        else
        {
            _cubeVisual.Scale = _cubeVisual.Scale.Lerp(_baseVisualScale, Mathf.Clamp(dt * 10f, 0f, 1f));
        }

        if (AlignToSurfaceNormal && IsOnFloor())
        {
            Vector3 floorNormal = GetFloorNormal();
            if (floorNormal.LengthSquared() > 0.5f)
            {
                Vector3 up = _cubeVisual.GlobalTransform.Basis.Y.Lerp(floorNormal, Mathf.Clamp(dt * 8f, 0f, 1f)).Normalized();
                Vector3 right = up.Cross(_cubeVisual.GlobalTransform.Basis.Z);
                if (right.LengthSquared() > 1e-5f)
                {
                    right = right.Normalized();
                    Vector3 forward = right.Cross(up).Normalized();
                    _cubeVisual.GlobalBasis = new Basis(right, up, forward);
                }
            }
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("shoot"))
            PlayerShoot();
        else if (@event.IsActionPressed("alt_fire"))
            PlayerAltFire();
        else if (@event.IsActionPressed("grenade"))
            PlayerGrenade();
    }

    /// <summary>Extensible shoot entry point shared across all cube/ship controllers.</summary>
    public bool PlayerShoot(Vector3? directionOverride = null, ShotConfig? configOverride = null) =>
        _buster != null && _buster.TryShoot(configOverride ?? _buster.ActiveConfig, directionOverride);

    public bool PlayerAltFire()
    {
        AltFirePressed?.Invoke();
        return false;
    }

    public bool PlayerGrenade()
    {
        GrenadePressed?.Invoke();
        return false;
    }

    private Vector2 ReadMoveInput()
    {
        float x = 0f;
        float y = 0f;
        if (InputMap.HasAction(MoveLeftAction) && Input.IsActionPressed(MoveLeftAction)) x -= 1f;
        if (InputMap.HasAction(MoveRightAction) && Input.IsActionPressed(MoveRightAction)) x += 1f;
        if (InputMap.HasAction(MoveBackAction) && Input.IsActionPressed(MoveBackAction)) y -= 1f;
        if (InputMap.HasAction(MoveForwardAction) && Input.IsActionPressed(MoveForwardAction)) y += 1f;
        return new Vector2(x, y);
    }
}