namespace CelestialHearts2.Systems.AetherWeave;

/// <summary>
/// Represents a skill signature combining cosmic pole and terrestrial element.
/// </summary>
public record Signature(
    CosmicPole Pole,
    TerrestrialElement Element,
    bool isHealing = false
);
