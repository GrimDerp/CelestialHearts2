using Godot;

namespace CelestialHearts2.Systems.Combat;

/// <summary>
/// Reusable shooting component attached to PlayerAvatar and MmoPlayerController.
/// Manages cooldown, active shot cap (MegaMan-style 3-shot limit by default),
/// muzzle origin/aim resolution, and StarLight event broadcast.
/// Swap <see cref="ActiveConfig"/> to extend into charged shots, mining beams, etc.
/// </summary>
public partial class BusterEmitter : Node
{
	[Export] public float MuzzleForwardOffset { get; set; } = 0.85f;
	[Export] public float MuzzleHeightOffset { get; set; } = 1.1f;

	/// <summary>Optional cooldown override; negative uses ActiveConfig.Cooldown.</summary>
	[Export] public float CooldownOverride { get; set; } = -1f;

	public ShotConfig ActiveConfig { get; set; } = ShotConfig.BasicBuster;
	public int ActiveShotCount => _activeShots;
	public System.Action<ShotFiredEvent> ShotFired;

	private Node3D _owner3D;
	private float _cooldownRemaining;
	private int _activeShots;
	private readonly System.Collections.Generic.Queue<BusterProjectile> _pool = new();

	public override void _Ready()
	{
		_owner3D = GetParent() as Node3D;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_cooldownRemaining > 0f)
			_cooldownRemaining -= (float)delta;
	}

	public void SetConfig(ShotConfig config)
	{
		if (config != null)
			ActiveConfig = config;
	}

	public bool CanShoot(ShotConfig config = null)
	{
		var cfg = config ?? ActiveConfig;
		return _cooldownRemaining <= 0f && _activeShots < cfg.MaxActiveShots;
	}

	/// <summary>
	/// Fires using <see cref="ActiveConfig"/>. Returns true if a projectile was spawned.
	/// </summary>
	public bool TryShoot(Vector3? directionOverride = null) =>
		TryShoot(ActiveConfig, directionOverride);

	/// <summary>
	/// Fires using an explicit <see cref="ShotConfig"/> override (e.g., charge release or mining pulse).
	/// </summary>
	public bool TryShoot(ShotConfig config, Vector3? directionOverride = null)
	{
		var cfg = config ?? ShotConfig.BasicBuster;
		if (!CanShoot(cfg))
			return false;

		var owner = _owner3D ?? GetParent() as Node3D;
		if (owner == null)
			return false;

		Vector3 aimDir = ResolveAimDirection(owner, directionOverride);
		Vector3 origin = owner.GlobalPosition + new Vector3(0f, MuzzleHeightOffset, 0f) + aimDir * MuzzleForwardOffset;

		_activeShots++;
		_cooldownRemaining = CooldownOverride >= 0f ? CooldownOverride : cfg.Cooldown;

		BusterProjectile projectile = null;
		while (_pool.Count > 0)
		{
			var candidate = _pool.Dequeue();
			if (IsInstanceValid(candidate))
			{
				projectile = candidate;
				break;
			}
		}

		if (projectile != null)
		{
			projectile.Reactivate(origin, aimDir, cfg, owner, () =>
			{
				if (_activeShots > 0) _activeShots--;
				if (IsInstanceValid(projectile)) _pool.Enqueue(projectile);
			});
		}
		else
		{
			projectile = new BusterProjectile { Name = $"BusterShot_{cfg.Id}" };
			Node spawnParent = GetTree()?.CurrentScene ?? owner.GetParent() ?? owner;
			spawnParent.AddChild(projectile);
			projectile.Initialize(origin, aimDir, cfg, owner, () =>
			{
				if (_activeShots > 0) _activeShots--;
				if (IsInstanceValid(projectile)) _pool.Enqueue(projectile);
			});
		}

		var evt = new ShotFiredEvent(origin, aimDir, cfg, owner);
		ShotFired?.Invoke(evt);
		var bus = GetNodeOrNull<StarLight>("/root/StarLight");
		bus?.Publish(StarLight.TopicShotFired, evt);
		bus?.Publish("buster.fired", origin);
		return true;
	}

	private Vector3 ResolveAimDirection(Node3D owner, Vector3? directionOverride)
	{
		if (directionOverride.HasValue && directionOverride.Value.LengthSquared() > 0.0001f)
			return directionOverride.Value.Normalized();

		var cam = GetViewport()?.GetCamera3D();
		if (cam != null)
			return (-cam.GlobalBasis.Z).Normalized();

		return (-owner.GlobalBasis.Z).Normalized();
	}
}
