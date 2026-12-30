using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Clamped integer 3D dirty bounding box for sub-chunk dormancy tracking.
/// Empty when IsDirty == false (Max < Min).
/// </summary>
public struct DirtyBounds3I
{
	public int MinX, MinY, MinZ;
	public int MaxX, MaxY, MaxZ;
	public bool IsDirty;

	public void Clear()
	{
		IsDirty = false;
		MinX = MinY = MinZ = 0;
		MaxX = MaxY = MaxZ = -1;
	}

	public void Expand(int x, int y, int z, int dim)
	{
		int cx = Math.Clamp(x, 0, dim - 1);
		int cy = Math.Clamp(y, 0, dim - 1);
		int cz = Math.Clamp(z, 0, dim - 1);

		if (!IsDirty)
		{
			MinX = MaxX = cx;
			MinY = MaxY = cy;
			MinZ = MaxZ = cz;
			IsDirty = true;
		}
		else
		{
			if (cx < MinX) MinX = cx;
			if (cy < MinY) MinY = cy;
			if (cz < MinZ) MinZ = cz;
			if (cx > MaxX) MaxX = cx;
			if (cy > MaxY) MaxY = cy;
			if (cz > MaxZ) MaxZ = cz;
		}
	}

	public void ExpandAll(int dim)
	{
		MinX = MinY = MinZ = 0;
		MaxX = MaxY = MaxZ = dim - 1;
		IsDirty = dim > 0;
	}
}

/// <summary>
/// Single-buffer 8-phase (2x2x2) checkerboard scheduler for 48³ cellular voxel pockets
/// (Noita pattern). Worker threads ONLY touch the plain C# byte[] voxel array — zero Godot API calls.
/// </summary>
public sealed class CheckerboardPocketScheduler
{
	public const int PhaseCount3D = 8;
	public const int SubSize = VoxelPocketVolume.SubVolumeSize; // 16
	public const int MaxTravelPerTick = SubSize / 2;            // 8 voxels max displacement

	// Voxel IDs used by the built-in cellular rule (0 = air, 1 = solid stone, 2 = falling sand, 3 = rising gas)
	public const byte VoxelAir = 0;
	public const byte VoxelSolid = 1;
	public const byte VoxelSand = 2;
	public const byte VoxelGas = 3;

	private readonly int _subsPerAxis;
	private readonly int _subCount;
	private readonly DirtyBounds3I[] _subBounds;
	private readonly int[] _wakeFlags; // Atomic 0/1 flags merged cleanly at each phase barrier
	private readonly int[] _tickMoveCount;

	public CheckerboardPocketScheduler(int dim = VoxelPocketVolume.DefaultDim)
	{
		_subsPerAxis = Math.Max(1, (dim + SubSize - 1) / SubSize);
		_subCount = _subsPerAxis * _subsPerAxis * _subsPerAxis;
		_subBounds = new DirtyBounds3I[_subCount];
		_wakeFlags = new int[_subCount];
		_tickMoveCount = new int[_subCount];
	}

	public int SubChunkCount => _subCount;

	public int ActiveSubChunkCount
	{
		get
		{
			int count = 0;
			for (int i = 0; i < _subCount; i++)
				if (_subBounds[i].IsDirty || Volatile.Read(ref _wakeFlags[i]) != 0)
					count++;
			return count;
		}
	}

	public void WakeAll(int dim)
	{
		for (int i = 0; i < _subCount; i++)
		{
			_subBounds[i].ExpandAll(dim);
			Volatile.Write(ref _wakeFlags[i], 1);
		}
	}

	public void WakeVoxel(int x, int y, int z, int dim)
	{
		if ((uint)x >= (uint)dim || (uint)y >= (uint)dim || (uint)z >= (uint)dim)
			return;
		int id = SubId(x / SubSize, y / SubSize, z / SubSize);
		_subBounds[id].Expand(x, y, z, dim);
		Volatile.Write(ref _wakeFlags[id], 1);
	}

	public void ClearAll()
	{
		for (int i = 0; i < _subCount; i++)
		{
			_subBounds[i].Clear();
			Volatile.Write(ref _wakeFlags[i], 0);
		}
	}

	/// <summary>
	/// Steps all non-dormant sub-chunks across 8 sequential (2x2x2) checkerboard phases,
	/// awaiting each phase barrier before dispatching the next. Returns total voxels moved.
	/// </summary>
	public int StepCheckerboardParallel(VoxelPocketVolume volume)
	{
		if (ActiveSubChunkCount == 0)
			return 0;

		var phaseLists = new List<int>[PhaseCount3D];
		for (int p = 0; p < PhaseCount3D; p++)
			phaseLists[p] = new List<int>(4);

		for (int sy = 0; sy < _subsPerAxis; sy++)
		{
			for (int sz = 0; sz < _subsPerAxis; sz++)
			{
				for (int sx = 0; sx < _subsPerAxis; sx++)
				{
					int id = SubId(sx, sy, sz);
					if (_subBounds[id].IsDirty || Volatile.Read(ref _wakeFlags[id]) != 0)
					{
						int phase = (sx & 1) | ((sy & 1) << 1) | ((sz & 1) << 2);
						phaseLists[phase].Add(id);
					}
				}
			}
		}

		int totalMoves = 0;
		for (int phase = 0; phase < PhaseCount3D; phase++)
		{
			var list = phaseLists[phase];
			if (list.Count == 0)
				continue;

			// Clear phase wake flags before execution so cross-boundary wakes written
			// during this phase remain set for subsequent phases.
			for (int i = 0; i < list.Count; i++)
				Volatile.Write(ref _wakeFlags[list[i]], 0);

			int phaseMoves = 0;
			Parallel.For(0, list.Count, idx =>
			{
				int id = list[idx];
				int moves = StepSubChunk(volume, id);
				_tickMoveCount[id] = moves;
				if (moves > 0)
					Interlocked.Add(ref phaseMoves, moves);
			});

			// Phase barrier complete: sleep inactive sub-chunks or wake flagged ones.
			for (int i = 0; i < list.Count; i++)
			{
				int id = list[i];
				if (_tickMoveCount[id] == 0 && Volatile.Read(ref _wakeFlags[id]) == 0)
					_subBounds[id].Clear();
				else
					_subBounds[id].ExpandAll(volume.Dim);
			}

			totalMoves += phaseMoves;
		}

		return totalMoves;
	}

