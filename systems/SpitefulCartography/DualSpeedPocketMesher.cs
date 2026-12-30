using System;
using System.Collections.Generic;
using System.Numerics;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Dual-speed meshing state machine for a 48³ voxel pocket.
/// </summary>
public enum PocketMeshState
{
	Clean,
	DirtyFast,
	DirtyForGreedy
}

/// <summary>
/// Pure C# snapshot/output container for a single Tier A or Tier B mesh build.
/// Safe to construct on worker threads and commit to Godot ArrayMesh / ConcavePolygonShape3D on the main thread.
/// </summary>
public sealed class PocketMeshBuildResult
{
	public required long Version { get; init; }
	public required bool IsGreedy { get; init; }
	public required Vector3[] Vertices { get; init; }
	public required Vector3[] Normals { get; init; }
	public required int[] Indices { get; init; }
	public required Vector3[] CollisionFaces { get; init; }
	public int TriangleCount => Indices.Length / 3;
}

/// <summary>
/// 48³ voxel pocket buffer with version stamping and 3x3x3 (16³) collision sub-volume dirty tracking.
/// Pure C# (no Godot types) so it runs identically on worker threads and in xUnit tests.
/// </summary>
public sealed class VoxelPocketVolume
{
	public const int DefaultDim = 48;
	public const int SubVolumeSize = 16;
	public const int SubVolumesPerAxis = DefaultDim / SubVolumeSize; // 3
	public const int SubVolumeCount = SubVolumesPerAxis * SubVolumesPerAxis * SubVolumesPerAxis; // 27

	public const float SettleCooldownSeconds = 0.35f;
	public const int MaxCollisionDeferFrames = 4;

	public int Dim { get; }
	public float VoxelSize { get; }
	public byte[] Voxels { get; }
	public long Version { get; private set; }
	public PocketMeshState State { get; private set; } = PocketMeshState.Clean;
	public float SettleTimer { get; private set; }
	public bool CollisionDirty { get; private set; }
	public int CollisionDeferredFrames { get; private set; }

	private readonly bool[] _subDirty = new bool[SubVolumeCount];

	public VoxelPocketVolume(int dim = DefaultDim, float voxelSize = 1.0f)
	{
		if (dim <= 0 || dim > 64)
			throw new ArgumentOutOfRangeException(nameof(dim), "Pocket dimension must be in 1..64.");

		Dim = dim;
		VoxelSize = voxelSize;
		Voxels = new byte[dim * dim * dim];
	}

	public int Index(int x, int y, int z) => (y * Dim + z) * Dim + x;

	public byte Get(int x, int y, int z)
	{
		if ((uint)x >= (uint)Dim || (uint)y >= (uint)Dim || (uint)z >= (uint)Dim)
			return 0;
		return Voxels[Index(x, y, z)];
	}

	public bool Set(int x, int y, int z, byte voxelId)
	{
		if ((uint)x >= (uint)Dim || (uint)y >= (uint)Dim || (uint)z >= (uint)Dim)
			return false;

		int idx = Index(x, y, z);
		if (Voxels[idx] == voxelId)
			return false;

		Voxels[idx] = voxelId;
		Version++;
		State = PocketMeshState.DirtyFast;
		SettleTimer = SettleCooldownSeconds;
		CollisionDirty = true;

		// Mark touched 16³ sub-volume(s) including neighbor seam if on a sub-volume boundary.
		MarkSubVolumeDirty(x, y, z);
		if (x % SubVolumeSize == 0 && x > 0) MarkSubVolumeDirty(x - 1, y, z);
		if (x % SubVolumeSize == SubVolumeSize - 1 && x + 1 < Dim) MarkSubVolumeDirty(x + 1, y, z);
		if (y % SubVolumeSize == 0 && y > 0) MarkSubVolumeDirty(x, y - 1, z);
		if (y % SubVolumeSize == SubVolumeSize - 1 && y + 1 < Dim) MarkSubVolumeDirty(x, y + 1, z);
		if (z % SubVolumeSize == 0 && z > 0) MarkSubVolumeDirty(x, y, z - 1);
		if (z % SubVolumeSize == SubVolumeSize - 1 && z + 1 < Dim) MarkSubVolumeDirty(x, y, z + 1);
		return true;
	}

