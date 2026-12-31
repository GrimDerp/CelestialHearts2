using Godot;
using System;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Lightweight recipe profile consumed by SkylineClusterSpawner (replaces missing ZoneRecipeProfile).
/// </summary>
public readonly record struct SkylineClusterRecipe(
	ulong Seed,
	int[] AccentOrder
)
{
	public static SkylineClusterRecipe Default(int worldSeed, string zoneId) => new(
		CartographerMath.CombineSeed64((ulong)(uint)worldSeed, $"cluster:{zoneId ?? ""}"),
		new[] { 8, 9, 10, 11 });
}

/// <summary>
/// Claims a hero pillar + Halton-distributed satellite ruins from SkylineScatter's shared pool.
/// Fails gracefully (returns false, zero leaked slots) when the pool runs low.
/// </summary>
public static class SkylineClusterSpawner
{
	public struct ClusterHandle
	{
		public int ClusterId;
		public Vector3 Center;
		public List<int> SlotIndices;
	}

	public static bool TrySpawnCluster(
		List<SkylineScatter.ScatterSlot> pool,
		SkylineClusterRecipe recipe,
		Color[] palette16,
		ArrayMesh[] zoneMeshes,
		int clusterIndex,
		Vector3 siteCenter,
		Func<float, float, float> sampleGroundY,
		out ClusterHandle handle,
		Func<float, float, bool> isExcludedWorldXZ = null,
		HashSet<string> destroyedKeys = null)
	{
		handle = default;
		if (pool == null || pool.Count == 0)
			return false;

		if (isExcludedWorldXZ != null && isExcludedWorldXZ(siteCenter.X, siteCenter.Z))
			return false;

		ulong clusterSeed = CartographerMath.SplitMix64(recipe.Seed ^ ((ulong)(uint)clusterIndex * 0x9E3779B97F4A7C15UL));
		var rng = new RandomNumberGenerator { Seed = clusterSeed };
		int satelliteCount = rng.RandiRange(2, 4);
		int totalNeeded = 1 + satelliteCount;

		var claimed = new List<SkylineScatter.ScatterSlot>(totalNeeded);
		for (int i = 0; i < pool.Count && claimed.Count < totalNeeded; i++)
		{
			if (!pool[i].InUse)
				claimed.Add(pool[i]);
		}

		if (claimed.Count < totalNeeded)
			return false;

		int[] accentOrder = recipe.AccentOrder != null && recipe.AccentOrder.Length >= 4
			? recipe.AccentOrder
			: new[] { 8, 9, 10, 11 };

		var slotIndices = new List<int>(totalNeeded);
		int heroAccent = accentOrder[Mathf.PosMod(clusterIndex, accentOrder.Length)];
		int satAccent = accentOrder[Mathf.PosMod(clusterIndex + 1, accentOrder.Length)];
		bool hasMeshes = zoneMeshes != null && zoneMeshes.Length > 0;

		// 1. Configure HERO ruin monolith / colonnade anchor.
		var hero = claimed[0];
		hero.InUse = true;
		slotIndices.Add(hero.Index);

		float heroGroundY = sampleGroundY != null ? sampleGroundY(siteCenter.X, siteCenter.Z) : siteCenter.Y;
		float heroH = rng.RandfRange(7.5f, 16.0f);
		float heroW = rng.RandfRange(2.2f, 4.2f);
		hero.GroundY = heroGroundY;
		hero.TargetHeight = heroH;
		hero.TargetScale = new Vector3(heroW, heroH, heroW);
		hero.TargetY = heroGroundY + heroH * 0.5f - 0.6f;
		hero.GrowProgress = 0f;
		hero.IsGrowing = true;
		hero.Box.Scale = new Vector3(heroW, heroH * 0.05f, heroW);
		hero.Box.GlobalPosition = new Vector3(siteCenter.X, heroGroundY, siteCenter.Z);
		hero.Box.Rotation = new Vector3(
			rng.RandfRange(-0.04f, 0.04f),
			rng.RandfRange(0f, Mathf.Tau),
			rng.RandfRange(-0.04f, 0.04f));

		if (hasMeshes)
			hero.Box.Mesh = zoneMeshes[Mathf.PosMod(clusterIndex, zoneMeshes.Length)];

		hero.Box.Visible = true;
		string heroKey = $"cl:{clusterIndex}:hero:{hero.Index}";
		bool heroDestroyed = destroyedKeys != null && destroyedKeys.Contains(heroKey);
		float heroHp = Mathf.Clamp(heroW * heroH * 0.45f, 45f, 360f);
		hero.PersistKey = heroKey;
		hero.MaxHp = heroHp;
		hero.Hp = heroDestroyed ? 0f : heroHp;
		if (hero.HitBody != null)
		{
			hero.HitBody.PersistKey = heroKey;
			hero.HitBody.MaxHp = heroHp;
			hero.HitBody.CurrentHp = hero.Hp;
			hero.HitBody.CollisionLayer = heroDestroyed ? 0u : 1u;
		}
		if (heroDestroyed)
			hero.Box.Visible = false;
		if (hero.Beacon != null)
		{
			hero.Beacon.LightColor = SamplePalette(palette16, heroAccent);
			hero.Beacon.LightEnergy = 9.5f;
			hero.Beacon.Position = new Vector3(0f, 0.5f + (1f / Mathf.Max(heroH, 0.1f)), 0f);
			hero.Beacon.Visible = true;
		}

		// 2. Configure SATELLITE weathered pillars via 2D Halton sequence (base 2 = angle, base 3 = radius).
		const float innerRadius = 3.2f;
		const float outerRadius = 7.8f;
		int haltonOffset = (Math.Abs(clusterIndex) * 7) + 1;

		for (int s = 0; s < satelliteCount; s++)
		{
			var sat = claimed[1 + s];
			int hIdx = haltonOffset + s;
			float angle = Halton(hIdx, 2) * Mathf.Tau;
			float radius = Mathf.Lerp(innerRadius, outerRadius, Halton(hIdx, 3));
			float wx = siteCenter.X + Mathf.Cos(angle) * radius;
			float wz = siteCenter.Z + Mathf.Sin(angle) * radius;

			if (isExcludedWorldXZ != null && isExcludedWorldXZ(wx, wz))
				continue;

			sat.InUse = true;
			slotIndices.Add(sat.Index);

			float wy = sampleGroundY != null ? sampleGroundY(wx, wz) : siteCenter.Y;
			Vector3 toHero = (siteCenter - new Vector3(wx, wy, wz)).Normalized();
			float lean = rng.RandfRange(-0.14f, 0.18f);
			float distFactor = 1.0f - ((radius - innerRadius) / (outerRadius - innerRadius)) * 0.35f;

			float satW = rng.RandfRange(1.2f, 2.6f) * distFactor;
			float satH = rng.RandfRange(3.2f, 9.5f) * distFactor;
			sat.GroundY = wy;
			sat.TargetHeight = satH;
			sat.TargetScale = new Vector3(satW, satH, satW);
			sat.TargetY = wy + satH * 0.5f - 0.45f;
			sat.GrowProgress = 0f;
			sat.IsGrowing = true;
			sat.Box.Scale = new Vector3(satW, satH * 0.05f, satW);
			sat.Box.GlobalPosition = new Vector3(wx, wy, wz);
			sat.Box.Rotation = new Vector3(
				toHero.Z * lean,
				rng.RandfRange(0f, Mathf.Tau),
				-toHero.X * lean);

			if (hasMeshes)
				sat.Box.Mesh = zoneMeshes[Mathf.PosMod(clusterIndex + 1 + (s % 2), zoneMeshes.Length)];

			sat.Box.Visible = true;
			string satKey = $"cl:{clusterIndex}:sat:{s}:{sat.Index}";
			bool satDestroyed = destroyedKeys != null && destroyedKeys.Contains(satKey);
			float satHp = Mathf.Clamp(satW * satH * 0.45f, 30f, 220f);
			sat.PersistKey = satKey;
			sat.MaxHp = satHp;
			sat.Hp = satDestroyed ? 0f : satHp;
			if (sat.HitBody != null)
			{
				sat.HitBody.PersistKey = satKey;
				sat.HitBody.MaxHp = satHp;
				sat.HitBody.CurrentHp = sat.Hp;
				sat.HitBody.CollisionLayer = satDestroyed ? 0u : 1u;
			}
			if (satDestroyed)
				sat.Box.Visible = false;
			if (sat.Beacon != null)
			{
				sat.Beacon.LightColor = SamplePalette(palette16, satAccent);
				sat.Beacon.Visible = false;
			}
		}

		handle = new ClusterHandle
		{
			ClusterId = clusterIndex,
			Center = siteCenter,
			SlotIndices = slotIndices
		};
		return true;
	}

	public static void RecycleCluster(List<SkylineScatter.ScatterSlot> pool, in ClusterHandle handle)
	{
		if (pool == null || handle.SlotIndices == null)
			return;

		for (int i = 0; i < handle.SlotIndices.Count; i++)
		{
			int idx = handle.SlotIndices[i];
			if (idx < 0 || idx >= pool.Count)
				continue;

			var slot = pool[idx];
			slot.InUse = false;
			if (slot.HitBody != null)
				slot.HitBody.CollisionLayer = 0;
			if (slot.Box != null && GodotObject.IsInstanceValid(slot.Box))
				slot.Box.Visible = false;
			if (slot.Beacon != null && GodotObject.IsInstanceValid(slot.Beacon))
				slot.Beacon.Visible = false;
		}
	}

	public static float Halton(int index, int baseValue)
	{
		float f = 1f, r = 0f;
		int i = index;
		while (i > 0)
		{
			f /= baseValue;
			r += f * (i % baseValue);
			i /= baseValue;
		}
		return r;
	}

	private static Color SamplePalette(Color[] palette, int index)
	{
		if (palette == null || palette.Length == 0)
			return Colors.Cyan;
		return palette[Mathf.PosMod(index, palette.Length)];
	}
}
