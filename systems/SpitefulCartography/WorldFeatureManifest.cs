using Godot;
using System.Collections.Generic;

namespace SpitefulCartography;

public enum FeatureKind { Cave, CliffOverhang, Shrine, Dungeon, Ruins }

/// <summary>
/// Optional external line generator (e.g., TracerySimulator or DialogueFactory).
/// Receives a topic key (like "landing", "interact", "aether_grant") and returns a resolved line.
/// </summary>
public delegate string FeatureLineGenerator(string topic);

public sealed record WorldFeatureSite(
    string SiteId,
    FeatureKind Kind,
    Vector3 WorldOrigin,
    float Radius,
    string NarrativeTagId,
    int LocalSeed = 0,  // Per-site seed for deterministic flavor
    FeatureLineGenerator? LineGenerator = null,  // Tracery/DialogueFactory hook for GM lines
    float EntranceRadius = 0f  // Cave/Dungeon entrance radius (default 0 for surface features)
);

public sealed class WorldFeatureManifest
{
    private readonly List<WorldFeatureSite> _sites = new();

    public void RegisterSite(WorldFeatureSite site) => _sites.Add(site);

    /// <summary>
    /// Speak about this feature via its LineGenerator (Tracery/DialogueFactory),
    /// falling back to built-in snark if no grammar is bound yet.
    /// </summary>
    public void SayAboutFeature(WorldFeatureSite site, string fallbackLine)
    {
        string resolved = site.LineGenerator?.Invoke(site.NarrativeTagId);
        GD.Print($"[Feature:{site.SiteId}] {(!string.IsNullOrWhiteSpace(resolved) ? resolved : fallbackLine)}");
    }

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
