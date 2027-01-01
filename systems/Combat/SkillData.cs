using System.Text.Json.Serialization;
using CelestialHearts.Combat;

namespace CelestialHearts2.Systems.AetherWeave
{
    public class SkillData
    {
        [JsonPropertyName("skill_id")]
        public string SkillId { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("base_power")]
        public float BasePower { get; set; } = 28f;

        [JsonPropertyName("pole")]
        public CelestialHearts.Combat.CosmicPole Pole { get; set; } = CelestialHearts.Combat.CosmicPole.None;

        [JsonPropertyName("element")]
        public CelestialHearts.Combat.TerrestrialElement Element { get; set; } = CelestialHearts.Combat.TerrestrialElement.None;

        [JsonPropertyName("is_healing")]
        public bool IsHealing { get; set; } = false;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("mp_cost")]
        public int MpCost { get; set; } = 0;

        [JsonPropertyName("target_shape")]
        public string TargetShape { get; set; } = "single";

        [JsonPropertyName("range_m")]
        public float RangeMeters { get; set; } = 4.0f;

        [JsonPropertyName("aoe_angle_deg")]
        public float AoeAngleDeg { get; set; } = 45.0f;

        // Automatically stays in sync with Pole, Element, and IsHealing—
        // and still allows direct JSON deserialization if "signature" is provided.
        private MagicSignature? _explicitSignature;

        [JsonPropertyName("signature")]
        public MagicSignature Signature
        {
            get => _explicitSignature ?? new MagicSignature(Pole, Element, IsHealing);
            set
            {
                _explicitSignature = value;
                Pole = value.Cosmic;
                Element = value.Element;
                IsHealing = value.IsHealingIntent;
            }
        }

        public SkillData() { }

        public SkillData(
            string skillId,
            string name,
            float basePower,
            CelestialHearts.Combat.CosmicPole pole = CelestialHearts.Combat.CosmicPole.None,
            CelestialHearts.Combat.TerrestrialElement element = CelestialHearts.Combat.TerrestrialElement.None,
            bool isHealing = false,
            string description = "",
            int mpCost = 0,
            string targetShape = "single",
            float rangeMeters = 4.0f,
            float aoeAngleDeg = 45.0f)
        {
            SkillId = skillId;
            Name = name;
            BasePower = basePower;
            Pole = pole;
            Element = element;
            IsHealing = isHealing;
            Description = description;
            MpCost = mpCost;
            TargetShape = targetShape;
            RangeMeters = rangeMeters;
            AoeAngleDeg = aoeAngleDeg;
        }
    }
}
