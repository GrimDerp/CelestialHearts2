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