	/// <summary>Single-threaded reference pass for deterministic comparison and benchmarking.</summary>
	public int StepSingleThreaded(VoxelPocketVolume volume)
	{
		if (ActiveSubChunkCount == 0)
			return 0;

		int totalMoves = 0;
		for (int id = 0; id < _subCount; id++)
		{
			if (!_subBounds[id].IsDirty && Volatile.Read(ref _wakeFlags[id]) == 0)
				continue;

			Volatile.Write(ref _wakeFlags[id], 0);
			int moves = StepSubChunk(volume, id);
			if (moves == 0 && Volatile.Read(ref _wakeFlags[id]) == 0)
				_subBounds[id].Clear();
			else
				_subBounds[id].ExpandAll(volume.Dim);
			totalMoves += moves;
		}
		return totalMoves;
	}

	private int StepSubChunk(VoxelPocketVolume volume, int subId)
	{
		int dim = volume.Dim;
		int sx = subId % _subsPerAxis;
		int tmp = subId / _subsPerAxis;
		int sz = tmp % _subsPerAxis;
		int sy = tmp / _subsPerAxis;

		int x0 = sx * SubSize;
		int y0 = sy * SubSize;
		int z0 = sz * SubSize;
		int x1 = Math.Min(x0 + SubSize, dim);
		int y1 = Math.Min(y0 + SubSize, dim);
		int z1 = Math.Min(z0 + SubSize, dim);

		byte[] vox = volume.Voxels;
		int moves = 0;

		// Falling sand (bottom-to-top sweep, strictly swapping src <-> dst for conservation of matter)
		for (int y = y0; y < y1; y++)
		{
			for (int z = z0; z < z1; z++)
			{
				for (int x = x0; x < x1; x++)
				{
					int idx = (y * dim + z) * dim + x;
					if (vox[idx] != VoxelSand)
						continue;

					int ny = y - 1;
					if (ny >= 0 && y - ny <= MaxTravelPerTick)
					{
						int dst = (ny * dim + z) * dim + x;
						if (vox[dst] == VoxelAir)
						{
							vox[dst] = VoxelSand;
							vox[idx] = VoxelAir;
							moves++;
							WakeNeighborsOnMove(x, ny, z, dim);
						}
					}
				}
			}
		}

		// Rising gas (top-to-bottom sweep)
		for (int y = y1 - 1; y >= y0; y--)
		{
			for (int z = z0; z < z1; z++)
			{
				for (int x = x0; x < x1; x++)
				{
					int idx = (y * dim + z) * dim + x;
					if (vox[idx] != VoxelGas)
						continue;

					int ny = y + 1;
					if (ny < dim && ny - y <= MaxTravelPerTick)
					{
						int dst = (ny * dim + z) * dim + x;
						if (vox[dst] == VoxelAir)
						{
							vox[dst] = VoxelGas;
							vox[idx] = VoxelAir;
							moves++;
							WakeNeighborsOnMove(x, ny, z, dim);
						}
					}
				}
			}
		}

		return moves;
	}

	private void WakeNeighborsOnMove(int x, int y, int z, int dim)
	{
		// Lock-free atomic wake flags ensure cross-boundary moves never stall or lose wake-ups.
		MarkWake(x, y, z, dim);
		if (y > 0 && (y % SubSize == 0)) MarkWake(x, y - 1, z, dim);
		if (y + 1 < dim && (y % SubSize == SubSize - 1)) MarkWake(x, y + 1, z, dim);
		if (x > 0 && (x % SubSize == 0)) MarkWake(x - 1, y, z, dim);
		if (x + 1 < dim && (x % SubSize == SubSize - 1)) MarkWake(x + 1, y, z, dim);
		if (z > 0 && (z % SubSize == 0)) MarkWake(x, y, z - 1, dim);
		if (z + 1 < dim && (z % SubSize == SubSize - 1)) MarkWake(x, y, z + 1, dim);
	}

	private void MarkWake(int x, int y, int z, int dim)
	{
		int id = SubId(x / SubSize, y / SubSize, z / SubSize);
		Volatile.Write(ref _wakeFlags[id], 1);
	}

	private int SubId(int sx, int sy, int sz) => (sy * _subsPerAxis + sz) * _subsPerAxis + sx;
}