	public void Tick(float deltaSeconds, bool inPlayerProximity)
	{
		if (State == PocketMeshState.DirtyFast)
		{
			State = PocketMeshState.DirtyForGreedy;
		}
		else if (State == PocketMeshState.DirtyForGreedy && SettleTimer > 0f)
		{
			SettleTimer = MathF.Max(0f, SettleTimer - deltaSeconds);
		}

		if (CollisionDirty)
		{
			CollisionDeferredFrames++;
			if (inPlayerProximity && CollisionDeferredFrames > MaxCollisionDeferFrames)
				CollisionDeferredFrames = MaxCollisionDeferFrames;
		}
	}

	public bool ShouldFlushCollisionNow(bool inPlayerProximity) =>
		CollisionDirty && (inPlayerProximity || CollisionDeferredFrames >= MaxCollisionDeferFrames);

	public bool IsReadyForGreedy => State == PocketMeshState.DirtyForGreedy && SettleTimer <= 0f;

	public bool TryConsumeSubDirty(int sx, int sy, int sz)
	{
		int id = SubIndex(sx, sy, sz);
		if (!_subDirty[id]) return false;
		_subDirty[id] = false;
		return true;
	}

	public void ClearCollisionDirty()
	{
		CollisionDirty = false;
		CollisionDeferredFrames = 0;
		Array.Clear(_subDirty);
	}

	public void MarkCleanIfVersion(long builtVersion)
	{
		if (builtVersion == Version)
		{
			State = PocketMeshState.Clean;
			SettleTimer = 0f;
		}
	}

	/// <summary>Creates a thread-safe version-stamped snapshot for off-thread Tier B greedy meshing.</summary>
	public (byte[] Copy, long Version, int Dim, float VoxelSize) CreateSnapshot()
	{
		var copy = new byte[Voxels.Length];
		Buffer.BlockCopy(Voxels, 0, copy, 0, Voxels.Length);
		return (copy, Version, Dim, VoxelSize);
	}

	public bool TryApplyGreedyResult(PocketMeshBuildResult result) =>
		result != null && result.IsGreedy && result.Version == Version;

	private void MarkSubVolumeDirty(int x, int y, int z)
	{
		int sx = Math.Clamp(x / SubVolumeSize, 0, SubVolumesPerAxis - 1);
		int sy = Math.Clamp(y / SubVolumeSize, 0, SubVolumesPerAxis - 1);
		int sz = Math.Clamp(z / SubVolumeSize, 0, SubVolumesPerAxis - 1);
		_subDirty[SubIndex(sx, sy, sz)] = true;
	}

	private static int SubIndex(int sx, int sy, int sz) => (sy * SubVolumesPerAxis + sz) * SubVolumesPerAxis + sx;
}

/// <summary>
/// Dual-speed voxel pocket mesher:
///   - Tier A: fast 6-neighbor culled face mesher + 16³ partitioned collision faces.
///   - Tier B: 3-axis greedy mesher using a preallocated scratch mask (no per-sweep allocs).
/// </summary>
public static class DualSpeedPocketMesher
{
	// Preallocated scratch mask reused across Tier B greedy sweeps (supports up to 64x64 slices).
	[ThreadStatic]
	private static int[]? _greedyMaskScratch;

	private static int[] EnsureMask(int size)
	{
		if (_greedyMaskScratch == null || _greedyMaskScratch.Length < size)
			_greedyMaskScratch = new int[size];
		return _greedyMaskScratch;
	}

	/// <summary>
	/// Tier A: fast culled face mesher for the full volume (or a single 16³ sub-volume).
	/// </summary>
	public static PocketMeshBuildResult BuildCulledMesh(VoxelPocketVolume volume) =>
		BuildCulledRegion(volume.Voxels, volume.Dim, volume.VoxelSize, volume.Version,
			0, volume.Dim, 0, volume.Dim, 0, volume.Dim);

	/// <summary>
	/// Tier A partitioned collision helper: builds culled faces only for one 16³ sub-volume.
	/// Neighbors outside the sub-volume are still tested against the full 48³ volume for watertight culling.
	/// </summary>
	public static Vector3[] BuildSubVolumeCollisionFaces(VoxelPocketVolume volume, int sx, int sy, int sz)
	{
		int x0 = sx * VoxelPocketVolume.SubVolumeSize;
		int y0 = sy * VoxelPocketVolume.SubVolumeSize;
		int z0 = sz * VoxelPocketVolume.SubVolumeSize;
		int x1 = Math.Min(x0 + VoxelPocketVolume.SubVolumeSize, volume.Dim);
		int y1 = Math.Min(y0 + VoxelPocketVolume.SubVolumeSize, volume.Dim);
		int z1 = Math.Min(z0 + VoxelPocketVolume.SubVolumeSize, volume.Dim);

		return BuildCulledRegion(volume.Voxels, volume.Dim, volume.VoxelSize, volume.Version,
			x0, x1, y0, y1, z0, z1).CollisionFaces;
	}

