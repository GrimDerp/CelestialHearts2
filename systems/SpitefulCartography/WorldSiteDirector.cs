using Godot;
using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.SpitefulCartography;
using CelestialHearts2.Systems.Tracery;

namespace SpitefulCartography;

public static class WorldSiteDirector
{
	public static WorldFeatureManifest BuildZoneManifest(
		int worldSeed,
		string zoneId,
		Func<float, float, float> sampleHeightFn,
		AetherWeaveRegistry weaveRegistry,
		float chunkWorldSize = 256f)
{
	var manifest = new WorldFeatureManifest();
	int siteSeed =
		CelestialHearts2.Systems.Tracery.TracerySeedRegistry.Derive(worldSeed, $"{zoneId}_sites");
	var rng = new Random(siteSeed);

	// Resolve GM / Tracery narrative hooks for zone landmarks (stubbed)
	// var introLines = CelestialHearts2.Systems.Tracery.TracerySimulator.Resolve(
	// 	CelestialHearts2.Systems.Tracery.BuiltInScripts.LoadingIntro(), siteSeed);

	int siteCount = 12;
	for (int i = 0; i < siteCount; i++)
	{
		FeatureKind kind = (FeatureKind)(i % 5);
		float angle = (float)(rng.NextDouble() * Mathf.Tau);
		float dist = 45f + (float)(rng.NextDouble() * 180f);
		float wx = Mathf.Cos(angle) * dist;
		float wz = Mathf.Sin(angle) * dist;

		// Snap site XZ toward the nearest chunk seam (<= 4.0m) so caves, overhangs,
		// and shrines reliably pass SubterraneanPocketForge.IsNearChunkSeam (<= 6.0m).
		Vector2 snappedXZ = SubterraneanPocketForge.SnapXZToNearestSeam(wx, wz, chunkWorldSize, maxSeamOffset: 4.0f);
		wx = snappedXZ.X;
		wz = snappedXZ.Y;

		float groundY = sampleHeightFn(wx, wz);

		// Caves & Dungeons sit slightly below surface; Cliffs & Shrines sit on/above surface
		float wy = (kind == FeatureKind.Cave || kind ==
			FeatureKind.Dungeon)
			? groundY - 4f
			: groundY + 2f;

		string siteId = $"{zoneId}_site_{i}";
		string tagId =
			$"tag_{kind.ToString().ToLowerInvariant()}_{i}";
weaveRegistry.ApplyToEntity(siteId, tagId);
float scaleTier = (i % 3) switch
{
	0 => 1.0f,  // Medium
	1 => 1.35f, // Large
	_ => 1.75f  // Gargantuan
};
float baseRadius = kind == FeatureKind.Dungeon ? 24f : 16f;
manifest.RegisterSite(new WorldFeatureSite(
SiteId: siteId,
Kind: kind,
WorldOrigin: new Vector3(wx, wy, wz),
Radius: baseRadius * scaleTier,
EntranceRadius: (kind == FeatureKind.Cave || kind
== FeatureKind.Dungeon) ? 5.5f : 0f,
NarrativeTagId: tagId,
LocalSeed: siteSeed + i * 97
));
}
return manifest;
}
}