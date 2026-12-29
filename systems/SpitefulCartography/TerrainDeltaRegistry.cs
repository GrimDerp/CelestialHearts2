using Godot;
using System.Collections.Generic;

namespace SpitefulCartography;

public enum EditOp { Carve, Fill, Flatten }

public sealed record TerrainEditStamp(
    Vector3 WorldCenter,
    float Radius,
    float Strength, // Positive = carve air, Negative = add stone
    EditOp Operation
);

public sealed class TerrainDeltaRegistry
{
    private readonly Dictionary<Vector2I, List<TerrainEditStamp>> _chunkStamps = new();

    /// <summary>Monotonically incremented on every edit stamp for off-thread snapshot validation.</summary>
    public long Version { get; private set; }

    public IEnumerable<Vector2I> ApplyStamp(TerrainEditStamp stamp, float chunkWorldSize)
    {
        Version++;
        // Find every chunk whose XZ bounds overlap the stamp's sphere
        int minX = Mathf.FloorToInt((stamp.WorldCenter.X - stamp.Radius) / chunkWorldSize);
        int maxX = Mathf.FloorToInt((stamp.WorldCenter.X + stamp.Radius) / chunkWorldSize);
        int minZ = Mathf.FloorToInt((stamp.WorldCenter.Z - stamp.Radius) / chunkWorldSize);
        int maxZ = Mathf.FloorToInt((stamp.WorldCenter.Z + stamp.Radius) / chunkWorldSize);

        for (int cx = minX; cx <= maxX; cx++)
        {
            for (int cz = minZ; cz <= maxZ; cz++)
            {
                var cell = new Vector2I(cx, cz);
                if (!_chunkStamps.TryGetValue(cell, out var list))
                {
                    list = new List<TerrainEditStamp>();
                    _chunkStamps[cell] = list;
                }
                list.Add(stamp);
                yield return cell; // Tell SpitefulCartographer to remesh this chunk
            }
        }
    }

    public IReadOnlyList<TerrainEditStamp> GetStampsForChunk(Vector2I cell) =>
        _chunkStamps.TryGetValue(cell, out var list) ? list : System.Array.Empty<TerrainEditStamp>();
}
