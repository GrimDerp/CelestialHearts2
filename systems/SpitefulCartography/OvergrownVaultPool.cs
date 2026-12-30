using Godot;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Pre-bakes 2–3 spherified vault-dome ArrayMesh + ConcavePolygonShape3D variants once per zone
/// and pools their MeshInstance3D / StaticBody3D / CollisionShape3D nodes for zero-alloc streaming.
/// </summary>
public sealed class OvergrownVaultPool
{
	public sealed class VaultSlot
	{
		public Node3D Root;
		public MeshInstance3D DomeMesh;
		public StaticBody3D Body;
		public CollisionShape3D ColShape;
		public MultiMeshInstance3D Crystals;
		public bool InUse;
	}

	private readonly ArrayMesh[] _domeMeshes;
	private readonly ConcavePolygonShape3D[] _domeShapes;
	private readonly List<VaultSlot> _pool = new();

	public int VariantCount => _domeMeshes.Length;

	public OvergrownVaultPool(
		Node3D parent,
		int worldSeed,
		string zoneId,
		Color accentColor,
		int variantCount = 3,
		int poolSize = 12)
	{
		int count = Mathf.Clamp(variantCount, 2, 3);
		_domeMeshes = new ArrayMesh[count];
		_domeShapes = new ConcavePolygonShape3D[count];

		var mat = PainterAdeptRydia.CreateBiomeMaterial(CartographerMath.CombineSeedInt(worldSeed, $"{zoneId}:vault_mat"));

		for (int i = 0; i < count; i++)
		{
			int seed = CartographerMath.CombineSeedInt(worldSeed, $"{zoneId}:vault_dome:{i}");
			RawSpherifiedMesh raw = OvergrownVaultBuilder.BuildVaultDomeRawMesh(seed);

			var gVerts = new Vector3[raw.Vertices.Length];
			var gNorms = new Vector3[raw.Normals.Length];
			var gUvs = new Vector2[raw.Uvs.Length];
			var colFaces = new Vector3[raw.Indices.Length];

			for (int v = 0; v < raw.Vertices.Length; v++)
			{
				gVerts[v] = new Vector3(raw.Vertices[v].X, raw.Vertices[v].Y, raw.Vertices[v].Z);
				gNorms[v] = new Vector3(raw.Normals[v].X, raw.Normals[v].Y, raw.Normals[v].Z);
				gUvs[v] = new Vector2(raw.Uvs[v].X, raw.Uvs[v].Y);
			}
			for (int idx = 0; idx < raw.Indices.Length; idx++)
				colFaces[idx] = gVerts[raw.Indices[idx]];

			var arrays = new Godot.Collections.Array();
			arrays.Resize((int)Mesh.ArrayType.Max);
			arrays[(int)Mesh.ArrayType.Vertex] = gVerts;
			arrays[(int)Mesh.ArrayType.Normal] = gNorms;
			arrays[(int)Mesh.ArrayType.TexUV] = gUvs;
			arrays[(int)Mesh.ArrayType.Index] = raw.Indices;

			var mesh = new ArrayMesh();
			mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
			_domeMeshes[i] = mesh;

			var shape = new ConcavePolygonShape3D();
			shape.SetFaces(colFaces);
			_domeShapes[i] = shape;
		}

		for (int i = 0; i < poolSize; i++)
		{
			var root = new Node3D { Name = $"VaultDome_{i}", Visible = false };
			var dome = new MeshInstance3D { MaterialOverride = mat };
			var body = new StaticBody3D();
			var col = new CollisionShape3D { Disabled = true };
			body.AddChild(col);
			root.AddChild(dome);
			root.AddChild(body);
			parent.AddChild(root);

			_pool.Add(new VaultSlot
			{
				Root = root,
				DomeMesh = dome,
				Body = body,
				ColShape = col,
				InUse = false
			});
		}
	}

	public VaultSlot Claim(int variantIndex, Vector3 worldPos, float yawRadians, List<Vector3> crystalLocalPoints, int seed, Color accentColor)
	{
		VaultSlot slot = null;
		for (int i = 0; i < _pool.Count; i++)
		{
			if (!_pool[i].InUse)
			{
				slot = _pool[i];
				break;
			}
		}
		if (slot == null)
			return null;

		int v = Mathf.PosMod(variantIndex, _domeMeshes.Length);
		slot.InUse = true;
		slot.Root.Position = worldPos;
		slot.Root.Rotation = new Vector3(0f, yawRadians, 0f);
		slot.DomeMesh.Mesh = _domeMeshes[v];
		slot.ColShape.Shape = _domeShapes[v];
		slot.ColShape.Disabled = false;
		slot.Root.Visible = true;

		if (crystalLocalPoints != null && crystalLocalPoints.Count > 0)
		{
			var crystals = AetherCrystalSpawner.CreateAnomalySpireCluster(crystalLocalPoints, seed, accentColor);
			if (crystals != null)
			{
				slot.Root.AddChild(crystals);
				slot.Crystals = crystals;
			}
		}

		return slot;
	}

	public static void Release(VaultSlot slot)
	{
		if (slot == null)
			return;

		slot.InUse = false;
		if (slot.ColShape != null && GodotObject.IsInstanceValid(slot.ColShape))
			slot.ColShape.Disabled = true;
		if (slot.Root != null && GodotObject.IsInstanceValid(slot.Root))
			slot.Root.Visible = false;
		if (slot.Crystals != null && GodotObject.IsInstanceValid(slot.Crystals))
		{
			slot.Crystals.QueueFree();
			slot.Crystals = null;
		}
	}
}