	private static PocketMeshBuildResult BuildCulledRegion(
		byte[] voxels, int dim, float voxelSize, long version,
		int x0, int x1, int y0, int y1, int z0, int z1)
	{
		var verts = new List<Vector3>(1024);
		var norms = new List<Vector3>(1024);
		var indices = new List<int>(1536);
		var colFaces = new List<Vector3>(1536);

		byte Sample(int x, int y, int z)
		{
			if ((uint)x >= (uint)dim || (uint)y >= (uint)dim || (uint)z >= (uint)dim)
				return 0;
			return voxels[(y * dim + z) * dim + x];
		}

		void EmitFace(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, Vector3 normal)
		{
			int b = verts.Count;
			verts.Add(v0); verts.Add(v1); verts.Add(v2); verts.Add(v3);
			norms.Add(normal); norms.Add(normal); norms.Add(normal); norms.Add(normal);

			indices.Add(b); indices.Add(b + 1); indices.Add(b + 2);
			indices.Add(b); indices.Add(b + 2); indices.Add(b + 3);

			colFaces.Add(v0); colFaces.Add(v1); colFaces.Add(v2);
			colFaces.Add(v0); colFaces.Add(v2); colFaces.Add(v3);
		}

		for (int y = y0; y < y1; y++)
		{
			for (int z = z0; z < z1; z++)
			{
				for (int x = x0; x < x1; x++)
				{
					byte id = Sample(x, y, z);
					if (id == 0) continue;

					float px = x * voxelSize;
					float py = y * voxelSize;
					float pz = z * voxelSize;
					float s = voxelSize;

					// +X
					if (Sample(x + 1, y, z) == 0)
						EmitFace(new(px + s, py, pz), new(px + s, py + s, pz), new(px + s, py + s, pz + s), new(px + s, py, pz + s), Vector3.UnitX);
					// -X
					if (Sample(x - 1, y, z) == 0)
						EmitFace(new(px, py, pz + s), new(px, py + s, pz + s), new(px, py + s, pz), new(px, py, pz), -Vector3.UnitX);
					// +Y
					if (Sample(x, y + 1, z) == 0)
						EmitFace(new(px, py + s, pz), new(px, py + s, pz + s), new(px + s, py + s, pz + s), new(px + s, py + s, pz), Vector3.UnitY);
					// -Y
					if (Sample(x, y - 1, z) == 0)
						EmitFace(new(px, py, pz + s), new(px, py, pz), new(px + s, py, pz), new(px + s, py, pz + s), -Vector3.UnitY);
					// +Z
					if (Sample(x, y, z + 1) == 0)
						EmitFace(new(px + s, py, pz + s), new(px + s, py + s, pz + s), new(px, py + s, pz + s), new(px, py, pz + s), Vector3.UnitZ);
					// -Z
					if (Sample(x, y, z - 1) == 0)
						EmitFace(new(px, py, pz), new(px, py + s, pz), new(px + s, py + s, pz), new(px + s, py, pz), -Vector3.UnitZ);
				}
			}
		}

		return new PocketMeshBuildResult
		{
			Version = version,
			IsGreedy = false,
			Vertices = verts.ToArray(),
			Normals = norms.ToArray(),
			Indices = indices.ToArray(),
			CollisionFaces = colFaces.ToArray()
		};
	}

