using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CelestialHearts.Combat
{
    /// <summary>
    /// Encapsulates post-battle state: remaining party HP, emitted narrative tags, and encounter ID.
    /// </summary>
    public sealed class EncounterResult
    {
        [JsonPropertyName("encounter_id")]
        public string EncounterId { get; set; } = "";

        [JsonPropertyName("victory")]
        public bool Victory { get; set; }

        [JsonPropertyName("remaining_party_hp")]
        public Dictionary<string, int> RemainingPartyHp { get; set; } = new();

        [JsonPropertyName("emitted_tags")]
        public HashSet<string> EmittedNarrativeTags { get; set; } = new();

        [JsonPropertyName("broken_limb_count")]
        public int BrokenLimbCount { get; set; }

        [JsonPropertyName("reaction_triggers")]
        public int ReactionTriggers { get; set; }

        [JsonPropertyName("turn_count")]
        public int TurnCount { get; set; }
    }
}
