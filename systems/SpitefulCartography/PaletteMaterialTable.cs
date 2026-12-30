using System;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.SpitefulCartography;

public enum PhysicalMaterialType
{
	Soil,
	Stone,
	Crystal,
	Metal,
	Foliage,
	RuinBrick,
	Ice,
	Magma
}

[Flags]
public enum MaterialReactiveFlags
{
	None           = 0,
	Emissive       = 1 << 0,
	Conductive     = 1 << 1,
	Flammable      = 1 << 2,
	AetherReactive = 1 << 3,
	Slippery       = 1 << 4,
	HeatHazard     = 1 << 5
}

public enum DestructibilityTier
{
	Brittle        = 0,
	Standard       = 1,
	Reinforced     = 2,
	Indestructible = 3
}

/// <summary>
/// Per-palette-index rendering + physics metadata (indexed 0..15 matching the 4x4 LUT).
/// Immutable value type so cached tables are safe for background meshing and physics queries.
/// </summary>
public readonly record struct MaterialEntry(
	float Roughness,
	float Emissiveness,
	float Reflectivity,
	float BumpHeight,
	PhysicalMaterialType PhysicalType,
	DestructibilityTier Destructibility,
	float Hardness,
	float Friction,
	MaterialReactiveFlags ReactiveFlags
);

/// <summary>
/// Single compact source of truth mapping 4-bit semantic palette indices (0..15)
/// to PBR channels, bump height, destructibility, friction, and reactive flags.
/// </summary>
public static class PaletteMaterialTable
{
	public const int EntryCount = 16;
	public const int EntryCount8x8 = 64;

	public static readonly MaterialEntry Fallback = new(
		Roughness: 0.78f,
		Emissiveness: 0.0f,
		Reflectivity: 0.12f,
		BumpHeight: 0.50f,
		PhysicalType: PhysicalMaterialType.Stone,
		Destructibility: DestructibilityTier.Standard,
		Hardness: 1.0f,
		Friction: 0.8f,
		ReactiveFlags: MaterialReactiveFlags.None);

