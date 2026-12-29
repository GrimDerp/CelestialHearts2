using Godot;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// One-time deterministic texture bakers for rydia_surface.gdshader layout modes 4 &amp; 5.
/// All baked ImageTextures are mipmap-free (useMipmaps=false) and cached per (seed, zoneId, size)
/// so they are never regenerated per frame.
/// </summary>
public static class PixelTileRecipeForge
{
	private static readonly Dictionary<(int Seed, string ZoneId, int Size), ImageTexture> _noiseCache = new();
	private static readonly Dictionary<(int Seed, string ZoneId, int Size), ImageTexture> _tileIndexCache = new();

	/// <summary>
	/// Bakes (or returns cached) mipmap-free 32x32 grayscale noise_tex for rydia_surface layout_mode = 4.
	/// </summary>
	public static ImageTexture GetOrBakeNoiseTex(int worldSeed, string zoneId, int size = 32)
	{
		string id = zoneId ?? string.Empty;
		var key = (worldSeed, id, size);
		if (_noiseCache.TryGetValue(key, out var cached) && GodotObject.IsInstanceValid(cached))
			return cached;

		int s = Mathf.Clamp(size, 4, 256);
		int noiseSeed = CartographerMath.CombineSeedInt(worldSeed, id + ":noise_tex");
		var img = Image.CreateEmpty(s, s, false, Image.Format.Rgba8);

		for (int y = 0; y < s; y++)
		{
			for (int x = 0; x < s; x++)
			{
				float n = CartographerMath.Fbm2D(x * 0.25f, y * 0.25f, noiseSeed);
				float v = Mathf.Clamp((n + 1f) * 0.5f, 0f, 1f);
				img.SetPixel(x, y, new Color(v, v, v, 1f));
			}
		}

		var tex = ImageTexture.CreateFromImage(img);
		_noiseCache[key] = tex;
		return tex;
	}

	/// <summary>
	/// Bakes (or returns cached) mipmap-free 32x32 herringbone tile_index_tex for rydia_surface layout_mode = 5.
	/// Encodes LUT column in R (0..7 / 7), LUT row in G (0..7 / 7), and orientation in B (0=H, 1=V).
	/// </summary>
	public static ImageTexture GetOrBakeTileIndexTex(int worldSeed, string zoneId, int size = 32)
	{
		string id = zoneId ?? string.Empty;
		var key = (worldSeed, id, size);
		if (_tileIndexCache.TryGetValue(key, out var cached) && GodotObject.IsInstanceValid(cached))
			return cached;

		int s = Mathf.Clamp(size, 4, 256);
		var img = Image.CreateEmpty(s, s, false, Image.Format.Rgba8);

		for (int y = 0; y < s; y++)
		{
			for (int x = 0; x < s; x++)
			{
				HerringboneTileInfo hb = HerringboneTileSelector.GetTileForCell(worldSeed, id, new Vector2I(x, y));
				ulong h = CartographerMath.CombineSeed64((ulong)(uint)worldSeed, $"{id}:tile:{hb.Origin.X}:{hb.Origin.Y}");
				int col = (int)(h & 7UL);
				int row = hb.Orientation == HerringboneOrientation.Horizontal ? 4 : 5;
				float b = hb.Orientation == HerringboneOrientation.Vertical ? 1f : 0f;
				img.SetPixel(x, y, new Color(col / 7f, row / 7f, b, 1f));
			}
		}

		var tex = ImageTexture.CreateFromImage(img);
		_tileIndexCache[key] = tex;
		return tex;
	}

	public static void ClearCaches()
	{
		_noiseCache.Clear();
		_tileIndexCache.Clear();
	}
}

/* C# Implementation in PixelTileRecipeForge- not quite ready yet :)
public static Image ForgeNormalMapFromIndices(int[,] indexGrid, int
width, int height, float bumpStrength = 2.2f)
{
var normalImg = Image.CreateEmpty(width, height, false,
Image.Format.Rgba8);
static float IndexToHeight(int idx) => idx switch
{
0 => 0.00f,
1 => 0.12f,
2 => 0.35f,
3 => 0.45f,
4 => 0.55f,
5 => 0.65f,
6 => 0.85f,
7 => 0.95f,
>= 8 and <= 11 => 1.00f,
_ => 0.50f
};
for (int y = 0; y < height; y++)
{
int ym = (y - 1 + height) % height;
int yp = (y + 1) % height;
for (int x = 0; x < width; x++)
{
int xm = (x - 1 + width) % width;
int xp = (x + 1) % width;
float tl = IndexToHeight(indexGrid[xm, ym]);
float t = IndexToHeight(indexGrid[x, ym]);
float tr = IndexToHeight(indexGrid[xp, ym]);
float l = IndexToHeight(indexGrid[xm, y]);
float r = IndexToHeight(indexGrid[xp, y]);
float bl = IndexToHeight(indexGrid[xm, yp]);
float b = IndexToHeight(indexGrid[x, yp]);
float br = IndexToHeight(indexGrid[xp, yp]);
float dx = (tr + 2f * r + br) - (tl + 2f * l + bl);
float dy = (bl + 2f * b + br) - (tl + 2f * t + tr);
Vector3 n = new Vector3(-dx * bumpStrength, -dy *
bumpStrength, 1.0f).Normalized();
normalImg.SetPixel(x, y, new Color(
n.X * 0.5f + 0.5f,
n.Y * 0.5f + 0.5f,
n.Z * 0.5f + 0.5f,
1.0f
));
}
}
return normalImg;
}

*/
