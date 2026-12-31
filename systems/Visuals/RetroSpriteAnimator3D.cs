using Godot;
using System;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.Visuals;

/// <summary>
/// Crisp Atari/NES Sprite3D animator driven by RetroSprite8x8Forge.
/// Renders inside a controller's visual slot without touching physics or colliders.
/// </summary>
public partial class RetroSpriteAnimator3D : Node3D
{
    public const float BaseHumanoidPixelSize = 0.225f; // 8px * 0.225m = 1.8m humanoid height

    [Export] public string Codename { get; set; } = "KEEL-0";
    [Export] public bool IsShipForm { get; set; }
    [Export] public float VisualScaleFactor { get; set; } = 1.0f;
    [Export] public float WalkAnimHz { get; set; } = 5.0f;
    [Export] public float IdleAnimHz { get; set; } = 2.0f;
    [Export] public float EnergyCycleHz { get; set; } = 6.0f;

    private Sprite3D _sprite;
    private float _frameAccum;
    private float _cycleAccum;
    private int _frame;
    private int _cycleTick;
    private float _hitFlashRemaining;
    private Vector3 _targetScale = Vector3.One;
    private readonly Dictionary<string, ImageTexture> _texCache = new(StringComparer.Ordinal);
    private string _lastTexKey = string.Empty;

    public Sprite3D Sprite => _sprite;

    public override void _Ready()
    {
        _sprite = GetNodeOrNull<Sprite3D>("RetroSprite3D");
        if (_sprite == null)
        {
            _sprite = new Sprite3D
            {
                Name = "RetroSprite3D",
                Billboard = BaseMaterial3D.BillboardModeEnum.FixedY,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
                Shaded = false,
                Centered = true,
                PixelSize = ComputePixelSize()
            };
            AddChild(_sprite);
        }
        RefreshTexture(force: true);
    }

    public void Configure(string codename, bool isShip, float visualScale = 1.0f)
    {
        Codename = string.IsNullOrWhiteSpace(codename) ? "KEEL-0" : codename;
        IsShipForm = isShip;
        VisualScaleFactor = Mathf.Max(0.25f, visualScale);
        if (_sprite != null && IsInstanceValid(_sprite))
            _sprite.PixelSize = ComputePixelSize();
        RefreshTexture(force: true);
    }

    public void TriggerHitFlash(float seconds = 0.10f)
    {
        _hitFlashRemaining = Mathf.Max(_hitFlashRemaining, seconds);
        if (_sprite != null && IsInstanceValid(_sprite))
            _sprite.Modulate = new Color(3.0f, 3.0f, 3.0f, 1.0f);
    }

    public void TriggerSquash(Vector3 scale)
    {
        if (_sprite != null && IsInstanceValid(_sprite))
            _sprite.Scale = scale;
    }

    public void UpdateMotion(float delta, Vector3 worldVelocity, Camera3D activeCamera = null)
    {
        if (_sprite == null || !IsInstanceValid(_sprite))
            return;

        float horizSpeed = new Vector2(worldVelocity.X, worldVelocity.Z).Length();
        bool moving = horizSpeed > 0.25f;

        // 2-frame swap at ~5 Hz moving, ~2 Hz idle.
        float animHz = moving ? WalkAnimHz : IdleAnimHz;
        _frameAccum += delta * animHz;
        if (_frameAccum >= 1.0f)
        {
            _frameAccum -= Mathf.Floor(_frameAccum);
            _frame = (_frame + 1) & 1;
        }

        // Row-7 glowing eye/core/thruster pixel cycling (~6 Hz).
        _cycleAccum += delta * EnergyCycleHz;
        if (_cycleAccum >= 1.0f)
        {
            _cycleAccum -= Mathf.Floor(_cycleAccum);
            _cycleTick = (_cycleTick + 1) % 3;
        }

        // Mirror horizontally based on lateral movement relative to camera.
        if (moving)
        {
            Vector3 rightAxis = activeCamera != null && IsInstanceValid(activeCamera)
                ? activeCamera.GlobalBasis.X
                : Vector3.Right;
            rightAxis.Y = 0f;
            if (rightAxis.LengthSquared() > 0.0001f)
            {
                float lateral = worldVelocity.Dot(rightAxis.Normalized());
                if (Mathf.Abs(lateral) > 0.15f)
                    _sprite.FlipH = lateral < 0f;
            }
        }

        // Quantized 1-pixel vertical bob when moving (zero smooth sub-pixel drift).
        float px = ComputePixelSize();
        float bobOffset = (moving && _frame == 1) ? px : 0f;
        _sprite.PixelSize = px;
        _sprite.Position = new Vector3(0f, (px * 4.0f) + bobOffset, 0f);

        // Relax squash/stretch back toward 1:1.
        _sprite.Scale = _sprite.Scale.Lerp(_targetScale, Mathf.Clamp(delta * 12.0f, 0f, 1.0f));

        // Decay hit flash back to normal modulate.
        if (_hitFlashRemaining > 0f)
        {
            _hitFlashRemaining -= delta;
            if (_hitFlashRemaining <= 0f)
                _sprite.Modulate = Colors.White;
        }

        RefreshTexture(force: false);
    }

    private float ComputePixelSize() =>
        BaseHumanoidPixelSize * (IsShipForm ? VisualScaleFactor : 1.0f);

    private void RefreshTexture(bool force)
    {
        if (_sprite == null || !IsInstanceValid(_sprite))
            return;

        string key = $"{RetroSprite8x8Forge.ResolveKey(Codename)}|{(IsShipForm ? "S" : "H")}|{_frame}|{_cycleTick}";
        if (!force && key == _lastTexKey)
            return;
        _lastTexKey = key;

        if (!_texCache.TryGetValue(key, out var tex) || tex == null || !IsInstanceValid(tex))
        {
            tex = RetroSprite8x8Forge.BuildTexture(Codename, IsShipForm, _frame, _cycleTick);
            _texCache[key] = tex;
        }
        _sprite.Texture = tex;
    }
}
