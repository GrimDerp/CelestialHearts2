using Godot;
using System;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Lightweight, palette-matched ground micro-scatter pass (pebbles, grass tufts, crystal shards)
/// rendered via a single MultiMeshInstance3D per chunk.
/// Strictly zero OmniLight3D nodes and zero real-time shadows; buffers are pooled and reused.
/// </summary>
public static class GroundMicroScatter
{
	public const int DefaultInstanceCount = 260; // Within 200–350 RX 6800 chunk budget
	public const int MaxChebyshevDistance = 2;

	private static PrismMesh _sharedMesh;
	private static ShaderMaterial _sharedMaterial;

	private static PrismMesh GetSharedMesh()
	{
		if (_sharedMesh == null)
		{
			var scatterShader = GD.Load<Shader>("res://shaders/rydia_scatter.gdshader");
			_sharedMaterial = new ShaderMaterial { Shader = scatterShader };
			_sharedMaterial.SetShaderParameter("use_vertex_color", true);
			_sharedMaterial.SetShaderParameter("awaken_color", new Color("#4FD1E8"));
			_sharedMaterial.SetShaderParameter("wake_radius", 10.0f);
			_sharedMaterial.SetShaderParameter("breathe_amplitude", 0.28f);
			_sharedMaterial.SetShaderParameter("emissive_base", 0.05f);
			_sharedMaterial.SetShaderParameter("emissive_boost", 1.35f);

			_sharedMesh = new PrismMesh
			{
				Size = new Vector3(0.45f, 0.9f, 0.45f),
				Material = _sharedMaterial
			};
		}
		return _sharedMesh;
	}

	/// <summary>
	/// Populates an existing pooled MultiMeshInstance3D (or allocates a new one) with
	/// 0.5m–1.8m palette-matched ground props in chunk-local space.
	/// </summary>
	public static MultiMeshInstance3D PopulateOrCreate(
		MultiMeshInstance3D existing,
		Vector2I cell,
		float chunkWorldSize,
		int baseSeed,
		int zoneSeed,
		Func<float, float, float> sampleHeightFn,
		int instanceCount = DefaultInstanceCount,
		RuinBlueprint? blueprint = null,
		Func<float, float, bool>? isExcludedWorldXZ = null)
	{
		int count = Mathf.Clamp(instanceCount, 1, 350);

		MultiMeshInstance3D node = existing;
		if (node == null || !GodotObject.IsInstanceValid(node))
		{
			var mm = new MultiMesh
			{
				TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
				UseColors = true,
				Mesh = GetSharedMesh(),
				InstanceCount = count
			};

			node = new MultiMeshInstance3D
			{
				Name = "GroundMicroScatter",
				Multimesh = mm,
				CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
				GIMode = GeometryInstance3D.GIModeEnum.Disabled
			};
		}

		MultiMesh multiMesh = node.Multimesh;
		if (multiMesh.InstanceCount != count)
			multiMesh.InstanceCount = count;

		Color[] palette = PixelPaletteForge.ForSeed(zoneSeed).Colors;
		ulong seed = CartographerMath.CombineSeed64((ulong)(uint)baseSeed, $"micro:{cell.X}:{cell.Y}");
		var rng = new RandomNumberGenerator { Seed = seed };

		float originX = cell.X * chunkWorldSize;
		float originZ = cell.Y * chunkWorldSize;

		int written = 0;
		for (int i = 0; i < count; i++)
		{
			float localX = rng.RandfRange(0.5f, chunkWorldSize - 0.5f);
			float localZ = rng.RandfRange(0.5f, chunkWorldSize - 0.5f);
			float worldX = originX + localX;
			float worldZ = originZ + localZ;

			if (isExcludedWorldXZ != null && isExcludedWorldXZ(worldX, worldZ))
				continue;

			float groundY = sampleHeightFn != null
				? sampleHeightFn(worldX, worldZ)
				: LithoForgeBasalt.SampleWorldHeight(baseSeed, worldX, worldZ);

			if (!float.IsFinite(groundY))
				continue;

			float roll = rng.Randf();
			Vector3 scale;
			Color color;
			float yEmbed;

			if (blueprint != null)
			{
				RuinTileRole role = blueprint.SampleTileRole(localX, localZ);
				if (role == RuinTileRole.ColonnadeWall || role == RuinTileRole.PlazaEdge)
				{
					// Masonry rubble along wall/edge bands (Rows 1 and 3, wider flatter scale).
					float h = rng.RandfRange(0.40f, 0.85f);
					float w = rng.RandfRange(0.95f, 1.85f);
					scale = new Vector3(w, h, w * rng.RandfRange(0.75f, 1.25f));
					int row = roll < 0.65f ? 1 : 3;
					color = SampleRow(palette, row, rng.RandiRange(0, 3));
					yEmbed = h * 0.14f;
				}
				else if (role == RuinTileRole.AnomalySocket)
				{
					// Accent crystal shards around anomaly sockets (Row 2).
					float h = rng.RandfRange(0.85f, 1.85f);
					float w = rng.RandfRange(0.42f, 0.72f);
					scale = new Vector3(w, h, w);
					color = SampleRow(palette, 2, rng.RandiRange(0, 3));
					yEmbed = h * 0.28f;
				}
				else
				{
					// Thin clutter inside courtyards / breach paths so traversable ruin interiors stay clear.
					if (roll < 0.55f)
						continue;

					float h = rng.RandfRange(0.45f, 1.05f);
					float w = rng.RandfRange(0.45f, 0.85f);
					scale = new Vector3(w, h, w);
					int row = roll < 0.85f ? 0 : 2;
					color = SampleRow(palette, row, rng.RandiRange(0, 3));
					yEmbed = h * 0.22f;
				}
			}
			else if (roll < 0.50f)
			{
				// Grass tuft (row 0)
				float h = rng.RandfRange(0.55f, 1.35f);
				float w = rng.RandfRange(0.5f, 0.95f);
				scale = new Vector3(w, h, w);
				color = SampleRow(palette, 0, rng.RandiRange(0, 3));
				yEmbed = h * 0.25f;
			}
			else if (roll < 0.85f)
			{
				// Pebble / low rock (row 1)
				float h = rng.RandfRange(0.5f, 0.95f);
				float w = rng.RandfRange(0.75f, 1.65f);
				scale = new Vector3(w, h, w * rng.RandfRange(0.8f, 1.2f));
				color = SampleRow(palette, 1, rng.RandiRange(0, 3));
				yEmbed = h * 0.15f;
			}
			else
			{
				// Small crystal shard (row 2 accent)
				float h = rng.RandfRange(0.75f, 1.8f);
				float w = rng.RandfRange(0.4f, 0.7f);
				scale = new Vector3(w, h, w);
				color = SampleRow(palette, 2, rng.RandiRange(0, 3));
				yEmbed = h * 0.30f;
			}

			Basis rot = Basis.Identity
				.Rotated(Vector3.Up, rng.RandfRange(0f, Mathf.Tau))
				.Rotated(Vector3.Right, rng.RandfRange(-0.18f, 0.18f))
				.Scaled(scale);

			Vector3 localPos = new Vector3(localX, groundY + yEmbed, localZ);
			multiMesh.SetInstanceTransform(written, new Transform3D(rot, localPos));
			multiMesh.SetInstanceColor(written, color);
			written++;
		}

		multiMesh.VisibleInstanceCount = written;
		node.Visible = written > 0;
		return node;
	}