	public static MaterialEntry[] BuildForTheme(string? themeTag)
	{
		string theme = (themeTag ?? "lush").ToLowerInvariant();
		var m = new MaterialEntry[EntryCount];

		// Row 0 (0..3): primary ground / cap
		for (int i = 0; i < 4; i++)
		{
			m[i] = new MaterialEntry(
				Roughness: 0.86f,
				Emissiveness: 0.0f,
				Reflectivity: 0.08f,
				BumpHeight: i * 0.12f,
				PhysicalType: PhysicalMaterialType.Foliage,
				Destructibility: DestructibilityTier.Brittle,
				Hardness: 0.5f,
				Friction: 0.9f,
				ReactiveFlags: MaterialReactiveFlags.Flammable);
		}

		// Row 1 (4..7): rock / cliff trims
		for (int i = 4; i < 8; i++)
		{
			m[i] = new MaterialEntry(
				Roughness: 0.80f,
				Emissiveness: 0.0f,
				Reflectivity: 0.15f,
				BumpHeight: 0.40f + (i - 4) * 0.10f,
				PhysicalType: PhysicalMaterialType.Stone,
				Destructibility: DestructibilityTier.Standard,
				Hardness: 1.4f,
				Friction: 0.85f,
				ReactiveFlags: MaterialReactiveFlags.None);
		}

		// Row 2 (8..11): accents (flowers, pebbles, runes, crystals)
		for (int i = 8; i < 12; i++)
		{
			m[i] = new MaterialEntry(
				Roughness: 0.35f,
				Emissiveness: 0.25f,
				Reflectivity: 0.55f,
				BumpHeight: 0.85f + (i - 8) * 0.05f,
				PhysicalType: PhysicalMaterialType.Crystal,
				Destructibility: DestructibilityTier.Brittle,
				Hardness: 0.8f,
				Friction: 0.55f,
				ReactiveFlags: MaterialReactiveFlags.Emissive | MaterialReactiveFlags.AetherReactive);
		}

		// Row 3 (12..15): dark dither / mortar / deep bedrock
		for (int i = 12; i < 16; i++)
		{
			m[i] = new MaterialEntry(
				Roughness: 0.92f,
				Emissiveness: 0.0f,
				Reflectivity: 0.05f,
				BumpHeight: 0.15f,
				PhysicalType: PhysicalMaterialType.Stone,
				Destructibility: i == 15 ? DestructibilityTier.Indestructible : DestructibilityTier.Reinforced,
				Hardness: i == 15 ? 999f : 2.6f,
				Friction: 0.95f,
				ReactiveFlags: MaterialReactiveFlags.None);
		}

		// Theme-aware overrides
		switch (theme)
		{
			case "volcanic":
				for (int i = 0; i < 4; i++)
					m[i] = m[i] with { PhysicalType = PhysicalMaterialType.Stone, Hardness = 1.2f, ReactiveFlags = MaterialReactiveFlags.None };
				for (int i = 8; i < 12; i++)
					m[i] = m[i] with
					{
						PhysicalType = PhysicalMaterialType.Magma,
						Emissiveness = 0.95f,
						Roughness = 0.22f,
						ReactiveFlags = MaterialReactiveFlags.Emissive | MaterialReactiveFlags.HeatHazard
					};
				break;

			case "frost":
				for (int i = 0; i < 4; i++)
					m[i] = m[i] with { PhysicalType = PhysicalMaterialType.Ice, Roughness = 0.28f, Friction = 0.22f, Reflectivity = 0.50f, ReactiveFlags = MaterialReactiveFlags.Slippery };
				for (int i = 4; i < 8; i++)
					m[i] = m[i] with { PhysicalType = PhysicalMaterialType.Ice, Roughness = 0.20f, Friction = 0.18f, Reflectivity = 0.65f, ReactiveFlags = MaterialReactiveFlags.Slippery };
				for (int i = 8; i < 12; i++)
					m[i] = m[i] with { Emissiveness = 0.45f, Friction = 0.15f, ReactiveFlags = MaterialReactiveFlags.Emissive | MaterialReactiveFlags.Slippery | MaterialReactiveFlags.Conductive };
				break;

			case "arid":
				for (int i = 0; i < 4; i++)
					m[i] = m[i] with { PhysicalType = PhysicalMaterialType.Soil, Roughness = 0.95f, Friction = 0.72f, ReactiveFlags = MaterialReactiveFlags.None };
				break;

			case "aether":
				for (int i = 8; i < 12; i++)
					m[i] = m[i] with
					{
						Emissiveness = 0.90f,
						Reflectivity = 0.80f,
						ReactiveFlags = MaterialReactiveFlags.Emissive | MaterialReactiveFlags.Conductive | MaterialReactiveFlags.AetherReactive
					};
				break;

			case "ruin":
				for (int i = 0; i < 8; i++)
					m[i] = m[i] with
					{
						PhysicalType = PhysicalMaterialType.RuinBrick,
						Destructibility = DestructibilityTier.Reinforced,
						Hardness = 2.8f,
						Roughness = 0.74f,
						ReactiveFlags = MaterialReactiveFlags.None
					};
				break;
		}

		return m;
	}