	/// <summary>
	/// Tier B: 3-axis greedy mesher over a version-stamped snapshot.
	/// Merges coplanar adjacent faces only when voxel ID AND normal orientation match identically.
	/// </summary>
	public static PocketMeshBuildResult BuildGreedyMesh(byte[] voxels, int dim, float voxelSize, long version)
	{
		var verts = new List<Vector3>(1024);
		var norms = new List<Vector3>(1024);
		var indices = new List<int>(1536);
		var colFaces = new List<Vector3>(1536);

		int[] mask = EnsureMask(dim * dim);

		byte Sample(int x, int y, int z)
		{
			if ((uint)x >= (uint)dim || (uint)y >= (uint)dim || (uint)z >= (uint)dim)
				return 0;
			return voxels[(y * dim + z) * dim + x];
		}

		// Sweep each primary axis d in {0=X, 1=Y, 2=Z}
		Span<int> x = stackalloc int[3];
		Span<int> q = stackalloc int[3];
		Span<int> du = stackalloc int[3];
		Span<int> dv = stackalloc int[3];

		for (int d = 0; d < 3; d++)
		{
			int u = (d + 1) % 3;
			int v = (d + 2) % 3;

			q[0] = q[1] = q[2] = 0;
			q[d] = 1;

			for (x[d] = -1; x[d] < dim;)
			{
				// Build 2D slice mask encoding (voxelId << 1) | backFaceBit (0 = empty)
				int n = 0;
				for (x[v] = 0; x[v] < dim; x[v]++)
				{
					for (x[u] = 0; x[u] < dim; x[u]++)
					{
						byte a = x[d] >= 0 ? Sample(x[0], x[1], x[2]) : (byte)0;
						byte b = x[d] < dim - 1 ? Sample(x[0] + q[0], x[1] + q[1], x[2] + q[2]) : (byte)0;

						if ((a != 0) == (b != 0))
							mask[n++] = 0;
						else if (a != 0)
							mask[n++] = (a << 1) | 0; // +d face
						else
							mask[n++] = (b << 1) | 1; // -d face
					}
				}

				x[d]++;
				n = 0;

				for (int j = 0; j < dim; j++)
				{
					for (int i = 0; i < dim;)
					{
						int c = mask[n];
						if (c != 0)
						{
							// Bounds-checked width expansion
							int w = 1;
							while (i + w < dim && mask[n + w] == c)
								w++;

							// Bounds-checked height expansion
							int h = 1;
							bool done = false;
							while (j + h < dim)
							{
								for (int k = 0; k < w; k++)
								{
									if (mask[n + k + h * dim] != c)
									{
										done = true;
										break;
									}
								}
								if (done) break;
								h++;
							}

							x[u] = i;
							x[v] = j;

							du[0] = du[1] = du[2] = 0; du[u] = w;
							dv[0] = dv[1] = dv[2] = 0; dv[v] = h;

							bool backFace = (c & 1) != 0;
							Vector3 normal = d == 0
								? (backFace ? -Vector3.UnitX : Vector3.UnitX)
								: d == 1
									? (backFace ? -Vector3.UnitY : Vector3.UnitY)
									: (backFace ? -Vector3.UnitZ : Vector3.UnitZ);

							Vector3 v0 = new Vector3(x[0], x[1], x[2]) * voxelSize;
							Vector3 v1 = new Vector3(x[0] + du[0], x[1] + du[1], x[2] + du[2]) * voxelSize;
							Vector3 v2 = new Vector3(x[0] + du[0] + dv[0], x[1] + du[1] + dv[1], x[2] + du[2] + dv[2]) * voxelSize;
							Vector3 v3 = new Vector3(x[0] + dv[0], x[1] + dv[1], x[2] + dv[2]) * voxelSize;

							int bIdx = verts.Count;
							if (!backFace)
							{
								verts.Add(v0); verts.Add(v1); verts.Add(v2); verts.Add(v3);
								colFaces.Add(v0); colFaces.Add(v1); colFaces.Add(v2);
								colFaces.Add(v0); colFaces.Add(v2); colFaces.Add(v3);
							}
							else
							{
								verts.Add(v0); verts.Add(v3); verts.Add(v2); verts.Add(v1);
								colFaces.Add(v0); colFaces.Add(v3); colFaces.Add(v2);
								colFaces.Add(v0); colFaces.Add(v2); colFaces.Add(v1);
							}

							norms.Add(normal); norms.Add(normal); norms.Add(normal); norms.Add(normal);
							indices.Add(bIdx); indices.Add(bIdx + 1); indices.Add(bIdx + 2);
							indices.Add(bIdx); indices.Add(bIdx + 2); indices.Add(bIdx + 3);

							// Zero out consumed mask region
							for (int l = 0; l < h; l++)
								for (int k = 0; k < w; k++)
									mask[n + k + l * dim] = 0;

							i += w;
							n += w;
						}
						else
						{
							i++;
							n++;
						}
					}
				}
			}
		}

		return new PocketMeshBuildResult
		{
			Version = version,
			IsGreedy = true,
			Vertices = verts.ToArray(),
			Normals = norms.ToArray(),
			Indices = indices.ToArray(),
			CollisionFaces = colFaces.ToArray()
		};
	}
}
