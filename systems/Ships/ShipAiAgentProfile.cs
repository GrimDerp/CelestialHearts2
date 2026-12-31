using System;
using CelestialHearts2.Systems.SpitefulCartography;
using Godot;

namespace CelestialHearts2.ShipAi;

/// <summary>
/// Lightweight persona context record used by GmBrain's round-robin StarShipAI scheduler.
/// Resolved deterministically from a ship codename and world seed (zero extra autoloads/threads).
/// </summary>
public sealed record ShipAiAgentProfile(
    string Codename,
    string KeyPrefix,
    string FluxTag,
    Color AccentColor,
    float GoalWeightBanter,
    float GoalWeightSurvey,
    float GoalWeightEscalate,
    float GoalWeightBuff,
    string TraceryGrammarKey)
{
    public static ShipAiAgentProfile FromDefinition(ShipAiDefinition def, int worldSeed = 1337)
    {
        if (def == null)
            return FromCodename("KEEL-0", worldSeed);

        var baseProfile = FromCodename(def.Codename, worldSeed);
        string role = (def.RoleArchetype ?? string.Empty).ToLowerInvariant();
        float surveyBoost = role.Contains("scout") || role.Contains("survey") || role.Contains("nav") ? 0.25f : 0f;
        float escalateBoost = role.Contains("striker") || role.Contains("escort") || role.Contains("void") ? 0.25f : 0f;
        float buffBoost = role.Contains("support") || role.Contains("medic") || role.Contains("engineer") ? 0.25f : 0f;
        string grammar = !string.IsNullOrWhiteSpace(def.DialogueBankId)
            ? def.DialogueBankId
            : baseProfile.TraceryGrammarKey;

        return baseProfile with
        {
            GoalWeightSurvey = Mathf.Clamp(baseProfile.GoalWeightSurvey + surveyBoost, 0f, 1f),
            GoalWeightEscalate = Mathf.Clamp(baseProfile.GoalWeightEscalate + escalateBoost, 0f, 1f),
            GoalWeightBuff = Mathf.Clamp(baseProfile.GoalWeightBuff + buffBoost, 0f, 1f),
            TraceryGrammarKey = grammar
        };
    }

    public static ShipAiAgentProfile FromCodename(string codename, int worldSeed = 1337)
    {
        string safe = string.IsNullOrWhiteSpace(codename) ? "KEEL-0" : codename.Trim();
        string upper = safe.ToUpperInvariant();

        string flux = upper.Contains("VOID") ? "VoidFlux"
            : upper.Contains("SOL") ? "SolarFlux"
            : upper.Contains("ASTR") ? "AstralFlux"
            : upper.Contains("TERRA") ? "TerraNova"
            : upper.Contains("FRIDAY") ? "SolarFlux"
            : "LunarFlux";

        Color accent = StarShipEvolutionDriver.ResolveFluxAccent(flux);
        ulong hash = CartographerMath.CombineSeed64((ulong)(uint)worldSeed, $"ship_persona:{safe}");

        // Deterministic slight weight variation per hull/persona.
        float jitter = ((hash & 0xFFUL) / 255f) * 0.25f;
        return new ShipAiAgentProfile(
            Codename: safe,
            KeyPrefix: $"ship:{safe.ToLowerInvariant()}",
            FluxTag: flux,
            AccentColor: accent,
            GoalWeightBanter: 0.65f + jitter,
            GoalWeightSurvey: upper.Contains("CAP") || upper.Contains("CUBE") ? 0.72f : 0.48f,
            GoalWeightEscalate: upper.Contains("VOID") ? 0.78f : 0.42f,
            GoalWeightBuff: upper.Contains("TERRA") || upper.Contains("SOL") ? 0.68f : 0.45f,
            TraceryGrammarKey: $"ship_ai:{flux.ToLowerInvariant()}");
    }
}
