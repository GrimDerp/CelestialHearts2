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
	public float Gravity { get; init; } = 0f;
	public float BlastRadius { get; init; } = 0f;
	public bool IsDefenderBolt { get; init; } = false;

	/// <summary>Classic MegaMan buster lemon: crisp, snappy, max 3 active shots.</summary>
	public static ShotConfig BasicBuster { get; } = new();

	/// <summary>Rapid buster preset used when Defender Beam Coil is held 3–5 seconds.</summary>
	public static ShotConfig RapidBuster { get; } = new()
	{
		Id = "rapid_buster",
		Kind = ShotKind.Buster,
		Speed = 34f,
		Damage = 12f,
		MiningPower = 1.2f,
		Lifetime = 1.4f,
		Cooldown = 0.08f,
		Radius = 0.19f,
		Color = new(1.0f, 0.90f, 0.30f),
		MaxActiveShots = 10
	};

	/// <summary>Defender-style long beam bolt unlocked after holding LMB 5s with Defender Beam Coil.</summary>
	public static ShotConfig DefenderBolt { get; } = new()
	{
		Id = "defender_bolt",
		Kind = ShotKind.ChargedBuster,
		Speed = 58f,
		Damage = 24f,
		MiningPower = 2.0f,
		Lifetime = 1.8f,
		Cooldown = 0.08f,
		Radius = 0.22f,
		Color = new(0.22f, 0.95f, 1.0f),
		MaxActiveShots = 12,
		Pierce = true,
		IsDefenderBolt = true
	};

	/// <summary>Alt-Fire (F): high-speed piercing heavy energy bolt.</summary>
	public static ShotConfig AltFireBolt { get; } = new()
	{
		Id = "alt_fire_bolt",
		Kind = ShotKind.ChargedBuster,
		Speed = 48f,
		Damage = 28f,
		MiningPower = 2.5f,
		Lifetime = 1.6f,
		Cooldown = 0.55f,
		Radius = 0.28f,
		Color = new(0.25f, 0.92f, 1.0f),
		MaxActiveShots = 2,
		Pierce = true
	};

	/// <summary>Grenade (G): arcing timed AoE blast affecting IBusterTarget nodes in radius.</summary>
	public static ShotConfig GrenadeLob { get; } = new()
	{
		Id = "grenade_lob",
		Kind = ShotKind.Custom,
		Speed = 16f,
		Damage = 36f,
		MiningPower = 3.0f,
		Lifetime = 1.25f,
		Cooldown = 1.35f,
		Radius = 0.30f,
		Color = new(1.0f, 0.45f, 0.15f),
		MaxActiveShots = 2,
		Gravity = 22f,
		BlastRadius = 6.5f
	};
}

/// <summary>
/// Lightweight Area3D projectile spawned by <see cref="BusterEmitter"/>.
/// Calls <see cref="IBusterTarget.OnBusterHit"/> on contact and publishes
/// <see cref="StarLight.TopicShotHit"/> so mining/VFX/audio stay decoupled.
/// </summary>
public partial class BusterProjectile : Area3D
{
	private Vector3 _direction = Vector3.Forward;
	private Vector3 _velocity = Vector3.Forward;
	private ShotConfig _config = ShotConfig.BasicBuster;
	private Node3D _shooter;
	private float _age;
	private bool _finished;
	private System.Action _onDone;
	private MeshInstance3D _mesh;
	private MeshInstance3D _glowHalo;
	private SphereMesh _sphereMesh;
	private BoxMesh _beamMesh;
	private StandardMaterial3D _material;
	private ShaderMaterial _defenderMaterial;
	private SphereShape3D _colShape;
	private static Shader _defenderShader;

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
		_velocity = _direction * _config.Speed;
		_shooter = shooter;
		_onDone = onDone;

		GlobalPosition = origin;
		BuildVisualAndCollider();

