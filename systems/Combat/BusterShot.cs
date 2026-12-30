using Godot;

namespace CelestialHearts2.Systems.Combat;

/// <summary>
/// High-level shot categories so mining, combat, and charged-shot systems
/// can branch cleanly without hard-coding projectile classes.
/// </summary>
public enum ShotKind
{
	Buster,
	ChargedBuster,
	MiningBeam,
	Custom
}

/// <summary>
/// Implement on any world object (ore vein, crystal node, destructible, enemy)
/// that reacts to player shots. Keeps the upcoming mining MVP decoupled from BusterProjectile.
/// </summary>
public interface IBusterTarget
{
	void OnBusterHit(BusterHitContext hit);
}

/// <summary>
/// Payload passed to <see cref="IBusterTarget.OnBusterHit"/> and published on StarLight.
/// </summary>
public readonly record struct BusterHitContext(
	Vector3 Point,
	Vector3 Normal,
	Node3D Target,
	ShotConfig Config,
	Node3D Shooter
);

/// <summary>
/// Payload published on StarLight when a player shot is emitted.
/// </summary>
public readonly record struct ShotFiredEvent(
	Vector3 Origin,
	Vector3 Direction,
	ShotConfig Config,
	Node3D Shooter
);

/// <summary>
/// Data-driven projectile definition. Swap configs on BusterEmitter to evolve
/// from the basic MegaMan-style buster into charged shots, mining beams, or elemental rounds.
/// </summary>
public sealed class ShotConfig
{
	public string Id { get; init; } = "basic_buster";
	public ShotKind Kind { get; init; } = ShotKind.Buster;
	public float Speed { get; init; } = 28f;
	public float Damage { get; init; } = 10f;
	public float MiningPower { get; init; } = 1f;
	public float Lifetime { get; init; } = 1.5f;
	public float Cooldown { get; init; } = 0.16f;
	public float Radius { get; init; } = 0.18f;
	public Color Color { get; init; } = new(1.0f, 0.88f, 0.25f);
	public int MaxActiveShots { get; init; } = 3;
	public bool Pierce { get; init; } = false;

	/// <summary>Classic MegaMan buster lemon: crisp, snappy, max 3 active shots.</summary>
	public static ShotConfig BasicBuster { get; } = new();
}

/// <summary>
/// Lightweight Area3D projectile spawned by <see cref="BusterEmitter"/>.
/// Calls <see cref="IBusterTarget.OnBusterHit"/> on contact and publishes
/// <see cref="StarLight.TopicShotHit"/> so mining/VFX/audio stay decoupled.
/// </summary>
public partial class BusterProjectile : Area3D
{
	private Vector3 _direction = Vector3.Forward;
	private ShotConfig _config = ShotConfig.BasicBuster;
	private Node3D _shooter;
	private float _age;
	private bool _finished;
	private System.Action _onDone;

	public ShotConfig Config => _config;

	public void Initialize(
		Vector3 origin,
		Vector3 direction,
		ShotConfig config,
		Node3D shooter,
		System.Action onDone)
	{
		_direction = direction.LengthSquared() > 0.0001f ? direction.Normalized() : Vector3.Forward;
		_config = config ?? ShotConfig.BasicBuster;
		_shooter = shooter;
		_onDone = onDone;

		GlobalPosition = origin;
		BuildVisualAndCollider();

		BodyEntered += OnBodyEntered;
		AreaEntered += OnAreaEntered;
	}

	private void BuildVisualAndCollider()
	{
		var mesh = new MeshInstance3D
		{
			Mesh = new SphereMesh
			{
				Radius = _config.Radius,
				Height = _config.Radius * 2f,
				RadialSegments = 10,
				Rings = 6
			},
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = _config.Color,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
				EmissionEnabled = true,
				Emission = _config.Color,
				EmissionEnergyMultiplier = 2.0f
			}
		};
		AddChild(mesh);

		var col = new CollisionShape3D
		{
			Shape = new SphereShape3D { Radius = _config.Radius }
		};
		AddChild(col);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_finished) return;

		float dt = (float)delta;
		GlobalPosition += _direction * (_config.Speed * dt);
		_age += dt;

		if (_age >= _config.Lifetime)
			Finish();
	}

	private void OnBodyEntered(Node3D body)
	{
		if (body == _shooter) return;
		HandleHit(body);
	}

	private void OnAreaEntered(Area3D area)
	{
		if (area == _shooter) return;
		HandleHit(area);
	}

	private void HandleHit(Node3D target)
	{
		if (_finished || target == null) return;

		var hit = new BusterHitContext(
			GlobalPosition,
			-_direction,
			target,
			_config,
			_shooter
		);

		if (target is IBusterTarget busterTarget)
			busterTarget.OnBusterHit(hit);

		StarLight.Instance?.Publish(StarLight.TopicShotHit, hit);

		if (!_config.Pierce)
			Finish();
	}

	public bool IsPooled { get; private set; }

	/// <summary>Re-arms a pooled projectile without allocating a new Node/Mesh/Shape.</summary>
	public void Reactivate(Vector3 origin, Vector3 direction, ShotConfig config, Node3D shooter, System.Action onDone)
	{
		_config = config ?? ShotConfig.BasicBuster;
		_direction = direction.LengthSquared() > 0.0001f ? direction.Normalized() : Vector3.Forward;
		_shooter = shooter;
		_onDone = onDone;
		_age = 0f;
		_finished = false;
		IsPooled = false;
		GlobalPosition = origin;
		Visible = true;
		SetDeferred(Area3D.PropertyName.Monitoring, true);
		SetPhysicsProcess(true);
	}

	private void Finish()
	{
		if (_finished) return;
		_finished = true;
		IsPooled = true;
		Visible = false;
		SetDeferred(Area3D.PropertyName.Monitoring, false);
		SetPhysicsProcess(false);
		_onDone?.Invoke();
	}
}
