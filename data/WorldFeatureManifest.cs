using Godot;
using System.Collections.Generic;

namespace SpitefulCartography;

public enum FeatureKind { Cave, CliffOverhang, Shrine, Dungeon, Ruins }

public sealed record WorldFeatureSite(
    string SiteId,
    FeatureKind Kind,
    Vector3 WorldOrigin,
    float Radius,
    string NarrativeTagId
);

public sealed class WorldFeatureManifest
{
    private readonly List<WorldFeatureSite> _sites = new();

    public void RegisterSite(WorldFeatureSite site) => _sites.Add(site);

    public IEnumerable<WorldFeatureSite> GetSitesInBounds(Rect2 xzBounds)
    {
        foreach (var site in _sites)
        {
            var siteRect = new Rect2(
                site.WorldOrigin.X - site.Radius,
                site.WorldOrigin.Z - site.Radius,
                site.Radius * 2f,
                site.Radius * 2f
            );
            if (xzBounds.Intersects(siteRect))
                yield return site;
        }
    }
}
