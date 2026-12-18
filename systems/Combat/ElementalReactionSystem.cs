using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CelestialHearts.Combat
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CosmicPole
    {
        None,
        Lunar,
        Solar,
        Void,
        Astral,
        Aether,
        Abyssal
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TerrestrialElement
    {
        None,
        Terra,
        Ignis,
        Aqua,
        Ventus
    }

    public enum HybridReaction
    {
        None,

        // 3 Cosmic Opposing Fusions
        Eclipse,        // Lunar + Solar
        Singularity,    // Void + Astral
        Ouroboros,      // Aether + Abyssal

        // 6 Terrestrial Element Combos
        Magma,          // Terra + Ignis
        Mire,           // Terra + Aqua
        Sandstorm,      // Terra + Ventus
        Steam,          // Ignis + Aqua
        Wildfire,       // Ignis + Ventus
        Tempest,        // Aqua + Ventus

        // 24 Cosmic + Element Infusions
        // Lunar (4)
        Permafrost,     // Lunar + Terra
        Coldfire,       // Lunar + Ignis
        Riptide,        // Lunar + Aqua
        Mistral,        // Lunar + Ventus

        // Solar (4)
        Vitrify,        // Solar + Terra
        Hellfire,       // Solar + Ignis
        Scald,          // Solar + Aqua
        SolarFlare,     // Solar + Ventus

        // Void (4)
        GravityWell,    // Void + Terra
        Ashfall,        // Void + Ignis
        AbyssalTrench,  // Void + Aqua
        Vacuum,         // Void + Ventus

        // Astral (4)
        Starfall,       // Astral + Terra
        Nova,           // Astral + Ignis
        Nebula,         // Astral + Aqua
        Aurora,         // Astral + Ventus

        // Aether (4)
        Overgrowth,     // Aether + Terra
        Soulfire,       // Aether + Ignis
        Lifestream,     // Aether + Aqua
        Zephyr,         // Aether + Ventus

        // Abyssal (4)
        Blight,         // Abyssal + Terra
        Brimstone,      // Abyssal + Ignis
        Maelstrom,      // Abyssal + Aqua
        Miasma          // Abyssal + Ventus
    }

    public struct MagicSignature
    {
        [JsonPropertyName("cosmic")] public CosmicPole Cosmic { get; set; }
        [JsonPropertyName("element")] public TerrestrialElement Element { get; set; }
        [JsonPropertyName("is_healing")] public bool IsHealingIntent { get; set; }

        public MagicSignature(
            CosmicPole cosmic = CosmicPole.None,
            TerrestrialElement element = TerrestrialElement.None,
            bool isHealing = false)
        {
            Cosmic = cosmic;
            Element = element;
            IsHealingIntent = isHealing;
        }

        public bool IsEmpty => Cosmic == CosmicPole.None && Element == TerrestrialElement.None;
    }

    public struct ReactionOutcome
    {
        public HybridReaction Reaction;
        public float DamageMultiplier;
        public float ZoneBreakBonusMult; // Extra break damage to limbs/zones
        public float CtbDelayBonus;      // Extra Action Value (AV) pushback on enemy
        public bool InvertHealingToDamage;
        public bool AbsorbAsHealing;
        public string AppliedStatusTag;
        public string NarrativeTagId;    // Hook for AetherWeave & Tracery
    }

    public static class ElementalReactionSystem
    {
        private static readonly Dictionary<(TerrestrialElement, TerrestrialElement), HybridReaction> ElementCombos = new()
        {
            { (TerrestrialElement.Terra, TerrestrialElement.Ignis), HybridReaction.Magma },
            { (TerrestrialElement.Ignis, TerrestrialElement.Terra), HybridReaction.Magma },

            { (TerrestrialElement.Terra, TerrestrialElement.Aqua), HybridReaction.Mire },
            { (TerrestrialElement.Aqua, TerrestrialElement.Terra), HybridReaction.Mire },

            { (TerrestrialElement.Terra, TerrestrialElement.Ventus), HybridReaction.Sandstorm },
            { (TerrestrialElement.Ventus, TerrestrialElement.Terra), HybridReaction.Sandstorm },

            { (TerrestrialElement.Ignis, TerrestrialElement.Aqua), HybridReaction.Steam },
            { (TerrestrialElement.Aqua, TerrestrialElement.Ignis), HybridReaction.Steam },

            { (TerrestrialElement.Ignis, TerrestrialElement.Ventus), HybridReaction.Wildfire },
            { (TerrestrialElement.Ventus, TerrestrialElement.Ignis), HybridReaction.Wildfire },

            { (TerrestrialElement.Aqua, TerrestrialElement.Ventus), HybridReaction.Tempest },
            { (TerrestrialElement.Ventus, TerrestrialElement.Aqua), HybridReaction.Tempest }
        };

        private static readonly Dictionary<(CosmicPole, TerrestrialElement), HybridReaction> Infusions = new()
        {
            // Lunar
            { (CosmicPole.Lunar, TerrestrialElement.Terra), HybridReaction.Permafrost },
            { (CosmicPole.Lunar, TerrestrialElement.Ignis), HybridReaction.Coldfire },
            { (CosmicPole.Lunar, TerrestrialElement.Aqua), HybridReaction.Riptide },
            { (CosmicPole.Lunar, TerrestrialElement.Ventus), HybridReaction.Mistral },

            // Solar
            { (CosmicPole.Solar, TerrestrialElement.Terra), HybridReaction.Vitrify },
            { (CosmicPole.Solar, TerrestrialElement.Ignis), HybridReaction.Hellfire },
            { (CosmicPole.Solar, TerrestrialElement.Aqua), HybridReaction.Scald },
            { (CosmicPole.Solar, TerrestrialElement.Ventus), HybridReaction.SolarFlare },

            // Void
            { (CosmicPole.Void, TerrestrialElement.Terra), HybridReaction.GravityWell },
            { (CosmicPole.Void, TerrestrialElement.Ignis), HybridReaction.Ashfall },
            { (CosmicPole.Void, TerrestrialElement.Aqua), HybridReaction.AbyssalTrench },
            { (CosmicPole.Void, TerrestrialElement.Ventus), HybridReaction.Vacuum },

            // Astral
            { (CosmicPole.Astral, TerrestrialElement.Terra), HybridReaction.Starfall },
            { (CosmicPole.Astral, TerrestrialElement.Ignis), HybridReaction.Nova },
            { (CosmicPole.Astral, TerrestrialElement.Aqua), HybridReaction.Nebula },
            { (CosmicPole.Astral, TerrestrialElement.Ventus), HybridReaction.Aurora },

            // Aether
            { (CosmicPole.Aether, TerrestrialElement.Terra), HybridReaction.Overgrowth },
            { (CosmicPole.Aether, TerrestrialElement.Ignis), HybridReaction.Soulfire },
            { (CosmicPole.Aether, TerrestrialElement.Aqua), HybridReaction.Lifestream },
            { (CosmicPole.Aether, TerrestrialElement.Ventus), HybridReaction.Zephyr },

            // Abyssal
            { (CosmicPole.Abyssal, TerrestrialElement.Terra), HybridReaction.Blight },
            { (CosmicPole.Abyssal, TerrestrialElement.Ignis), HybridReaction.Brimstone },
            { (CosmicPole.Abyssal, TerrestrialElement.Aqua), HybridReaction.Maelstrom },
            { (CosmicPole.Abyssal, TerrestrialElement.Ventus), HybridReaction.Miasma }
        };

        public static ReactionOutcome ResolveHit(
            MagicSignature incoming,
            MagicSignature primedZoneState,
            HashSet<string> targetTags,
            float baseAffinityMult = 1.0f)
        {
            var outcome = new ReactionOutcome
            {
                Reaction = HybridReaction.None,
                DamageMultiplier = baseAffinityMult,
                ZoneBreakBonusMult = 1.0f,
                CtbDelayBonus = 0f,
                AppliedStatusTag = string.Empty,
                NarrativeTagId = string.Empty
            };

            bool isUndead = targetTags.Contains("UNDEAD");
            bool isConductive = targetTags.Contains("LIGHTNING_CONDUCTIVE");

            // 1. FF Tactics Undead + Aether / Abyssal Inversion
            if (isUndead)
            {
                if (incoming.Cosmic == CosmicPole.Aether)
                {
                    outcome.InvertHealingToDamage = incoming.IsHealingIntent;
                    outcome.DamageMultiplier *= 2.0f;
                    outcome.ZoneBreakBonusMult = 1.75f;
                    outcome.NarrativeTagId = "magic_aether_purify_undead";
                    return outcome;
                }

                if (incoming.Cosmic == CosmicPole.Abyssal)
                {
                    outcome.AbsorbAsHealing = true;
                    outcome.NarrativeTagId = "magic_abyssal_mend_undead";
                    return outcome;
                }
            }

            // 2. Opposing Cosmic Axis Fusions (Primed Pole + Incoming Opposite Pole)
            if (IsPair(incoming.Cosmic, primedZoneState.Cosmic, CosmicPole.Lunar, CosmicPole.Solar))
            {
                outcome.Reaction = HybridReaction.Eclipse;
                outcome.DamageMultiplier *= 1.75f;
                outcome.ZoneBreakBonusMult = 1.6f;
                outcome.AppliedStatusTag = "ECLIPSED";
            }
            else if (IsPair(incoming.Cosmic, primedZoneState.Cosmic, CosmicPole.Void, CosmicPole.Astral))
            {
                outcome.Reaction = HybridReaction.Singularity;
                outcome.DamageMultiplier *= 1.85f;
                outcome.CtbDelayBonus = 6.0f; // Heavy turn delay
                outcome.AppliedStatusTag = "GRAVITY_LOCKED";
            }
            else if (IsPair(incoming.Cosmic, primedZoneState.Cosmic, CosmicPole.Aether, CosmicPole.Abyssal))
            {
                outcome.Reaction = HybridReaction.Ouroboros;
                outcome.DamageMultiplier *= 1.65f;
                outcome.AppliedStatusTag = "SOUL_SIPHON";
            }
            // 3. Terrestrial Element + Element Combos
            else if (incoming.Element != TerrestrialElement.None &&
                     primedZoneState.Element != TerrestrialElement.None &&
                     ElementCombos.TryGetValue((incoming.Element, primedZoneState.Element), out var elemCombo))
            {
				outcome.Reaction = elemCombo;
outcome.DamageMultiplier *= 1.5f;
ApplyElementComboBonuses(ref outcome, elemCombo, isConductive);
}
// 4. Cosmic + Element Infusions (Either on same spell or primed zone + incoming)
else
{
CosmicPole c = incoming.Cosmic != CosmicPole.None ? incoming.Cosmic : primedZoneState.Cosmic;
TerrestrialElement e = incoming.Element != TerrestrialElement.None ? incoming.Element : primedZoneState.Element;
if (c != CosmicPole.None && e != TerrestrialElement.None &&
Infusions.TryGetValue((c, e), out var infusion))
{
outcome.Reaction = infusion;
outcome.DamageMultiplier *= 1.4f;
outcome.ZoneBreakBonusMult = 1.25f;
outcome.AppliedStatusTag = infusion.ToString().ToUpperInvariant();
}
}
if (outcome.Reaction != HybridReaction.None)
{
outcome.NarrativeTagId = $"reaction_{outcome.Reaction.ToString().ToLowerInvariant()}";
}
return outcome;
}
private static bool IsPair(CosmicPole a, CosmicPole b, CosmicPole p1, CosmicPole p2)
=> (a == p1 && b == p2) || (a == p2 && b == p1);
private static void ApplyElementComboBonuses(ref ReactionOutcome outcome, HybridReaction combo, bool isConductive)
{
switch (combo)
{
case HybridReaction.Magma:
case HybridReaction.Vitrify:
outcome.ZoneBreakBonusMult = 1.8f; // Melts armor/zones
outcome.AppliedStatusTag = "MELTED_ARMOR";
break;
case HybridReaction.Tempest:
outcome.DamageMultiplier *= isConductive ? 1.4f : 1.0f; // Extra spike on LIGHTNING_CONDUCTIVE
outcome.CtbDelayBonus = 4.0f;
outcome.AppliedStatusTag = "SHOCKED";
break;
case HybridReaction.Mire:
outcome.CtbDelayBonus = 5.0f;
outcome.AppliedStatusTag = "BOGGED";
break;
case HybridReaction.Sandstorm:
case HybridReaction.Steam:
outcome.AppliedStatusTag = "OBSCURED";
break;
case HybridReaction.Wildfire:
outcome.DamageMultiplier *= 1.2f;
outcome.AppliedStatusTag = "SCORCHED";
break;
}
}
}
}
