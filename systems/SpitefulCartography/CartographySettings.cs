using Godot;
using System;

namespace CelestialHearts2.Systems.SpitefulCartography;

public enum CartographyGuardrailMode
{
	Standard = 0,
	TimedHeist = 1,
	Sandbox = 2
}

/// <summary>
/// Persistent cartography options saved to user://cartography_settings.cfg via ConfigFile.
/// Safe live-apply: toggles act immediately; density/ratio/radius changes signal listeners
/// to stream refreshes through SpitefulCartographer's 2-chunk/frame queue.
/// </summary>
public sealed class CartographySettings
{
	public const string ConfigPath = "user://cartography_settings.cfg";
	private const string Section = "cartography";

	private static CartographySettings _instance;
	public static CartographySettings Instance
	{
		get
		{
			if (_instance == null)
			{
				_instance = new CartographySettings();
				_instance.Load();
			}
			return _instance;
		}
	}

	public event Action SettingsChanged;

	public float RuinBlueprintRatio { get; set; } = 0.50f;
	public float VaultOvergrowthRatio { get; set; } = 0.50f;
	public bool FloatingMonolithsEnabled { get; set; } = true;
	public float FloatingMonolithDensity { get; set; } = 0.45f;
	public float MicroScatterDensity { get; set; } = 1.00f;
	public bool EnableLocalExtrudedDebris { get; set; } = true;
	public int DebrisPoolCap { get; set; } = 16;
	public int PhysicsHullRadius { get; set; } = 1;
	public bool BackgroundGreedyMeshing { get; set; } = true;
	public CartographyGuardrailMode DestructionGuardrails { get; set; } = CartographyGuardrailMode.Standard;
	public bool ShowCartographyDebugOverlay { get; set; } = false;

	public int GetClampedMicroScatterCount(int baseCount = GroundMicroScatter.DefaultInstanceCount) =>
		Mathf.Clamp(Mathf.RoundToInt(baseCount * Mathf.Clamp(MicroScatterDensity, 0.25f, 1.35f)), 1, 350);

	public void ClampAll()
	{
		RuinBlueprintRatio = Mathf.Clamp(RuinBlueprintRatio, 0f, 1f);
		VaultOvergrowthRatio = Mathf.Clamp(VaultOvergrowthRatio, 0f, 1f);
		FloatingMonolithDensity = Mathf.Clamp(FloatingMonolithDensity, 0f, 1f);
		MicroScatterDensity = Mathf.Clamp(MicroScatterDensity, 0.25f, 1.35f);
		DebrisPoolCap = Mathf.Clamp(DebrisPoolCap, ContourExtrusionForge.MinDebrisCap, ContourExtrusionForge.MaxDebrisCap);
		PhysicsHullRadius = Mathf.Clamp(PhysicsHullRadius, 1, 2);
	}

	public void ResetToDefaults()
	{
		RuinBlueprintRatio = 0.50f;
		VaultOvergrowthRatio = 0.50f;
		FloatingMonolithsEnabled = true;
		FloatingMonolithDensity = 0.45f;
		MicroScatterDensity = 1.00f;
		EnableLocalExtrudedDebris = true;
		DebrisPoolCap = 16;
		PhysicsHullRadius = 1;
		BackgroundGreedyMeshing = true;
		DestructionGuardrails = CartographyGuardrailMode.Standard;
		ShowCartographyDebugOverlay = false;
		Save();
		SettingsChanged?.Invoke();
	}

	public void Load()
	{
		var cfg = new ConfigFile();
		if (cfg.Load(ConfigPath) != Error.Ok)
			return;

		RuinBlueprintRatio = (float)cfg.GetValue(Section, "ruin_blueprint_ratio", RuinBlueprintRatio);
		VaultOvergrowthRatio = (float)cfg.GetValue(Section, "vault_overgrowth_ratio", VaultOvergrowthRatio);
		FloatingMonolithsEnabled = (bool)cfg.GetValue(Section, "floating_monoliths_enabled", FloatingMonolithsEnabled);
		FloatingMonolithDensity = (float)cfg.GetValue(Section, "floating_monolith_density", FloatingMonolithDensity);
		MicroScatterDensity = (float)cfg.GetValue(Section, "micro_scatter_density", MicroScatterDensity);
		EnableLocalExtrudedDebris = (bool)cfg.GetValue(Section, "enable_local_extruded_debris", EnableLocalExtrudedDebris);
		DebrisPoolCap = (int)cfg.GetValue(Section, "debris_pool_cap", DebrisPoolCap);
		PhysicsHullRadius = (int)cfg.GetValue(Section, "physics_hull_radius", PhysicsHullRadius);
		BackgroundGreedyMeshing = (bool)cfg.GetValue(Section, "background_greedy_meshing", BackgroundGreedyMeshing);
		DestructionGuardrails = (CartographyGuardrailMode)(int)cfg.GetValue(Section, "destruction_guardrails", (int)DestructionGuardrails);
		ShowCartographyDebugOverlay = (bool)cfg.GetValue(Section, "show_debug_overlay", ShowCartographyDebugOverlay);
		ClampAll();
	}

	public void Save()
	{
		ClampAll();
		var cfg = new ConfigFile();
		cfg.SetValue(Section, "ruin_blueprint_ratio", RuinBlueprintRatio);
		cfg.SetValue(Section, "vault_overgrowth_ratio", VaultOvergrowthRatio);
		cfg.SetValue(Section, "floating_monoliths_enabled", FloatingMonolithsEnabled);
		cfg.SetValue(Section, "floating_monolith_density", FloatingMonolithDensity);
		cfg.SetValue(Section, "micro_scatter_density", MicroScatterDensity);
		cfg.SetValue(Section, "enable_local_extruded_debris", EnableLocalExtrudedDebris);
		cfg.SetValue(Section, "debris_pool_cap", DebrisPoolCap);
		cfg.SetValue(Section, "physics_hull_radius", PhysicsHullRadius);
		cfg.SetValue(Section, "background_greedy_meshing", BackgroundGreedyMeshing);
		cfg.SetValue(Section, "destruction_guardrails", (int)DestructionGuardrails);
		cfg.SetValue(Section, "show_debug_overlay", ShowCartographyDebugOverlay);
		cfg.Save(ConfigPath);
		SettingsChanged?.Invoke();
	}
}
