using System;
using System.Collections.Generic;
using System.Numerics;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Pure C# local (Chebyshev &lt;= 1) Marching Squares / Douglas-Peucker contour simplifier
/// and strict FIFO debris pool cap tracker (zero GodotSharp dependency).
/// </summary>
public static class ContourExtrusionForge
{
	public const int MaxChebyshevDistance = 1;
	public const int MinDebrisCap = 0;
	public const int MaxDebrisCap = 24;

	/// <summary>
	/// Returns true when a chunk cell is inside the local 3x3 ring eligible for extruded silhouettes / debris.
	/// </summary>
	public static bool IsActiveForCell(int cellX, int cellZ, int centerX, int centerZ) =>
		Math.Max(Math.Abs(cellX - centerX), Math.Abs(cellZ - centerZ)) <= MaxChebyshevDistance;

	/// <summary>
	/// Ramer–Douglas–Peucker polyline simplification keeping silhouette endpoints intact.
	/// Typically reduces noisy marching-squares contours by &gt; 50%.
	/// </summary>
	public static List<Vector2> SimplifyDouglasPeucker(IReadOnlyList<Vector2> points, float epsilon)
	{
		if (points == null || points.Count <= 2)
			return points == null ? new List<Vector2>() : new List<Vector2>(points);

		var keep = new bool[points.Count];
		keep[0] = true;
		keep[points.Count - 1] = true;
		float epsSq = MathF.Max(0f, epsilon) * MathF.Max(0f, epsilon);

		RdpStep(points, 0, points.Count - 1, epsSq, keep);

		var result = new List<Vector2>(points.Count / 2 + 2);
		for (int i = 0; i < points.Count; i++)
		{
			if (keep[i])
				result.Add(points[i]);
		}
		return result;
	}

	private static void RdpStep(IReadOnlyList<Vector2> pts, int first, int last, float epsSq, bool[] keep)
	{
		if (last <= first + 1)
			return;

		float maxDistSq = -1f;
		int splitIdx = -1;
		Vector2 a = pts[first];
		Vector2 b = pts[last];
		Vector2 ab = b - a;
		float abLenSq = ab.LengthSquared();

		for (int i = first + 1; i < last; i++)
		{
			float dSq;
			if (abLenSq < 1e-8f)
			{
				dSq = Vector2.DistanceSquared(pts[i], a);
			}
			else
			{
				float t = Math.Clamp(Vector2.Dot(pts[i] - a, ab) / abLenSq, 0f, 1f);
				Vector2 proj = a + ab * t;
				dSq = Vector2.DistanceSquared(pts[i], proj);
			}

			if (dSq > maxDistSq)
			{
				maxDistSq = dSq;
				splitIdx = i;
			}
		}

		if (maxDistSq > epsSq && splitIdx > first)
		{
			keep[splitIdx] = true;
			RdpStep(pts, first, splitIdx, epsSq, keep);
			RdpStep(pts, splitIdx, last, epsSq, keep);
		}
	}
}

/// <summary>
/// Strict FIFO cap tracker for local RigidBody3D debris so active bodies never exceed DebrisPoolCap.
/// </summary>
public sealed class FifoDebrisPoolTracker<T>
{
	private readonly Queue<T> _active = new();
	private int _capacity;

	public int Capacity => _capacity;
	public int ActiveCount => _active.Count;
	public int FreeCount => Math.Max(0, _capacity - _active.Count);

	public FifoDebrisPoolTracker(int capacity = 16)
	{
		_capacity = Math.Clamp(capacity, ContourExtrusionForge.MinDebrisCap, ContourExtrusionForge.MaxDebrisCap);
	}

	public IReadOnlyList<T> SetCapacity(int newCapacity)
	{
		_capacity = Math.Clamp(newCapacity, ContourExtrusionForge.MinDebrisCap, ContourExtrusionForge.MaxDebrisCap);
		var evicted = new List<T>();
		while (_active.Count > _capacity)
			evicted.Add(_active.Dequeue());
		return evicted;
	}

	public bool TryPush(T item, out T? evicted)
	{
		evicted = default;
		if (_capacity <= 0)
			return false;

		bool didEvict = false;
		if (_active.Count >= _capacity)
		{
			evicted = _active.Dequeue();
			didEvict = true;
		}
		_active.Enqueue(item);
		return didEvict;
	}

	public List<T> ClearAll()
	{
		var all = new List<T>(_active);
		_active.Clear();
		return all;
	}
}
