using Godot;
using CelestialHearts2.Systems.AetherWeave;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// GPU/shader material layer. Applies the triplanar biome shader to a mesh
/// and drives per-instance color uniforms from NarrativeTags.
/// </summary>
public static class PainterAdeptRydia
{
    private const string ShaderPath = "res://shaders/biome_triplanar.gdshader";

    private static Shader _biomeShader;

    private static Shader GetBiomeShader()
    {
        if (_biomeShader == null)
        {
            _biomeShader = GD.Load<Shader>(ShaderPath);
        }
        return _biomeShader;
    }

    /// <summary>
    /// Build a fresh triplanar ShaderMaterial for a chunk mesh.
    /// </summary>
    public static ShaderMaterial CreateBiomeMaterial()
    {
        var material = new ShaderMaterial();
        material.Shader = GetBiomeShader();
        return material;
    }

    /// <summary>
    /// Set the per-instance biome color on a mesh instance from its NarrativeTag.
    /// </summary>
    public static void ApplyBiomeColor(GeometryInstance3D geometry, NarrativeTag tag)
    {
        Color color = BiomeColorFor(tag);
        geometry.SetInstanceShaderParameter("biome_color", new Vector4(color.R, color.G, color.B, color.A));
    }

    /// <summary>
    /// Map a FluxAbilityName to its base biome color.
    /// </summary>
    public static Color BiomeColorFor(NarrativeTag tag)
    {
        if (tag == null || string.IsNullOrEmpty(tag.FluxAbilityName))
        {
            return new Color(0.45f, 0.55f, 0.65f);
        }

        return tag.FluxAbilityName switch
        {
            AetherWeaveRegistry.FluxAbilities.LunarFlux => new Color(0.35f, 0.5f, 0.75f),
            AetherWeaveRegistry.FluxAbilities.SolarFlux => new Color(0.85f, 0.65f, 0.3f),
            AetherWeaveRegistry.FluxAbilities.VoidFlux => new Color(0.4f, 0.25f, 0.55f),
            AetherWeaveRegistry.FluxAbilities.AstralFlux => new Color(0.6f, 0.4f, 0.8f),
            AetherWeaveRegistry.FluxAbilities.TerraNova => new Color(0.35f, 0.6f, 0.35f),
            _ => new Color(0.45f, 0.55f, 0.65f),
        };
    }
}
