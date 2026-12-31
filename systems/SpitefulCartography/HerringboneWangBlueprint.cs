using System;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.SpitefulCartography;

public enum RuinTileRole : byte
{
	OpenGround    = 0,
	ColonnadeWall = 1,
	PlazaEdge     = 2,
	BreachPath    = 3,
	AnomalySocket = 4
}

public enum RuinOrientation : byte
{
	Horizontal = 0, // 2x1 macro-tile: (ox, oz) and (ox + 1, oz)
	Vertical   = 1  // 1x2 macro-tile: (ox, oz) and (ox, oz + 1)
}

public readonly record struct RuinBlueprintTile(
	int OriginX,
	int OriginZ,
	RuinOrientation Orientation,
	int HalfIndex,
	int NorthEdgeA,
	int NorthEdgeB,
	int SouthEdgeA,
	int SouthEdgeB,
	int WestEdgeA,
	int WestEdgeB,
	int EastEdgeA,
	int EastEdgeB,
	int TemplateId,
	RuinTileRole Role
);

public readonly record struct RuinBlueprintAnchor(
	float LocalX,
	float LocalZ,
	RuinTileRole Role,
	int TemplateId
);

/// <summary>
/// Pure C# Sean Barrett Herringbone Wang Tile "Ruin Blueprint" generator.
/// Zero GodotSharp dependencies so it runs cleanly in headless unit tests and worker threads.
/// Global integer tile coordinates stitch seamlessly across SpitefulCartographer chunk boundaries.
/// </summary>
public sealed class RuinBlueprint
{
	public const int EdgeColorCount = 5; // OpenGround, ColonnadeWall, PlazaEdge, BreachPath, AnomalySocket
	public const int TemplateCount = 16;

	public int WorldSeed { get; }
	public string ZoneId { get; }
	public int CellX { get; }
	public int CellZ { get; }
	public float ChunkWorldSize { get; }
	public float TileSize { get; }
	public int TilesPerAxis { get; }

	public IReadOnlyList<RuinBlueprintAnchor> ClusterAnchors { get; }
	public IReadOnlyList<RuinBlueprintAnchor> AnomalyPoints { get; }

	private readonly RuinTileRole[] _roles;

	internal RuinBlueprint(
		int worldSeed,
		string zoneId,
		int cellX,
		int cellZ,
		float chunkWorldSize,
		float tileSize,
		int tilesPerAxis,
		RuinTileRole[] roles,
		List<RuinBlueprintAnchor> clusterAnchors,
		List<RuinBlueprintAnchor> anomalyPoints)
	{
		WorldSeed = worldSeed;
		ZoneId = zoneId;
		CellX = cellX;
		CellZ = cellZ;
		ChunkWorldSize = chunkWorldSize;
		TileSize = tileSize;
		TilesPerAxis = tilesPerAxis;
		_roles = roles;
		ClusterAnchors = clusterAnchors;
		AnomalyPoints = anomalyPoints;
	}

	public RuinTileRole SampleTileRole(float localX, float localZ)
	{
		int tx = Math.Clamp((int)MathF.Floor(localX / TileSize), 0, TilesPerAxis - 1);
		int tz = Math.Clamp((int)MathF.Floor(localZ / TileSize), 0, TilesPerAxis - 1);
		return _roles[tz * TilesPerAxis + tx];
	}

	public bool IsWallOrEdge(float localX, float localZ)
	{
		RuinTileRole role = SampleTileRole(localX, localZ);
		return role == RuinTileRole.ColonnadeWall || role == RuinTileRole.PlazaEdge;
	}

	public bool IsCourtyardOrBreach(float localX, float localZ)
	{
		RuinTileRole role = SampleTileRole(localX, localZ);
		return role == RuinTileRole.OpenGround || role == RuinTileRole.BreachPath;
	}
}

public static class HerringboneWangBlueprint
{
	public const float DefaultTileSize = 32f;
	public const int DefaultMaxClusterAnchors = 12;
	public const int DefaultMaxAnomalyPoints = 16;

