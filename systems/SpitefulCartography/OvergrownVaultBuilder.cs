using System;
using System.Collections.Generic;
using System.Numerics;

namespace CelestialHearts2.Systems.SpitefulCartography;

public sealed class VaultLayout
{
	public float ApproachYaw { get; init; }
	public float DoorwayHalfWidth { get; init; }
	public float DoorwayHeight { get; init; }
	public float DomeRadius { get; init; }
	public Vector3[] RimPillars { get; init; } = Array.Empty<Vector3>();
	public Vector3[] ThresholdCrystals { get; init; } = Array.Empty<Vector3>();
}

/// <summary>
/// Pure C# generator for "Puffed Cube + Wang Tile" Overgrown Vaults (zero GodotSharp dependency).
/// Evaluates an independent 50% selection gate on features not claimed by the full Wang Ruin Blueprint mode,
/// lays out a clear -Z doorway corridor, and carves a matching archway notch into a 6-face spherified dome.
/// </summary>
public static class OvergrownVaultBuilder
{
	private const ulong VaultGateSalt = 0xA5A5A5A55A5A5A5AUL;

	/// <summary>
	/// Independent gate on remaining cells NOT already assigned to full Wang-tile Ruin Blueprint mode.
	/// At default ratio 0.50 uses (hash &amp; 1UL) == 0 for bit-exact parity.
	/// </summary>
	public static bool ShouldUseOvergrownVault(int worldSeed, string? zoneId, int cellX, int cellZ, float ratio = 0.50f)
	{
		ulong baseSeed = CombineSeed64((ulong)(uint)worldSeed, $"{zoneId ?? ""}:vault_cell:{cellX}:{cellZ}");
		ulong h = SplitMix64(baseSeed ^ VaultGateSalt);
		if (MathF.Abs(ratio - 0.50f) < 0.001f)
			return (h & 1UL) == 0UL;
		if (ratio <= 0f) return false;
		if (ratio >= 1f) return true;
		return (h & 0xFFFFUL) < (ulong)(ratio * 65536f);
	}

	/// <summary>
	/// Independent 50/50 gate on remaining named WorldFeatureSites.
	/// </summary>
	public static bool ShouldUseOvergrownVaultForSite(int worldSeed, string? siteId)
	{
		ulong baseSeed = CombineSeed64((ulong)(uint)worldSeed, $"vault_site:{siteId ?? ""}");
		return (SplitMix64(baseSeed ^ VaultGateSalt) & 1UL) == 0UL;
	}

	/// <summary>
	/// True if local XZ falls inside the unobstructed cave throat or -Z approach corridor.
	/// </summary>
	public static bool IsInsideDoorwayCorridor(float localX, float localZ, float doorwayHalfWidth, float throatRadius)
	{
		if (localX * localX + localZ * localZ < throatRadius * throatRadius)
			return true;

		return localZ <= 0.25f && MathF.Abs(localX) <= doorwayHalfWidth;
	}

	/// <summary>
	/// Builds a compact local Wang-aligned vault layout keeping the local -Z doorway strictly clear.
	/// </summary>
	public static VaultLayout BuildVaultLayout(
		int worldSeed,
		string? siteId,
		float entranceRadius = 3.5f,
		float domeRadius = 6.5f)
	{
		ulong h = CombineSeed64((ulong)(uint)worldSeed, $"vault_layout:{siteId ?? ""}");
		// Snap approach yaw to 90-degree herringbone cardinal directions.
		float approachYaw = (h & 3UL) * (MathF.PI * 0.5f);
		float safeEntrance = MathF.Max(2.0f, entranceRadius);
		float safeDome = MathF.Max(safeEntrance + 2.0f, domeRadius);
		float doorHalfW = MathF.Max(safeEntrance * 0.95f, 3.0f);
		float doorH = MathF.Max(4.2f, safeDome * 0.72f);

		var rim = new List<Vector3>(4);
		var crystals = new List<Vector3>(8);

		// Place 4 rim pillars around the rear/sides (angles 35..325 deg, excluding -Z doorway at 0 deg).
		float[] pillarAnglesDeg = { 70f, 145f, 215f, 290f };
		for (int i = 0; i < pillarAnglesDeg.Length; i++)
		{
			float jitter = (((SplitMix64(h + (ulong)i) & 0xFFUL) / 255f) - 0.5f) * 14f;
			float rad = (pillarAnglesDeg[i] + jitter) * (MathF.PI / 180f);
			float r = safeDome + 1.8f + ((i % 2) * 0.9f);
			float px = MathF.Sin(rad) * r;
			float pz = -MathF.Cos(rad) * r;

			if (!IsInsideDoorwayCorridor(px, pz, doorHalfW + 0.5f, safeEntrance))
				rim.Add(new Vector3(px, 0f, pz));
		}

		// Place 3..8 threshold crystals flanking the doorway entrance and outer dome rim.
		int crystalCount = 3 + (int)(SplitMix64(h ^ 0x51C3UL) % 6UL);
		for (int i = 0; i < crystalCount; i++)
		{
			float side = (i % 2 == 0) ? -1f : 1f;
			float rank = (i / 2);
			float cx = side * (doorHalfW + 0.9f + rank * 0.75f);
			float cz = -(safeDome * 0.55f + rank * 0.9f);

			if (!IsInsideDoorwayCorridor(cx, cz, doorHalfW + 0.25f, safeEntrance))
				crystals.Add(new Vector3(cx, 0f, cz));
		}

		return new VaultLayout
		{
			ApproachYaw = approachYaw,
			DoorwayHalfWidth = doorHalfW,
			DoorwayHeight = doorH,
			DomeRadius = safeDome,
			RimPillars = rim.ToArray(),
			ThresholdCrystals = crystals.ToArray()
		};
	}

