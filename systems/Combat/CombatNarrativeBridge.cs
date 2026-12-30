using Godot;
using System;
using System.Collections.Generic;

namespace CelestialHearts.Combat
{
    public partial class CombatNarrativeBridge : Node
    {
        // Tracks tags emitted during the encounter (forwarded to AetherWeave on battle end)
        public HashSet<string> RecordedEncounterTags { get; } = new();

        // Tracery-style grammar pools keyed by reaction tag ID
        private static readonly Dictionary<string, string[]> ReactionBarks = new()
        {
            ["reaction_tempest"] = new[]
            {
                "#spirit# crackles as #actor# detonates a blinding squall across #target#!",
                "Static arcs violently through the mist—#target#'s circuits overload!"
            },
            ["reaction_eclipse"] = new[]
            {
                "Silver frost and solar fire collide—an Eclipse tears through #target#'s defenses!",
                "Day and night collapse into a single point around #target#!"
            },
            ["reaction_singularity"] = new[]
            {
                "Void gravity swallows starlight, crushing #target# in a silent Singularity!",
                "Space folds inward around #target#, warping time itself!"
            },
            ["magic_aether_purify_undead"] = new[]
            {
                "Pure Lifestream light sears #target#'s hollow shell!",
                "Aether floods the necrotic vessel—#target# burns from within!"
            }
        };

        public void BindToEncounter(CtbEncounterPrototype encounter, Action<string>? onBarkGenerated = null)
        {
            encounter.OnNarrativeReactionTriggered += (reactionTagId, targetId) =>
            {
                RecordedEncounterTags.Add(reactionTagId);
                RecordedEncounterTags.Add($"{reactionTagId}:{targetId}");

                string bark = ExpandTraceryBark(reactionTagId, targetId);
                if (!string.IsNullOrEmpty(bark))
                {
                    onBarkGenerated?.Invoke(bark);
                }

                // Standardized StarLight action event (proof-of-life combat outcome).
                StarLight.Instance?.EmitAction(
                    reactionTagId,
                    nameof(CombatNarrativeBridge),
                    new Dictionary<string, string>
                    {
                        ["target_id"] = targetId ?? string.Empty,
                        ["bark"] = bark ?? string.Empty
                    });
            };
        }

        private static string ExpandTraceryBark(string tagId, string targetId)
        {
            if (!ReactionBarks.TryGetValue(tagId, out var templates) || templates.Length == 0)
                return string.Empty;

            string raw = templates[GD.RandRange(0, templates.Length - 1)];
            return raw
                .Replace("#spirit#", "Aether Wisp")
                .Replace("#actor#", "Kael")
                .Replace("#target#", targetId);
        }
    }
}
