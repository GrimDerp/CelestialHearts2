using System.Collections.Generic;
using CelestialHearts2.Systems.AetherWeave;

namespace CelestialHearts.Combat
{
    /// <summary>
    /// Payload passed from EncounterTriggerBridge into CtbEncounterPrototype.StartEncounter.
    /// </summary>
    public sealed class EncounterRequest
    {
        public string EncounterId { get; set; } = string.Empty;
        public bool IsAmbush { get; set; }
        public List<CtbEncounterPrototype.Combatant> Party { get; set; } = new();
        public List<SkillData> PartySkills { get; set; } = new();
        public List<CtbEncounterPrototype.EnemyData> Enemies { get; set; } = new();
        public HashSet<string> WorldFlags { get; set; } = new();
    }
}