	/// <summary>
	/// Builds a 6-face analytic spherified-cube vault dome with clipped -Y floor hemisphere
	/// and a carved local -Z archway notch so the entrance remains fully walkable.
	/// </summary>
	public static RawSpherifiedMesh BuildVaultDomeRawMesh(
		int seed,
		float radius = 6.5f,
		int subdivisions = 8,
		float doorwayHalfWidth = 3.2f,
		float doorwayHeight = 4.6f)
	{
		var profile = new SpherifiedBodyProfile(
			SpherifiedBodyKind.Asteroid,
			Math.Clamp(subdivisions, 6, 16),
			BaseRadius: radius,
			ScaleXYZ: new Vector3(1.0f, 0.92f, 1.0f),
			NoiseFrequency: 2.1f,
			NoiseAmplitude: 0.24f,
			TerraceSteps: 5,
			FlatShaded: true);

		RawSpherifiedMesh full = SpherifiedCubeMath.BuildRawMesh(seed, profile);
		var verts = new List<Vector3>(full.Vertices.Length);
		var norms = new List<Vector3>(full.Normals.Length);
		var uvs = new List<Vector2>(full.Uvs.Length);
		var indices = new List<int>(full.Indices.Length);

		for (int i = 0; i < full.Indices.Length; i += 3)
		{
			int i0 = full.Indices[i];
			int i1 = full.Indices[i + 1];
			int i2 = full.Indices[i + 2];
			Vector3 v0 = full.Vertices[i0];
			Vector3 v1 = full.Vertices[i1];
			Vector3 v2 = full.Vertices[i2];
			Vector3 c = (v0 + v1 + v2) / 3f;

			// Clip bottom hemisphere so dome sits half-buried in terrain.
			if (c.Y < -0.35f)
				continue;

			// Carve open archway notch along local -Z facing the Wang-tile approach corridor.
			if (c.Z < 0f && MathF.Abs(c.X) < doorwayHalfWidth && c.Y < doorwayHeight)
				continue;

			int b = verts.Count;
			verts.Add(v0); verts.Add(v1); verts.Add(v2);
			norms.Add(full.Normals[i0]); norms.Add(full.Normals[i1]); norms.Add(full.Normals[i2]);
			uvs.Add(full.Uvs[i0]); uvs.Add(full.Uvs[i1]); uvs.Add(full.Uvs[i2]);
			indices.Add(b); indices.Add(b + 1); indices.Add(b + 2);
		}

		return new RawSpherifiedMesh
		{
			Vertices = verts.ToArray(),
			Normals = norms.ToArray(),
			Uvs = uvs.ToArray(),
			Indices = indices.ToArray(),
			SurfaceSamples = full.SurfaceSamples
		};
	}

	private static ulong SplitMix64(ulong seed)
	{
		unchecked
		{
			ulong z = seed + 0x9E3779B97F4A7C15UL;
			z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
			z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
			return z ^ (z >> 31);
		}
	}

	private static ulong Fnv1a64(string? value)
	{
		const ulong offsetBasis = 14695981039346656037UL;
		const ulong prime = 1099511628211UL;
		unchecked
		{
			ulong hash = offsetBasis;
			if (value != null)
			{
				for (int i = 0; i < value.Length; i++)
				{
					hash ^= value[i];
					hash *= prime;
				}
			}
			return hash;
		}
	}

	private static ulong CombineSeed64(ulong seed, string key) =>
		SplitMix64(seed ^ SplitMix64(Fnv1a64(key)));
}
