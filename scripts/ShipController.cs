// Drop-in path: res://scripts/ShipController.cs
// CelestialHearts2 — Godot 4.7.2 C# (.NET 8), zero extra NuGet packages.

using Godot;
using System;
using CelestialHearts2.Systems.Combat;

namespace CelestialHearts2.Scripts;

public enum ShipFlightMode
{
    SurfaceHover,
    Cruise,
    ThrusterBoost,
    Docked
}

/// <summary>
/// M3 evolution seam wrapping a legacy MmoPlayerController (capsule avatar) so existing
/// scene links stay intact while exposing flight-mode hooks and StarLight event relays.
/// If MmoPlayerController is in scope and non-sealed, you may optionally switch the base
/// class from CharacterBody3D to MmoPlayerController directly.
/// </summary>
[GlobalClass]
public partial class ShipController : CharacterBody3D
{
    [Signal]
    public delegate void FlightModeChangedEventHandler(int previousMode, int nextMode);

    [Signal]
    public delegate void ThrusterPulseEventHandler(Vector3 impulseDirection, float normalizedThrottle);

    [Signal]
    public delegate void StarLightActionRequestedEventHandler(string actionName, Vector3 worldPosition);

    [ExportGroup("Legacy Compatibility")]
    [Export] public NodePath LegacyControllerPath { get; set; } = new();
    [Export] public bool MirrorLegacyTransform { get; set; } = true;

    [ExportGroup("Flight & Thruster Tuning (1 unit = 1m)")]
    [Export] public float BaseHoverSpeed { get; set; } = 8.0f;
    [Export] public float CruiseSpeed { get; set; } = 16.0f;
    [Export] public float BoostMultiplier { get; set; } = 1.75f;
    [Export] public float Acceleration { get; set; } = 18.0f;
    [Export] public float Gravity { get; set; } = 18.0f;

    [ExportGroup("M3 Visual & StarLight Hooks")]
    [Export] public NodePath VisualRootPath { get; set; } = new();
    [Export] public string MoveLeftAction { get; set; } = "move_left";
    [Export] public string MoveRightAction { get; set; } = "move_right";
    [Export] public string MoveForwardAction { get; set; } = "move_forward";
    [Export] public string MoveBackAction { get; set; } = "move_back";
    [Export] public string BoostAction { get; set; } = "sprint";

    public ShipFlightMode CurrentMode { get; private set; } = ShipFlightMode.SurfaceHover;

    private Node3D? _legacyController;
    private Node3D? _visualRoot;
    private BusterEmitter? _buster;

    public BusterEmitter? Buster => _buster;
    public event Action<ShotFiredEvent>? ShotFired;
    public event Action? AltFirePressed;
    public event Action? GrenadePressed;

    /// <summary>
    /// Optional StarLight event sink (bind to StarLight.EmitAction in bootstrap or scene setup).
    /// </summary>
    public Action<string, Vector3>? StarLightEmitter { get; set; }

