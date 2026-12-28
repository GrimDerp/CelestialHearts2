using System;
using System.Collections.Generic;
using CelestialHearts2.Systems.Entities;
using Godot;

namespace CelestialHearts2.Systems.CreativeSeed;

public enum KenazStyle { SymmetricalDualTorch, DirectionalSpearhead }
public enum GestationState { Dormant, Incubating, Gestated, Manifested }

[Flags]
public enum GhostRuneFlags
{
    None   = 0,
    Othala = 1 << 0, // ᛟ heritage / enclosure when lower Gebo legs extend
    Wunjo  = 1 << 1  // ᚹ harmony / joy when vertical stave aligns
}

/// <summary>
/// Structural anchor (Gebo ᚷ): establishes the container of exchange & reciprocity.
/// Drawn FIRST to bind two sources (e.g., player prompt + AI GM seed).
/// </summary>
public readonly record struct GeboExchange(
    string PrimaryId,
    string PartnerId,
    string FluxAffinity,
    float Reciprocity,   // 0..1 balance of give-and-take
    float LegExtension); // > 0.72f risks waking ghost rune Othala (ᛟ)

/// <summary>
/// Creative fire (Kenaz ᚲ): ignites spark, mutation variance, and illumination.
/// Drawn SECOND inside the Gebo container.
/// </summary>
public readonly record struct KenazSpark(
    KenazStyle Style,
    float SparkIntensity, // 0..1 torch heat (biases Crit / Presence / Mutation)
    float Illumination,   // 0..1 technical clarity (biases Int / Wis / Hit)
    bool VerticalStave);  // true risks waking ghost rune Wunjo (ᚹ)

/// <summary>
/// Sealed seed vessel (Ingwaz ᛜ): holds potential energy so the design gestates cleanly.
/// Drawn LAST to close the bind rune.
/// </summary>
public sealed record IngwazVessel(
    int FinalSeed,
    GestationState State,
    float IncubationProgress, // 0..1 -> hits 1.0 to unlock next VisualFidelityTier
    GhostRuneFlags GhostRunes,
    EntityStats BaseStats,
    IReadOnlyList<string> NarrativeTagIds);

/// <summary>
/// Friofusi (FRYOH-foo-see) — drop-in replacement for CreativeSeed.cs.
/// Phonetic galdr hash order: NG (Ingwaz) - K (Kenaz) - G (Gebo),
/// Inscription execution order: 1. Gebo (bind) -> 2. Kenaz (ignite) -> 3. Ingwaz (seal).
/// </summary>
public sealed class FrioFusionSeed
{
    public const string Chant = "Frjófúsi";
    public const string Galdr = "NG-K-G";

    private static readonly string[] FluxPool =
        { "LunarFlux", "SolarFlux", "AstralFlux", "TerraNova", "VoidFlux" };

    public string SeedId { get; }
    public GeboExchange Gebo { get; }
    public KenazSpark Kenaz { get; }
    public IngwazVessel Ingwaz { get; private set; }

    private FrioFusionSeed(string seedId, GeboExchange gebo, KenazSpark kenaz, IngwazVessel ingwaz)
    {
        SeedId = seedId;
        Gebo = gebo;
        Kenaz = kenaz;
        Ingwaz = ingwaz;
    }

    /// <summary>
    /// Inscribes a new deterministic seed strictly following traditional stroke order:
    /// 1. Gebo (container) -> 2. Kenaz (spark) -> 3. Ingwaz (sealed vessel).
    /// </summary>
    public static FrioFusionSeed Inscribe(
        int worldSeed,
        string primaryId,
        string partnerId = "AI_GM",
        KenazStyle style = KenazStyle.DirectionalSpearhead)
    {
        // Step 1: GEBO (ᚷ) — establish the container of exchange
        int geboHash = DeriveHash(worldSeed, $"G:{primaryId}<>{partnerId}");
        var geboRng = new Random(geboHash);
        var gebo = new GeboExchange(
            PrimaryId: primaryId,
            PartnerId: partnerId,
            FluxAffinity: FluxPool[Math.Abs(geboHash) % FluxPool.Length],
            Reciprocity: 0.35f + (float)geboRng.NextDouble() * 0.65f,
            LegExtension: (float)geboRng.NextDouble());

        // Step 2: KENAZ (ᚲ) — ignite the creative spark inside Gebo
        int kenazHash = DeriveHash(geboHash, $"K:{style}:{Chant}");
        var kenazRng = new Random(kenazHash);
        var kenaz = new KenazSpark(
            Style: style,
            SparkIntensity: (float)kenazRng.NextDouble(),
            Illumination: (float)kenazRng.NextDouble(),
            VerticalStave: kenazRng.NextDouble() > 0.85); // rare alignment

        // Step 3: INGWAZ (ᛜ) — seal the diamond vessel and roll ghost runes + DNA stats
        int ingwazHash = DeriveHash(kenazHash, $"NG:{Galdr}");
        var ingRng = new Random(ingwazHash);

        var ghosts = GhostRuneFlags.None;
        if (gebo.LegExtension > 0.72f) ghosts |= GhostRuneFlags.Othala;
        if (kenaz.VerticalStave)       ghosts |= GhostRuneFlags.Wunjo;

        var tags = new List<string> { gebo.FluxAffinity, $"kenaz:{style.ToString().ToLowerInvariant()}" };
        if (ghosts.HasFlag(GhostRuneFlags.Othala)) tags.Add("ghost:othala_heritage");
        if (ghosts.HasFlag(GhostRuneFlags.Wunjo))  tags.Add("ghost:wunjo_harmony");

        var stats = new EntityStats
        {
            Str      = 8 + ingRng.Next(0, 8),
            Dex      = 8 + (int)(kenaz.SparkIntensity * 8),
            Con      = 8 + (int)(gebo.Reciprocity * 8),
            Int      = 8 + (int)(kenaz.Illumination * 8),
            Wis      = 8 + ingRng.Next(0, 7),
            Cha      = 8 + (int)(gebo.Reciprocity * 7),
            Presence = 40 + (int)(kenaz.SparkIntensity * 40),
            Luck     = 3 + (ghosts != GhostRuneFlags.None ? 4 : ingRng.Next(0, 6)),
            Bravery  = 20 + (int)(kenaz.SparkIntensity * 30),
            Faith    = 25 + (int)(gebo.Reciprocity * 30),
            Hit      = 75 + (int)(kenaz.Illumination * 18),
            Crit     = 8  + (int)(kenaz.SparkIntensity * 22)
        };

        var vessel = new IngwazVessel(
            FinalSeed: ingwazHash,
            State: GestationState.Incubating,
            IncubationProgress: 0f,
            GhostRunes: ghosts,
            BaseStats: stats,
            NarrativeTagIds: tags);

        return new FrioFusionSeed($"{primaryId}_{Math.Abs(ingwazHash % 10000):D4}", gebo, kenaz, vessel);
    }