	/// <summary>
	/// Deterministic split gate for chunks. At default ratio 0.50 uses (hash &amp; 1UL) == 0 for bit-exact parity.
	/// </summary>
	public static bool ShouldUseRuinBlueprint(int worldSeed, string? zoneId, int cellX, int cellZ, float ratio = 0.75f)
	{
		ulong h = CombineSeed64((ulong)(uint)worldSeed, $"{zoneId ?? ""}:ruin_gate:{cellX}:{cellZ}");
		if (MathF.Abs(ratio - 0.50f) < 0.001f)
			return (h & 1UL) == 0UL;
		if (ratio <= 0f) return false;
		if (ratio >= 1f) return true;
		return (h & 0xFFFFUL) < (ulong)(ratio * 65536f);
	}

	/// <summary>
	/// Deterministic 50/50 split gate for named WorldFeatureSites.
	/// </summary>
	public static bool ShouldUseRuinBlueprintForSite(int worldSeed, string? siteId)
	{
		ulong h = CombineSeed64((ulong)(uint)worldSeed, $"ruin_site:{siteId ?? ""}");
		return (h & 1UL) == 0UL;
	}

	/// <summary>
	/// Evaluates the unique 2x1 horizontal / 1x2 vertical herringbone Wang tile at global tile coords (tx, tz).
	/// Neighboring tiles always share identical edge color IDs across chunk boundaries.
	/// </summary>
	public static RuinBlueprintTile GetTileForGlobalCell(int worldSeed, string? zoneId, int tx, int tz)
	{
		int m = PosMod(tx - tz, 4);
		RuinOrientation orient;
		int ox, oz, half;

		switch (m)
		{
			case 0:
				orient = RuinOrientation.Horizontal; ox = tx; oz = tz; half = 0; break;
			case 1:
				orient = RuinOrientation.Horizontal; ox = tx - 1; oz = tz; half = 1; break;
			case 3:
				orient = RuinOrientation.Vertical; ox = tx; oz = tz; half = 0; break;
			default: // 2
				orient = RuinOrientation.Vertical; ox = tx; oz = tz - 1; half = 1; break;
		}

		int nA, nB, sA, sB, wA, wB, eA, eB;
		if (orient == RuinOrientation.Horizontal)
		{
			nA = HashEdge(worldSeed, zoneId, 'H', ox, oz);
			nB = HashEdge(worldSeed, zoneId, 'H', ox + 1, oz);
			sA = HashEdge(worldSeed, zoneId, 'H', ox, oz + 1);
			sB = HashEdge(worldSeed, zoneId, 'H', ox + 1, oz + 1);
			wA = wB = HashEdge(worldSeed, zoneId, 'V', ox, oz);
			eA = eB = HashEdge(worldSeed, zoneId, 'V', ox + 2, oz);
		}
		else
		{
			nA = nB = HashEdge(worldSeed, zoneId, 'H', ox, oz);
			sA = sB = HashEdge(worldSeed, zoneId, 'H', ox, oz + 2);
			wA = HashEdge(worldSeed, zoneId, 'V', ox, oz);
			wB = HashEdge(worldSeed, zoneId, 'V', ox, oz + 1);
			eA = HashEdge(worldSeed, zoneId, 'V', ox + 1, oz);
			eB = HashEdge(worldSeed, zoneId, 'V', ox + 1, oz + 1);
		}

		int templateId = (nA + nB * 2 + sA * 3 + wA * 5 + eA * 7) % RuinBlueprint.TemplateCount;
		RuinTileRole role = DeriveRole(nA, nB, sA, sB, wA, wB, eA, eB, half);

		return new RuinBlueprintTile(ox, oz, orient, half, nA, nB, sA, sB, wA, wB, eA, eB, templateId, role);
	}

