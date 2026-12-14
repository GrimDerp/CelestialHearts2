namespace CelestialHearts2.Systems.Tracery;

/// <summary>
/// Deterministic seed derivation hub. Every scene, entity, and art pass pulls
/// its seed from the world seed via a stable purpose hash, so terrain palettes,
/// dialogue lines, and quest text stay in sync across runs.
/// Pure C#: no Godot types (M2 isolation requirement).
/// </summary>
public static class TracerySeedRegistry
{
	/// <summary>
	/// Stable 32-bit derivation: FNV-1a over the purpose string, then an avalanche mix.
	/// The finalizer matters — raw FNV leaves low bits lazy, and lazy seeds make lazy palettes.
	/// </summary>
	public static int Derive(int worldSeed, string purpose)
	{
		unchecked
		{
			uint h = (uint)worldSeed ^ 0x811C9DC5u;
			foreach (char c in purpose)
			{
				h ^= c;
				h *= 0x01000193u;
			}

			h ^= h >> 16;
			h *= 0x85EBCA6Bu;
			h ^= h >> 13;
			h *= 0xC2B2AE35u;
			h ^= h >> 16;
			return (int)h;
		}
	}

	/// <summary>Seed for a named entity (ship, NPC, artifact, marker). One key per thing, forever.</summary>
	public static int ForEntity(int worldSeed, string entityId) => Derive(worldSeed, "entity:" + entityId);
}