    /// <summary>
    /// Sacred exchange: combines two existing seeds (e.g., player ship + Founding Agent prompt)
    /// into a fresh gestating Friofusi child seed.
    /// </summary>
    public static FrioFusionSeed CrossExchange(FrioFusionSeed a, FrioFusionSeed b, KenazStyle style = KenazStyle.SymmetricalDualTorch)
    {
        int blendedWorld = HashCode.Combine(a.Ingwaz.FinalSeed, b.Ingwaz.FinalSeed);
        return Inscribe(blendedWorld, a.Gebo.PrimaryId, b.Gebo.PrimaryId, style);
    }

    /// <summary>
    /// Advances Ingwaz gestation using rate-independent delta (respects 24fps paint cadence).
    /// Returns true the frame the vessel finishes sealing and is ready to evolve/manifest.
    /// </summary>
    public bool TickGestation(float deltaSeconds, float chargeRate = 0.25f)
    {
        if (Ingwaz.State is GestationState.Gestated or GestationState.Manifested)
            return false;

        float next = Mathf.Clamp(Ingwaz.IncubationProgress + deltaSeconds * chargeRate, 0f, 1f);
        bool ready = next >= 1f;
        Ingwaz = Ingwaz with
        {
            IncubationProgress = next,
            State = ready ? GestationState.Gestated : GestationState.Incubating
        };
        return ready;
    }

    /// <summary>
    /// Emits normalized (-1..1) 45-degree stroke segments in exact draw order
    /// so TerminalUi, shaders, or Primitive cores can render the glowing bind rune directly.
    /// </summary>
    public (Vector2 From, Vector2 To, string Layer)[] GetRuneGlyphLines()
    {
        var lines = new List<(Vector2, Vector2, string)>
        {
            // 1. Gebo (ᚷ) — structural X
            (new(-0.85f, -0.85f), new(0.85f,  0.85f), "gebo"),
            (new(-0.85f,  0.85f), new(0.85f, -0.85f), "gebo"),

            // 2. Kenaz (ᚲ) — left chevron spark (plus mirrored/extended spearhead)
            (new(-0.45f, -0.45f), new(0.0f, 0.0f), "kenaz"),
            (new(-0.45f,  0.45f), new(0.0f, 0.0f), "kenaz"),
        };

        if (Kenaz.Style == KenazStyle.SymmetricalDualTorch)
        {
            lines.Add((new(0.45f, -0.45f), new(0.0f, 0.0f), "kenaz"));
            lines.Add((new(0.45f,  0.45f), new(0.0f, 0.0f), "kenaz"));
        }
        else // DirectionalSpearhead — forward-pointing spark arrow
        {
            lines.Add((new(0.50f, -0.35f), new(1.0f, 0.0f), "kenaz"));
            lines.Add((new(0.50f,  0.35f), new(1.0f, 0.0f), "kenaz"));
        }

        // 3. Ingwaz (ᛜ) — closing diamond over center intersection
        lines.Add((new(0.0f, -0.50f), new( 0.50f, 0.0f), "ingwaz"));
        lines.Add((new(0.50f, 0.0f),  new( 0.0f,  0.50f), "ingwaz"));
        lines.Add((new(0.0f,  0.50f), new(-0.50f, 0.0f), "ingwaz"));
        lines.Add((new(-0.50f, 0.0f), new( 0.0f, -0.50f), "ingwaz"));

        return lines.ToArray();
    }

    private static int DeriveHash(int seed, string purpose)
    {
        unchecked
        {
            int h = seed * 31 + 17;
            foreach (char c in purpose) h = h * 31 + c;
            return h;
        }
    }
}