    public override void _Ready()
    {
        if (!LegacyControllerPath.IsEmpty)
        {
            _legacyController = GetNodeOrNull<Node3D>(LegacyControllerPath);
        }

        if (!VisualRootPath.IsEmpty)
        {
            _visualRoot = GetNodeOrNull<Node3D>(VisualRootPath);
        }

        _buster = GetNodeOrNull<BusterEmitter>("BusterEmitter");
        if (_buster == null)
        {
            _buster = new BusterEmitter
            {
                Name = "BusterEmitter",
                MuzzleForwardOffset = 1.25f,
                MuzzleHeightOffset = 0.6f
            };
            AddChild(_buster);
        }
        _buster.ShotFired += evt => ShotFired?.Invoke(evt);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        if (MirrorLegacyTransform && _legacyController is not null && IsInstanceValid(_legacyController))
        {
            GlobalTransform = _legacyController.GlobalTransform;
            OnAfterLegacySync(dt);
            return;
        }

        Vector2 input = ReadMoveInput();
        bool boosting = InputMap.HasAction(BoostAction) && Input.IsActionPressed(BoostAction);
        UpdateFlightMode(input, boosting);

        Vector3 forward = -GlobalTransform.Basis.Z;
        Vector3 right = GlobalTransform.Basis.X;
        forward.Y = 0f;
        right.Y = 0f;
        forward = forward.LengthSquared() > 1e-6f ? forward.Normalized() : Vector3.Forward;
        right = right.LengthSquared() > 1e-6f ? right.Normalized() : Vector3.Right;

        Vector3 desiredDir = (right * input.X + forward * input.Y);
        if (desiredDir.LengthSquared() > 1f)
        {
            desiredDir = desiredDir.Normalized();
        }

        float targetSpeed = ComputeTargetSpeed(boosting);
        Vector3 velocity = Velocity;
        Vector3 horizontalTarget = desiredDir * targetSpeed;

        velocity.X = Mathf.MoveToward(velocity.X, horizontalTarget.X, Acceleration * dt);
        velocity.Z = Mathf.MoveToward(velocity.Z, horizontalTarget.Z, Acceleration * dt);

        if (CurrentMode == ShipFlightMode.SurfaceHover || CurrentMode == ShipFlightMode.Docked)
        {
            velocity.Y = IsOnFloor() ? 0f : velocity.Y - Gravity * dt;
        }

        Velocity = velocity;
        MoveAndSlide();
        Game.RecordObstacleHit(this);

        if (boosting && desiredDir.LengthSquared() > 0.01f)
        {
            EmitSignal(SignalName.ThrusterPulse, desiredDir, 1.0f);
            EmitStarLightEvent("ship.thruster_boost", GlobalPosition);
        }

        OnPostPhysicsStep(dt, desiredDir, boosting);
    }

    public void SetFlightMode(ShipFlightMode nextMode)
    {
        if (CurrentMode == nextMode)
        {
            return;
        }

        ShipFlightMode previous = CurrentMode;
        CurrentMode = nextMode;
        EmitSignal(SignalName.FlightModeChanged, (int)previous, (int)nextMode);
        EmitStarLightEvent($"ship.mode.{nextMode}", GlobalPosition);
        OnFlightModeChanged(previous, nextMode);
    }

    protected void EmitStarLightEvent(string actionName, Vector3 worldPos)
    {
        EmitSignal(SignalName.StarLightActionRequested, actionName, worldPos);
        StarLightEmitter?.Invoke(actionName, worldPos);
    }

    private Vector2 ReadMoveInput()
    {
        float x = ReadAxis(MoveLeftAction, MoveRightAction);
        float y = ReadAxis(MoveBackAction, MoveForwardAction);
        return new Vector2(x, y);
    }

    private static float ReadAxis(string negativeAction, string positiveAction)
    {
        float value = 0f;
        if (InputMap.HasAction(negativeAction) && Input.IsActionPressed(negativeAction)) value -= 1f;
        if (InputMap.HasAction(positiveAction) && Input.IsActionPressed(positiveAction)) value += 1f;
        return value;
    }

    private void UpdateFlightMode(Vector2 input, bool boosting)
    {
        if (CurrentMode == ShipFlightMode.Docked)
        {
            return;
        }

        if (boosting && input.LengthSquared() > 0.01f)
        {
            SetFlightMode(ShipFlightMode.ThrusterBoost);
        }
        else if (input.LengthSquared() > 0.01f)
        {
            SetFlightMode(ShipFlightMode.Cruise);
        }
        else
        {
            SetFlightMode(ShipFlightMode.SurfaceHover);
        }
    }

    private float ComputeTargetSpeed(bool boosting)
    {
        return CurrentMode switch
        {
            ShipFlightMode.Docked => 0f,
            ShipFlightMode.ThrusterBoost => CruiseSpeed * BoostMultiplier,
            ShipFlightMode.Cruise => CruiseSpeed,
            _ => boosting ? BaseHoverSpeed * BoostMultiplier : BaseHoverSpeed
        };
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

    /// <summary>Extensible shoot entry point shared across all ship controllers.</summary>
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

    // M3 Extension Seams
    protected virtual void OnAfterLegacySync(float delta) { }
    protected virtual void OnPostPhysicsStep(float delta, Vector3 desiredDirection, bool boosting) { }
    protected virtual void OnFlightModeChanged(ShipFlightMode previous, ShipFlightMode next)
    {
        if (_visualRoot is not null && IsInstanceValid(_visualRoot))
        {
            // Hook for thruster glow / chassis animation state transitions.
        }
    }
}