	/// <summary>
	/// Builds a lightweight RuinBlueprint for a chunk using integer hashing only (zero FastNoiseLite/mesh allocations).
	/// Positions failing isExcludedWorldXZ(worldX, worldZ) (e.g. cave entrances) are omitted from anchors/anomalies.
	/// </summary>
	public static RuinBlueprint BuildForChunk(
		int worldSeed,
		string? zoneId,
		int cellX,
		int cellZ,
		float chunkWorldSize,
		float tileSize = DefaultTileSize,
		Func<float, float, bool>? isExcludedWorldXZ = null,
		int maxClusterAnchors = DefaultMaxClusterAnchors,
		int maxAnomalyPoints = DefaultMaxAnomalyPoints)
	{
		float safeTileSize = MathF.Max(4f, tileSize);
		int tilesPerAxis = Math.Max(1, (int)MathF.Round(chunkWorldSize / safeTileSize));
		float actualTileSize = chunkWorldSize / tilesPerAxis;

		int globalBaseX = cellX * tilesPerAxis;
		int globalBaseZ = cellZ * tilesPerAxis;
		float worldOriginX = cellX * chunkWorldSize;
		float worldOriginZ = cellZ * chunkWorldSize;

		var roles = new RuinTileRole[tilesPerAxis * tilesPerAxis];
		var clusterAnchors = new List<RuinBlueprintAnchor>(maxClusterAnchors);
		var anomalyPoints = new List<RuinBlueprintAnchor>(maxAnomalyPoints);

		for (int lz = 0; lz < tilesPerAxis; lz++)
		{
			for (int lx = 0; lx < tilesPerAxis; lx++)
			{
				RuinBlueprintTile tile = GetTileForGlobalCell(worldSeed, zoneId, globalBaseX + lx, globalBaseZ + lz);
				roles[lz * tilesPerAxis + lx] = tile.Role;

				float localX = (lx + 0.5f) * actualTileSize;
				float localZ = (lz + 0.5f) * actualTileSize;
				float worldX = worldOriginX + localX;
				float worldZ = worldOriginZ + localZ;

				if (isExcludedWorldXZ != null && isExcludedWorldXZ(worldX, worldZ))
					continue;

				if (tile.HalfIndex == 0 &&
					(tile.Role == RuinTileRole.ColonnadeWall || tile.Role == RuinTileRole.PlazaEdge) &&
					clusterAnchors.Count < maxClusterAnchors)
				{
					clusterAnchors.Add(new RuinBlueprintAnchor(localX, localZ, tile.Role, tile.TemplateId));
				}
				else if (tile.Role == RuinTileRole.AnomalySocket && anomalyPoints.Count < maxAnomalyPoints)
				{
					anomalyPoints.Add(new RuinBlueprintAnchor(localX, localZ, tile.Role, tile.TemplateId));
				}
			}
		}

		return new RuinBlueprint(
			worldSeed,
			zoneId ?? string.Empty,
			cellX,
			cellZ,
			chunkWorldSize,
			actualTileSize,
			tilesPerAxis,
			roles,
			clusterAnchors,
			anomalyPoints);
	}

	private static RuinTileRole DeriveRole(
		int nA, int nB, int sA, int sB, int wA, int wB, int eA, int eB, int half)
	{
		// Deterministic majority / priority mapping from edge colors to ruin structural role.
		if (nA == (int)RuinTileRole.AnomalySocket || eA == (int)RuinTileRole.AnomalySocket ||
			(half == 1 && (sB == (int)RuinTileRole.AnomalySocket || wB == (int)RuinTileRole.AnomalySocket)))
		{
			return RuinTileRole.AnomalySocket;
		}

		int wallCount =
			(nA == (int)RuinTileRole.ColonnadeWall ? 1 : 0) +
			(nB == (int)RuinTileRole.ColonnadeWall ? 1 : 0) +
			(sA == (int)RuinTileRole.ColonnadeWall ? 1 : 0) +
			(sB == (int)RuinTileRole.ColonnadeWall ? 1 : 0) +
			(wA == (int)RuinTileRole.ColonnadeWall ? 1 : 0) +
			(eA == (int)RuinTileRole.ColonnadeWall ? 1 : 0);

		if (wallCount >= 2)
			return RuinTileRole.ColonnadeWall;

		if (wA == (int)RuinTileRole.PlazaEdge || eB == (int)RuinTileRole.PlazaEdge)
			return RuinTileRole.PlazaEdge;

		if (nA == (int)RuinTileRole.BreachPath || sA == (int)RuinTileRole.BreachPath)
			return RuinTileRole.BreachPath;

		return RuinTileRole.OpenGround;
	}

	private static int HashEdge(int worldSeed, string? zoneId, char axis, int ex, int ey)
	{
		ulong h = CombineSeed64((ulong)(uint)worldSeed, $"{zoneId ?? ""}:hbw:{axis}:{ex}:{ey}");
		return (int)(h % RuinBlueprint.EdgeColorCount);
	}

	private static int PosMod(int x, int m)
	{
		int r = x % m;
		return r < 0 ? r + m : r;
	}

	// Mirrors CartographerMath.SplitMix64 / Fnv1a64 / CombineSeed64 with zero Godot dependency.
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