	/// <summary>
	/// Extended 8x8 material table (64 entries) aligned 1:1 with PixelPaletteForge.BuildColors8x8:
	///   Rows 0–3, cols 0–3: identical to BuildForTheme (legacy 4x4 terrain contract).
	///   Rows 0–3, cols 4–7: extended lightened/darkened tonal variants.
	///   Row 4 (32–39): architecture masonry gradient (mortar -> dressed stone).
	///   Row 5 (40–47): carved trim &amp; accent inlays.
	///   Row 6 (48–55): character / StarShipAI hull bands (shadow, base, armor, trim, visor, accent, emissive, specular).
	///   Row 7 (56–63): 8-frame palette-cycling energy ramp.
	/// </summary>
	public static MaterialEntry[] BuildForTheme8x8(string? themeTag)
	{
		string theme = (themeTag ?? "lush").ToLowerInvariant();
		MaterialEntry[] base16 = BuildForTheme(themeTag);
		var m = new MaterialEntry[EntryCount8x8];

		// Rows 0–3: copy 4x4 contract verbatim into cols 0–3; derive tonal variants for cols 4–7.
		for (int row = 0; row < 4; row++)
		{
			for (int col = 0; col < 4; col++)
			{
				MaterialEntry src = base16[row * 4 + col];
				m[row * 8 + col] = src;

				bool lighter = col < 2;
				float roughDelta = lighter ? -0.05f : 0.05f;
				float bumpDelta = lighter ? 0.05f : -0.05f;
				m[row * 8 + (4 + col)] = src with
				{
					Roughness = Math.Clamp(src.Roughness + roughDelta, 0f, 1f),
					BumpHeight = Math.Clamp(src.BumpHeight + bumpDelta, 0f, 1f)
				};
			}
		}

		// Row 4 (32–39): architecture masonry gradient (deep mortar -> sunlit dressed stone).
		bool isFrost = theme == "frost";
		bool isVolcanic = theme == "volcanic";
		bool isAether = theme == "aether";
		for (int col = 0; col < 8; col++)
		{
			float t = col / 7f;
			m[4 * 8 + col] = new MaterialEntry(
				Roughness: isFrost ? Math.Clamp(0.42f - 0.14f * t, 0f, 1f) : Math.Clamp(0.88f - 0.18f * t, 0f, 1f),
				Emissiveness: 0.0f,
				Reflectivity: isFrost ? 0.45f + 0.20f * t : 0.12f + 0.10f * t,
				BumpHeight: 0.20f + 0.65f * t,
				PhysicalType: isFrost ? PhysicalMaterialType.Ice : PhysicalMaterialType.RuinBrick,
				Destructibility: DestructibilityTier.Reinforced,
				Hardness: 2.8f,
				Friction: isFrost ? 0.24f : 0.88f,
				ReactiveFlags: isFrost ? MaterialReactiveFlags.Slippery : MaterialReactiveFlags.None);
		}

		// Row 5 (40–47): carved trim, weathering, and gilded/accent inlays.
		for (int col = 0; col < 8; col++)
		{
			bool inlay = col >= 4;
			float t = inlay ? (col - 4) / 3f : col / 3f;
			MaterialReactiveFlags flags = inlay
				? (isAether ? MaterialReactiveFlags.Emissive | MaterialReactiveFlags.AetherReactive | MaterialReactiveFlags.Conductive : MaterialReactiveFlags.Conductive)
				: MaterialReactiveFlags.None;
			if (isVolcanic && inlay) flags |= MaterialReactiveFlags.HeatHazard;

			m[5 * 8 + col] = new MaterialEntry(
				Roughness: inlay ? Math.Clamp(0.42f - 0.14f * t, 0f, 1f) : 0.68f - 0.06f * t,
				Emissiveness: inlay ? (isAether ? 0.45f + 0.30f * t : 0.18f + 0.16f * t) : 0.05f * t,
				Reflectivity: inlay ? 0.55f + 0.25f * t : 0.28f + 0.12f * t,
				BumpHeight: 0.55f + 0.35f * t,
				PhysicalType: inlay ? PhysicalMaterialType.Crystal : PhysicalMaterialType.RuinBrick,
				Destructibility: DestructibilityTier.Reinforced,
				Hardness: inlay ? 3.0f : 2.6f,
				Friction: 0.78f,
				ReactiveFlags: flags);
		}

		// Row 6 (48–55): character / StarShipAI hull bands.
		// 0=shadow, 1=base, 2=armor, 3=trim, 4=visor, 5=accent, 6=emissive strip, 7=specular rim.
		m[6 * 8 + 0] = new(0.55f, 0.00f, 0.35f, 0.40f, PhysicalMaterialType.Metal, DestructibilityTier.Reinforced, 3.2f, 0.65f, MaterialReactiveFlags.Conductive);
		m[6 * 8 + 1] = new(0.45f, 0.00f, 0.48f, 0.50f, PhysicalMaterialType.Metal, DestructibilityTier.Reinforced, 3.2f, 0.62f, MaterialReactiveFlags.Conductive);
		m[6 * 8 + 2] = new(0.36f, 0.00f, 0.62f, 0.60f, PhysicalMaterialType.Metal, DestructibilityTier.Reinforced, 3.5f, 0.60f, MaterialReactiveFlags.Conductive);
		m[6 * 8 + 3] = new(0.28f, 0.05f, 0.74f, 0.68f, PhysicalMaterialType.Metal, DestructibilityTier.Reinforced, 3.5f, 0.58f, MaterialReactiveFlags.Conductive);
		m[6 * 8 + 4] = new(0.08f, 0.10f, 0.90f, 0.35f, PhysicalMaterialType.Crystal, DestructibilityTier.Reinforced, 2.8f, 0.35f, MaterialReactiveFlags.Conductive | MaterialReactiveFlags.Slippery);
		m[6 * 8 + 5] = new(0.24f, 0.65f, 0.78f, 0.72f, PhysicalMaterialType.Metal, DestructibilityTier.Reinforced, 3.2f, 0.52f, MaterialReactiveFlags.Emissive | MaterialReactiveFlags.AetherReactive | MaterialReactiveFlags.Conductive);
		m[6 * 8 + 6] = new(0.18f, 0.95f, 0.85f, 0.80f, PhysicalMaterialType.Crystal, DestructibilityTier.Reinforced, 3.0f, 0.50f, MaterialReactiveFlags.Emissive | MaterialReactiveFlags.AetherReactive | MaterialReactiveFlags.Conductive);
		m[6 * 8 + 7] = new(0.12f, 0.50f, 0.95f, 0.88f, PhysicalMaterialType.Metal, DestructibilityTier.Reinforced, 3.6f, 0.48f, MaterialReactiveFlags.Emissive | MaterialReactiveFlags.Conductive);

		// Row 7 (56–63): 8-frame palette-cycling energy ramp.
		MaterialReactiveFlags cycleFlags = MaterialReactiveFlags.Emissive | MaterialReactiveFlags.AetherReactive;
		if (isVolcanic) cycleFlags |= MaterialReactiveFlags.HeatHazard;
		for (int col = 0; col < 8; col++)
		{
			float phase = (col / 8f) * (MathF.PI * 2f);
			float wave = 0.5f + 0.5f * MathF.Sin(phase);
			m[7 * 8 + col] = new MaterialEntry(
				Roughness: Math.Clamp(0.32f - 0.16f * wave, 0f, 1f),
				Emissiveness: Math.Clamp(0.55f + 0.45f * wave, 0f, 1f),
				Reflectivity: Math.Clamp(0.60f + 0.30f * wave, 0f, 1f),
				BumpHeight: Math.Clamp(0.45f + 0.45f * wave, 0f, 1f),
				PhysicalType: isVolcanic ? PhysicalMaterialType.Magma : PhysicalMaterialType.Crystal,
				Destructibility: DestructibilityTier.Reinforced,
				Hardness: 2.2f,
				Friction: 0.45f,
				ReactiveFlags: cycleFlags);
		}

		return m;
	}

	/// <summary>Clamped/safe lookup preventing out-of-range exceptions on invalid indices.</summary>
	public static MaterialEntry GetSafe(IReadOnlyList<MaterialEntry>? table, int index)
	{
		if (table == null || table.Count == 0)
			return Fallback;

		int clamped = Math.Clamp(index, 0, table.Count - 1);
		return table[clamped];
	}

	/// <summary>
	/// Evaluates mining/destruction against Destructibility and Hardness.
	/// Returns false when the material cannot be broken (e.g. Indestructible bedrock).
	/// </summary>
	public static bool CanBreak(MaterialEntry entry, float toolPower, out float effectiveDamage)
	{
		if (entry.Destructibility == DestructibilityTier.Indestructible || toolPower <= 0f)
		{
			effectiveDamage = 0f;
			return false;
		}

		float hardness = MathF.Max(0.25f, entry.Hardness);
		effectiveDamage = toolPower / hardness;
		return effectiveDamage > 0f;
	}
}
