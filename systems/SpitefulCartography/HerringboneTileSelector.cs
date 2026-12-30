using Godot;

namespace CelestialHearts2.Systems.SpitefulCartography;

public enum HerringboneOrientation
{
	Horizontal, // 2x1 macro-tile: (origin.X, origin.Y) and (origin.X + 1, origin.Y)
	Vertical    // 1x2 macro-tile: (origin.X, origin.Y) and (origin.X, origin.Y + 1)
}

/// <summary>
/// Deterministic Sean Barrett herringbone Wang tile descriptor for a grid cell.
/// Horizontal macro-tiles expose 6 unit edges (2 north, 2 south, 1 west, 1 east).
/// Vertical macro-tiles expose 6 unit edges (1 north, 1 south, 2 west, 2 east).
/// Shared edges always hash to identical color IDs between neighboring tiles.
/// </summary>
public readonly record struct HerringboneTileInfo(
	Vector2I Origin,
	HerringboneOrientation Orientation,
	int HalfIndex, // 0 = origin cell, 1 = second cell of the 2x1 / 1x2 macro-tile
	int NorthEdgeA,
	int NorthEdgeB,
	int SouthEdgeA,
	int SouthEdgeB,
	int WestEdgeA,
	int WestEdgeB,
	int EastEdgeA,
	int EastEdgeB
);

/// <summary>
/// Pure, allocation-free Sean Barrett herringbone Wang tile selector (2x1 H / 1x2 V).
/// Uses CartographerMath.CombineSeed64 for deterministic edge colors (no System.Random).
/// </summary>
public static class HerringboneTileSelector
{
	public const int DefaultEdgeColorCount = 4;

	/// <summary>
	/// Returns the unique 2x1 / 1x2 macro-tile origin, orientation, and deterministic
	/// shared edge color IDs covering the given cell.
	/// </summary>
	public static HerringboneTileInfo GetTileForCell(
		int worldSeed,
		string zoneId,
		Vector2I cell,
		int edgeColorCount = DefaultEdgeColorCount)
	{
		int colors = Mathf.Max(1, edgeColorCount);
		int m = Mathf.PosMod(cell.X - cell.Y, 4);

		HerringboneOrientation orientation;
		Vector2I origin;
		int halfIndex;

		switch (m)
		{
			case 0:
				orientation = HerringboneOrientation.Horizontal;
				origin = cell;
				halfIndex = 0;
				break;
			case 1:
				orientation = HerringboneOrientation.Horizontal;
				origin = new Vector2I(cell.X - 1, cell.Y);
				halfIndex = 1;
				break;
			case 3:
				orientation = HerringboneOrientation.Vertical;
				origin = cell;
				halfIndex = 0;
				break;
			default: // 2
				orientation = HerringboneOrientation.Vertical;
				origin = new Vector2I(cell.X, cell.Y - 1);
				halfIndex = 1;
				break;
		}

		if (orientation == HerringboneOrientation.Horizontal)
		{
			// Horizontal 2x1 spans (ox, oy) and (ox+1, oy)
			int nA = HashEdge(worldSeed, zoneId, 'H', origin.X, origin.Y, colors);
			int nB = HashEdge(worldSeed, zoneId, 'H', origin.X + 1, origin.Y, colors);
			int sA = HashEdge(worldSeed, zoneId, 'H', origin.X, origin.Y + 1, colors);
			int sB = HashEdge(worldSeed, zoneId, 'H', origin.X + 1, origin.Y + 1, colors);
			int w = HashEdge(worldSeed, zoneId, 'V', origin.X, origin.Y, colors);
			int e = HashEdge(worldSeed, zoneId, 'V', origin.X + 2, origin.Y, colors);
			return new HerringboneTileInfo(origin, orientation, halfIndex, nA, nB, sA, sB, w, w, e, e);
		}
		else
		{
			// Vertical 1x2 spans (ox, oy) and (ox, oy+1)
			int n = HashEdge(worldSeed, zoneId, 'H', origin.X, origin.Y, colors);
			int s = HashEdge(worldSeed, zoneId, 'H', origin.X, origin.Y + 2, colors);
			int wA = HashEdge(worldSeed, zoneId, 'V', origin.X, origin.Y, colors);
			int wB = HashEdge(worldSeed, zoneId, 'V', origin.X, origin.Y + 1, colors);
			int eA = HashEdge(worldSeed, zoneId, 'V', origin.X + 1, origin.Y, colors);
			int eB = HashEdge(worldSeed, zoneId, 'V', origin.X + 1, origin.Y + 1, colors);
			return new HerringboneTileInfo(origin, orientation, halfIndex, n, n, s, s, wA, wB, eA, eB);
		}
	}

	private static int HashEdge(int worldSeed, string zoneId, char axis, int ex, int ey, int colorCount)
	{
		string key = $"{zoneId ?? ""}:hb:{axis}:{ex}:{ey}";
		ulong hash = CartographerMath.CombineSeed64((ulong)(uint)worldSeed, key);
		return (int)(hash % (ulong)colorCount);
	}
}
