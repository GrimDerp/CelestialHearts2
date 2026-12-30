// Drop-in path: res://systems/MarchingHex/HexCoord.cs
// CelestialHearts2 — Godot 4.7.2 C# (.NET 8), zero extra NuGet packages.

using Godot;
using System;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.MarchingHex;

/// <summary>
/// Immutable pointy-top axial hex coordinate (Q, R) operating at 1 world unit = 1 meter.
/// Includes deterministic SplitMix64 hashing matching SpitefulCartography conventions.
/// </summary>
public readonly struct HexCoord : IEquatable<HexCoord>
{
    public const float DefaultRadiusMeters = 2.0f;
    private const float Sqrt3 = 1.7320508075688772f;

    public static readonly HexCoord[] NeighborOffsets =
    {
        new( 1,  0),
        new( 1, -1),
        new( 0, -1),
        new(-1,  0),
        new(-1,  1),
        new( 0,  1)
    };

    public int Q { get; }
    public int R { get; }
    public int S => -Q - R;

    public HexCoord(int q, int r)
    {
        Q = q;
        R = r;
    }

    public static HexCoord operator +(HexCoord a, HexCoord b) => new(a.Q + b.Q, a.R + b.R);
    public static HexCoord operator -(HexCoord a, HexCoord b) => new(a.Q - b.Q, a.R - b.R);
    public static bool operator ==(HexCoord a, HexCoord b) => a.Q == b.Q && a.R == b.R;
    public static bool operator !=(HexCoord a, HexCoord b) => !a.Equals(b);

    public bool Equals(HexCoord other) => Q == other.Q && R == other.R;
    public override bool Equals(object? obj) => obj is HexCoord other && Equals(other);
    public override int GetHashCode() => unchecked((int)HashWithSeed(0UL));
    public override string ToString() => $"Hex({Q}, {R})";

    public HexCoord GetNeighbor(int directionIndex)
    {
        int idx = ((directionIndex % 6) + 6) % 6;
        return this + NeighborOffsets[idx];
    }

    public int DistanceTo(HexCoord other)
    {
        int dq = Q - other.Q;
        int dr = R - other.R;
        int ds = S - other.S;
        return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(ds)) / 2;
    }

    /// <summary>
    /// Converts pointy-top axial (Q, R) to world-space meters (X, Y, Z).
    /// </summary>
    public Vector3 ToWorld(float radiusMeters = DefaultRadiusMeters, float y = 0f)
    {
        float x = radiusMeters * (Sqrt3 * Q + (Sqrt3 * 0.5f) * R);
        float z = radiusMeters * (1.5f * R);
        return new Vector3(x, y, z);
    }

    /// <summary>
    /// Converts world-space meters (X, *, Z) to the nearest pointy-top axial HexCoord.
    /// </summary>
    public static HexCoord FromWorld(Vector3 worldPosition, float radiusMeters = DefaultRadiusMeters)
    {
        float safeRadius = Math.Max(radiusMeters, 0.001f);
        float fq = ((Sqrt3 / 3f) * worldPosition.X - (1f / 3f) * worldPosition.Z) / safeRadius;
        float fr = ((2f / 3f) * worldPosition.Z) / safeRadius;
        return RoundAxial(fq, fr);
    }

    private static HexCoord RoundAxial(float fq, float fr)
    {
        float fs = -fq - fr;
        int rq = (int)MathF.Round(fq);
        int rr = (int)MathF.Round(fr);
        int rs = (int)MathF.Round(fs);

        float dq = MathF.Abs(rq - fq);
        float dr = MathF.Abs(rr - fr);
        float ds = MathF.Abs(rs - fs);

        if (dq > dr && dq > ds)
        {
            rq = -rr - rs;
        }
        else if (dr > ds)
        {
            rr = -rq - rs;
        }

        return new HexCoord(rq, rr);
    }

    /// <summary>
    /// Iterates every hex in the exact ring at distance `radius` around this coordinate.
    /// Returns only `this` when radius is 0.
    /// </summary>
    public IEnumerable<HexCoord> Ring(int radius)
    {
        if (radius <= 0)
        {
            yield return this;
            yield break;
        }

        // Start at direction 4 scaled by radius and walk 6 sides.
        HexCoord current = new(Q + NeighborOffsets[4].Q * radius, R + NeighborOffsets[4].R * radius);
        for (int side = 0; side < 6; side++)
        {
            HexCoord step = NeighborOffsets[side];
            for (int i = 0; i < radius; i++)
            {
                yield return current;
                current += step;
            }
        }
    }

    /// <summary>
    /// Deterministic SplitMix64 hash helper aligned with SpitefulCartography style.
    /// </summary>
    public ulong HashWithSeed(ulong seed)
    {
        ulong x = seed ^ ((ulong)(uint)Q << 32) ^ (uint)R;
        return SplitMix64(x);
    }

    public static ulong SplitMix64(ulong state)
    {
        ulong z = state + 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}