	/// <summary>
	/// Partial dirty-rect update: re-samples height and updates transforms ONLY for instances
	/// whose chunk-local (X, Z) lies inside localDirtyRect (padded by scatter footprint radius).
	/// Returns the number of instances updated; leaves all outside instances bit-identical.
	/// </summary>
	public static int UpdateDirtyRect(
		MultiMeshInstance3D node,
		Vector2I cell,
		Rect2I localDirtyRect,
		float chunkWorldSize,
		int baseSeed,
		Func<float, float, float> sampleHeightFn,
		float padding = 1.5f)
	{
		if (node?.Multimesh == null || !GodotObject.IsInstanceValid(node))
			return 0;

		var mm = node.Multimesh;
		int count = mm.VisibleInstanceCount;
		if (count <= 0)
			return 0;

		float minX = localDirtyRect.Position.X - padding;
		float minZ = localDirtyRect.Position.Y - padding;
		float maxX = localDirtyRect.End.X + padding;
		float maxZ = localDirtyRect.End.Y + padding;
		float originX = cell.X * chunkWorldSize;
		float originZ = cell.Y * chunkWorldSize;

		int updated = 0;
		for (int i = 0; i < count; i++)
		{
			Transform3D xform = mm.GetInstanceTransform(i);
			Vector3 pos = xform.Origin;
			if (pos.X < minX || pos.X > maxX || pos.Z < minZ || pos.Z > maxZ)
				continue;

			float worldX = originX + pos.X;
			float worldZ = originZ + pos.Z;
			float groundY = sampleHeightFn != null
				? sampleHeightFn(worldX, worldZ)
				: LithoForgeBasalt.SampleWorldHeight(baseSeed, worldX, worldZ);

			if (!float.IsFinite(groundY))
				continue;

			xform.Origin = new Vector3(pos.X, groundY + 0.25f, pos.Z);
			mm.SetInstanceTransform(i, xform);
			updated++;
		}
		return updated;
	}

	/// <summary>
	/// Hides and resets a chunk's micro-scatter MultiMesh for reuse without freeing VRAM.
	/// </summary>
	public static void Park(MultiMeshInstance3D node)
	{
		if (node == null || !GodotObject.IsInstanceValid(node))
			return;

		if (node.Multimesh != null)
			node.Multimesh.VisibleInstanceCount = 0;

		node.Visible = false;
	}

	private static Color SampleRow(Color[] palette, int row, int col)
	{
		if (palette == null || palette.Length == 0)
			return Colors.White;

		int idx = (row * 4 + col) % palette.Length;
		return palette[idx];
	}
}
