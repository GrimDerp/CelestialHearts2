/* not wuite ready yet :)

// Complete C# Cluster Spawner (SkylineClusterSpawner.cs)
using Godot;
using System;
using System.Collections.Generic;
namespace CelestialHearts2.Systems.SpitefulCartography;
public static class SkylineClusterSpawner
{
public struct ClusterHandle
{
public int ClusterId;
public Vector3 Center;
public List<int> SlotIndices;
}
public static bool TrySpawnCluster(
List<SkylineScatter.ScatterSlot> pool,
ZoneRecipeProfile profile,
Color[] palette16,
ArrayMesh[] zoneMeshes,
int clusterIndex,
Vector3 siteCenter,
Func<float, float, float> sampleGroundY,
out ClusterHandle handle)
{
handle = default;
ulong clusterSeed = profile.Seed ^ (ulong)(clusterIndex *
0x9E3779B97F4A7C15UL);
var rng = new RandomNumberGenerator { Seed = clusterSeed };
int satelliteCount = rng.RandiRange(2, 4);
int totalNeeded = 1 + satelliteCount;
var claimed = new
List<SkylineScatter.ScatterSlot>(totalNeeded);
for (int i = 0; i < pool.Count && claimed.Count < totalNeeded;
i++)
{
if (!pool[i].InUse)
claimed.Add(pool[i]);
}
if (claimed.Count < totalNeeded)
return false;
var slotIndices = new List<int>(totalNeeded);
int heroAccent = profile.AccentOrder[clusterIndex % 4];
int satAccent = profile.AccentOrder[(clusterIndex + 1) % 4];
// 1. Configure HERO structure
var hero = claimed[0];
hero.InUse = true;
slotIndices.Add(hero.Index);
float heroGroundY = sampleGroundY(siteCenter.X, siteCenter.Z);
hero.Box.GlobalPosition = new Vector3(siteCenter.X,
heroGroundY - 0.15f, siteCenter.Z);
hero.Box.Rotation = new Vector3(
rng.RandfRange(-0.04f, 0.04f),
rng.RandfRange(0f, Mathf.Tau),
rng.RandfRange(-0.04f, 0.04f)
);
hero.Box.Scale = new Vector3(
rng.RandfRange(1.25f, 1.65f),
rng.RandfRange(1.45f, 2.05f),
rng.RandfRange(1.25f, 1.65f)
);
hero.Box.Mesh = zoneMeshes[clusterIndex % zoneMeshes.Length];
hero.Box.SetInstanceShaderParameter("accent_index",
heroAccent);
hero.Box.SetInstanceShaderParameter("emissive_boost", 1.85f);
hero.Box.SetInstanceShaderParameter("pulse_phase",
rng.RandfRange(0f, Mathf.Tau));
hero.Box.Visible = true;
hero.Beacon.LightColor = palette16[heroAccent];
hero.Beacon.LightEnergy = 9.5f;
hero.Beacon.Visible = true;
// 2. Configure SATELLITE shards using 2D Halton (base 2 =
angle, base 3 = radius)
float innerRadius = 3.2f;
float outerRadius = 7.8f;
int haltonOffset = (clusterIndex * 7) + 1;
for (int s = 0; s < satelliteCount; s++)
{
var sat = claimed[1 + s];
sat.InUse = true;
slotIndices.Add(sat.Index);
int hIdx = haltonOffset + s;
float angle = Halton(hIdx, 2) * Mathf.Tau;
float radius = Mathf.Lerp(innerRadius, outerRadius,
Halton(hIdx, 3));
float wx = siteCenter.X + Mathf.Cos(angle) * radius;
float wz = siteCenter.Z + Mathf.Sin(angle) * radius;
float wy = sampleGroundY(wx, wz);
Vector3 toHero = (siteCenter - new Vector3(wx, wy,
wz)).Normalized();
float lean = rng.RandfRange(-0.14f, 0.18f);
sat.Box.GlobalPosition = new Vector3(wx, wy - 0.12f, wz);
sat.Box.Rotation = new Vector3(
toHero.Z * lean,
rng.RandfRange(0f, Mathf.Tau),
-toHero.X * lean
);
float distFactor = 1.0f - ((radius - innerRadius) /
(outerRadius - innerRadius)) * 0.35f;
sat.Box.Scale = new Vector3(
rng.RandfRange(0.45f, 0.75f) * distFactor,
rng.RandfRange(0.40f, 0.85f) * distFactor,
rng.RandfRange(0.45f, 0.75f) * distFactor
);
sat.Box.Mesh = zoneMeshes[(clusterIndex + 1 + (s % 2)) %
zoneMeshes.Length];
sat.Box.SetInstanceShaderParameter("accent_index",
satAccent);
sat.Box.SetInstanceShaderParameter("emissive_boost",
1.15f);
sat.Box.SetInstanceShaderParameter("pulse_phase",
rng.RandfRange(0f, Mathf.Tau));
sat.Box.Visible = true;
sat.Beacon.Visible = false;
}
handle = new ClusterHandle
{
ClusterId = clusterIndex,
Center = siteCenter,
SlotIndices = slotIndices
};
return true;
}
public static void RecycleCluster(List<SkylineScatter.ScatterSlot>
pool, in ClusterHandle handle)
{
if (handle.SlotIndices == null) return;
for (int i = 0; i < handle.SlotIndices.Count; i++)
{
int idx = handle.SlotIndices[i];
if (idx < 0 || idx >= pool.Count) continue;
var slot = pool[idx];
slot.InUse = false;
slot.Box.Visible = false;
slot.Beacon.Visible = false;
}
}
private static float Halton(int index, int b)
{
float f = 1f, r = 0f;
while (index > 0)
{
f /= b;
r += f * (index % b);
index /= b;
}
return r;
}
}

*/