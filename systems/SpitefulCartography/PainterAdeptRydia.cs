using Godot;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// GPU/shader material layer. Applies the triplanar biome shader to a chunk mesh
/// and drives per-instance palette parameters from the zone seed.
/// </summary>
public static class PainterAdeptRydia
{
    private const string ShaderPath = "res://shaders/biome_triplanar.gdshader";

    private static Shader _biomeShader;

    private static Shader GetBiomeShader()
    {
        // Loaded once and kept: shaders are expensive, Rydia is not.
        if (_biomeShader == null)
        {
            _biomeShader = GD.Load<Shader>(ShaderPath);
        }
        return _biomeShader;
    }

    /// <summary>
    /// Build a fresh triplanar ShaderMaterial for a chunk mesh, bound to the zone's palette.
    /// </summary>
    public static ShaderMaterial CreateBiomeMaterial(int seed)
    {
        var material = new ShaderMaterial();
        material.Shader = GetBiomeShader();
        // The 4x4 image IS the palette; nearest filtering keeps the pixels honest.
        var palette = PixelPaletteForge.ForSeed(seed);
        material.SetShaderParameter("palette_tex", palette.Texture);
        return material;
    }

    /// <summary>
    /// Set the per-instance palette column shift on a mesh instance.
    /// Same table, different starting column — variety without a second texture upload.
    /// </summary>
    public static void ApplyBiomeColor(GeometryInstance3D geometry, int seed)
    {
        float shift = (float)(seed % 4);
        geometry.SetInstanceShaderParameter("palette_shift", shift);
    }
}