		BodyEntered += OnBodyEntered;
		AreaEntered += OnAreaEntered;
	}

	private void BuildVisualAndCollider()
	{
		_sphereMesh = new SphereMesh
		{
			Radius = _config.Radius,
			Height = _config.Radius * 2f,
			RadialSegments = 10,
			Rings = 6
		};
		_beamMesh = new BoxMesh
		{
			Size = new Vector3(_config.Radius * 0.85f, _config.Radius * 0.85f, 3.8f)
		};
		_material = new StandardMaterial3D
		{
			AlbedoColor = _config.Color,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			EmissionEnabled = true,
			Emission = _config.Color,
			EmissionEnergyMultiplier = 2.0f
		};
		_mesh = new MeshInstance3D
		{
			Mesh = _config.IsDefenderBolt ? _beamMesh : _sphereMesh,
			MaterialOverride = _material
		};
		AddChild(_mesh);

		_glowHalo = new MeshInstance3D
		{
			Name = "FakeLightHalo",
			Visible = false,
			Mesh = new BoxMesh { Size = new Vector3(0.55f, 0.55f, 4.4f) },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color(0.25f, 0.95f, 1.0f, 0.22f),
				Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				BlendMode = BaseMaterial3D.BlendModeEnum.Add,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
				NoDepthTest = false
			}
		};
		AddChild(_glowHalo);

		_colShape = new SphereShape3D { Radius = _config.Radius };
		AddChild(new CollisionShape3D { Shape = _colShape });
		ApplyConfigVisuals();
	}

	private void ApplyConfigVisuals()
	{
		if (_sphereMesh != null)
		{
			_sphereMesh.Radius = _config.Radius;
			_sphereMesh.Height = _config.Radius * 2f;
		}
		if (_colShape != null)
			_colShape.Radius = _config.Radius;

		if (_config.IsDefenderBolt)
		{
			_defenderShader ??= GD.Load<Shader>("res://shaders/defender_bolt.gdshader");
			var (colA, colB, colC) = ResolveDefenderPalette();
			if (_defenderShader != null)
			{
				_defenderMaterial ??= new ShaderMaterial { Shader = _defenderShader };
				_defenderMaterial.SetShaderParameter("color_a", colA);
				_defenderMaterial.SetShaderParameter("color_b", colB);
				_defenderMaterial.SetShaderParameter("color_c", colC);
			}
			if (_mesh != null)
			{
				_mesh.Mesh = _beamMesh;
				_mesh.MaterialOverride = (Material)_defenderMaterial ?? _material;
			}
			if (_glowHalo != null)
			{
				_glowHalo.Visible = true;
				if (_glowHalo.MaterialOverride is StandardMaterial3D hm)
					hm.AlbedoColor = new Color(colA.R, colA.G, colA.B, 0.24f);
			}
			LookAt(GlobalPosition + _direction, Vector3.Up);
		}
		else
		{
			if (_material != null)
			{
				_material.AlbedoColor = _config.Color;
				_material.Emission = _config.Color;
			}
			if (_mesh != null)
			{
				_mesh.Mesh = _sphereMesh;
				_mesh.MaterialOverride = _material;
			}
			if (_glowHalo != null)
				_glowHalo.Visible = false;
		}
	}

	private static (Color A, Color B, Color C) ResolveDefenderPalette()
	{
		string ship = SaveManager.Instance?.GetSelectedShipCodename() ?? "KEEL-0";
		string flux = CelestialHearts2.Autoloads.WorldBlackboard.Instance?.GetFlag("ship.flux", "") ?? "";

		(Color a, Color b, Color c) baseCols = flux switch
		{
			"VoidFlux" => (new Color(0.75f, 0.22f, 1.0f), new Color(0.22f, 0.95f, 1.0f), new Color(1.0f, 0.22f, 0.62f)),
			"SolarFlux" => (new Color(1.0f, 0.85f, 0.20f), new Color(1.0f, 0.42f, 0.14f), new Color(1.0f, 0.98f, 0.72f)),
			"LunarFlux" => (new Color(0.56f, 0.72f, 1.0f), new Color(0.82f, 0.56f, 1.0f), new Color(0.35f, 0.96f, 0.95f)),
			"TerraNova" => (new Color(0.30f, 1.0f, 0.48f), new Color(1.0f, 0.84f, 0.24f), new Color(0.24f, 0.88f, 1.0f)),
			_ => (new Color(0.22f, 0.95f, 1.0f), new Color(1.0f, 0.78f, 0.22f), new Color(1.0f, 0.24f, 0.56f))
		};

		// Rotate starting hue order deterministically by StarShipAI codename hash.
		int rot = System.Math.Abs(ship.GetHashCode()) % 3;
		return rot switch
		{
			1 => (baseCols.b, baseCols.c, baseCols.a),
			2 => (baseCols.c, baseCols.a, baseCols.b),
			_ => baseCols
		};
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_finished) return;

		float dt = (float)delta;
		if (_config.Gravity > 0f)
		{
			_velocity.Y -= _config.Gravity * dt;
			GlobalPosition += _velocity * dt;
		}
		else
		{
			GlobalPosition += _direction * (_config.Speed * dt);
		}
		_age += dt;

		if (_age >= _config.Lifetime)
		{
			if (_config.BlastRadius > 0f)
				DetonateAreaOfEffect();
			Finish();
		}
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

		if (_config.BlastRadius > 0f)
		{
			DetonateAreaOfEffect();
			Finish();
			return;
		}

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

	private void DetonateAreaOfEffect()
	{
		var world = GetWorld3D();
		if (world != null)
		{
			var query = new PhysicsShapeQueryParameters3D
			{
				Shape = new SphereShape3D { Radius = _config.BlastRadius },
				Transform = new Transform3D(Basis.Identity, GlobalPosition),
				CollideWithBodies = true,
				CollideWithAreas = true
			};
			var hits = world.DirectSpaceState.IntersectShape(query, 24);
			foreach (var dict in hits)
			{
				if (!dict.TryGetValue("collider", out var colVar)) continue;
				if (colVar.AsGodotObject() is not Node3D node || node == _shooter || node == this) continue;
				Vector3 normal = (GlobalPosition - node.GlobalPosition);
				normal = normal.LengthSquared() > 0.0001f ? normal.Normalized() : Vector3.Up;
				var hit = new BusterHitContext(GlobalPosition, normal, node, _config, _shooter);
				if (node is IBusterTarget busterTarget)
					busterTarget.OnBusterHit(hit);
				StarLight.Instance?.Publish(StarLight.TopicShotHit, hit);
			}
		}

		SpawnBlastFlash(GlobalPosition, _config.BlastRadius, _config.Color);
	}

	private void SpawnBlastFlash(Vector3 center, float radius, Color color)
	{
		Node parent = GetTree()?.CurrentScene ?? GetParent();
		if (parent == null) return;

		var mat = new StandardMaterial3D
		{
			AlbedoColor = new Color(color.R, color.G, color.B, 0.55f),
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			EmissionEnabled = true,
			Emission = color,
			EmissionEnergyMultiplier = 2.6f
		};
		var flash = new MeshInstance3D
		{
			Name = "GrenadeBlastFlash",
			Mesh = new SphereMesh { Radius = 0.5f, Height = 1.0f, RadialSegments = 12, Rings = 8 },
			MaterialOverride = mat
		};
		parent.AddChild(flash);
		flash.GlobalPosition = center;

		var tween = flash.CreateTween();
		tween.SetParallel(true);
		tween.TweenProperty(flash, "scale", Vector3.One * (radius * 2.0f), 0.24f)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);
		tween.TweenProperty(mat, "albedo_color", new Color(color.R, color.G, color.B, 0f), 0.24f);
		tween.SetParallel(false);
		tween.TweenCallback(Callable.From(flash.QueueFree));
	}

	public bool IsPooled { get; private set; }

	/// <summary>Re-arms a pooled projectile without allocating a new Node/Mesh/Shape.</summary>
	public void Reactivate(Vector3 origin, Vector3 direction, ShotConfig config, Node3D shooter, System.Action onDone)
	{
		_config = config ?? ShotConfig.BasicBuster;
		_direction = direction.LengthSquared() > 0.0001f ? direction.Normalized() : Vector3.Forward;
		_velocity = _direction * _config.Speed;
		_shooter = shooter;
		_onDone = onDone;
		_age = 0f;
		_finished = false;
		IsPooled = false;
		ApplyConfigVisuals();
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
