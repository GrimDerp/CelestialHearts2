using Godot;
using System;
using CelestialHearts2.Systems.Combat;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Lightweight StaticBody3D attached once per pooled SkylineScatter slot so
/// busters, alt-fire, grenades, and Defender beams can chip and shatter monoliths.
/// Uses a unit BoxShape3D so parent Box scaling updates hitboxes automatically.
/// </summary>
public partial class DestructibleScatterBody : StaticBody3D, IBusterTarget
{
    public int SlotIndex { get; set; }
    public float CurrentHp { get; set; } = 100f;
    public float MaxHp { get; set; } = 100f;
    public string PersistKey { get; set; } = string.Empty;
    public Action<int, BusterHitContext> OnHit { get; set; }

    public override void _Ready()
    {
        if (GetNodeOrNull<CollisionShape3D>("HitShape") == null)
        {
            AddChild(new CollisionShape3D
            {
                Name = "HitShape",
                Shape = new BoxShape3D { Size = Vector3.One }
            });
        }
    }

    public void OnBusterHit(BusterHitContext hit)
    {
        OnHit?.Invoke(SlotIndex, hit);
    }
}
