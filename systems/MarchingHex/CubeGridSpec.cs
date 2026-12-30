using System;

namespace CelestialHearts2.Systems.MarchingHex;

/// <summary>
/// Compact 32 x 256 x 32 voxel column spec (262 KB flat byte buffer) aligned to 8x8 LUT indices.
/// Supports deterministic box fills and single-slice Y-axis 90-degree rotations.
/// Pure C#: zero Godot types.
/// </summary>
public sealed class CubeGridSpec
{
	public const int SizeX = 32;
	public const int SizeY = 256;
	public const int SizeZ = 32;

	public float VoxelScaleMeters { get; }
	private readonly byte[] _cells = new byte[SizeX * SizeY * SizeZ];

	public CubeGridSpec(float voxelScaleMeters = 1.0f)
	{
		VoxelScaleMeters = MathF.Max(0.01f, voxelScaleMeters);
	}

	public static bool InBounds(int x, int y, int z) =>
		x >= 0 && x < SizeX && y >= 0 && y < SizeY && z >= 0 && z < SizeZ;

	private static int Index(int x, int y, int z) => (y * SizeZ + z) * SizeX + x;

	public byte Get(int x, int y, int z) =>
		InBounds(x, y, z) ? _cells[Index(x, y, z)] : (byte)0;

	public void Set(int x, int y, int z, byte materialIndex)
	{
		if (InBounds(x, y, z))
			_cells[Index(x, y, z)] = materialIndex;
	}

	public void FillBox(int x0, int y0, int z0, int x1, int y1, int z1, byte materialIndex)
	{
		int minX = Math.Clamp(Math.Min(x0, x1), 0, SizeX - 1);
		int maxX = Math.Clamp(Math.Max(x0, x1), 0, SizeX - 1);
		int minY = Math.Clamp(Math.Min(y0, y1), 0, SizeY - 1);
		int maxY = Math.Clamp(Math.Max(y0, y1), 0, SizeY - 1);
		int minZ = Math.Clamp(Math.Min(z0, z1), 0, SizeZ - 1);
		int maxZ = Math.Clamp(Math.Max(z0, z1), 0, SizeZ - 1);

		for (int y = minY; y <= maxY; y++)
			for (int z = minZ; z <= maxZ; z++)
				for (int x = minX; x <= maxX; x++)
					_cells[Index(x, y, z)] = materialIndex;
	}

	/// <summary>
	/// Rotates a single horizontal slice Y by 90 degrees without allocating outside the slice buffer.
	/// </summary>
	public void RotateLayerY90(int y, bool clockwise = true)
	{
		if (y < 0 || y >= SizeY)
			return;

		var copy = new byte[SizeX * SizeZ];
		for (int z = 0; z < SizeZ; z++)
			for (int x = 0; x < SizeX; x++)
				copy[z * SizeX + x] = _cells[Index(x, y, z)];

		for (int z = 0; z < SizeZ; z++)
		{
			for (int x = 0; x < SizeX; x++)
			{
				int nx = clockwise ? (SizeZ - 1 - z) : z;
				int nz = clockwise ? x : (SizeX - 1 - x);
				_cells[Index(nx, y, nz)] = copy[z * SizeX + x];
			}
		}
	}
}
