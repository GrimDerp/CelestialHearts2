using Godot;
using CelestialHearts2.Systems.Tracery;

namespace CelestialHearts2.Systems.SpitefulCartography;

/// <summary>
/// Animated starfield skybox, rendered by the cartography system: an inverted sphere
/// whose stars are hashed in-shader (no texture to babysit), colored from the zone's
/// palette accent row, twinkling on TIME and drifting on a slow rotation.
/// </summary>
public partial class StarfieldSkybox : MeshInstance3D
{
    private const string ShaderPath = "res://shaders/starfield.gdshader";

    [Export] public float Radius { get; set; } = 300f;
    [Export] public float DriftDegreesPerSecond { get; set; } = 0.25f;

    private static Shader _shader;
    private ShaderMaterial _material;
    private double _time;

    public static StarfieldSkybox Create(int worldSeed, string zoneId)
    {
        var skybox = new StarfieldSkybox { Name = "StarfieldSkybox" };
        var sphere = new SphereMesh
        {
            Radius = skybox.Radius,
            Height = skybox.Radius * 2f,
            RadialSegments = 32,
            Rings = 16,
        };
        skybox.Mesh = sphere;

        if (_shader == null)
            _shader = GD.Load<Shader>(ShaderPath);

        // Emission-only shader: no lighting terms, so the dome renders unshaded.
        var material = new ShaderMaterial();
        material.Shader = _shader;

        // Stars wear the zone's accent row: same palette that paints the ground, so
        // the sky and the cradle agree about what color this world is.
        var palette = PixelPaletteForge.ForZone(worldSeed, zoneId);
        material.SetShaderParameter("palette_tex", palette.Texture);
		material.SetShaderParameter("seed_offset", (float)(worldSeed % 1000));
		
        skybox.MaterialOverride = material;
        skybox._material = material;
        return skybox;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _material?.SetShaderParameter("time", (float)_time);
        Rotation = new Vector3(0, Mathf.DegToRad(DriftDegreesPerSecond) * (float)_time, 0);

        // Snap skybox to the active viewport camera so it stays overhead during gameplay
        var viewport = GetViewport();
        if (viewport != null && viewport.GetCamera3D() is Camera3D cam)
        {
            GlobalPosition = cam.GlobalPosition;
        }
    }
}
