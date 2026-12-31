// systems/Ships/ShipAssembler.cs
using Godot;
using CelestialHearts2.Systems.Combat;
using CelestialHearts2.Systems.SpitefulCartography;

public static class ShipAssembler
{
    public static Node3D BuildHull(ShipConfig config, ZoneVisualContext? zoneCtx = null)
    {
        var root = new Node3D { Name = config.Callsign };
        var ctx = zoneCtx ?? ZoneVisualContext.FromSeed(config.Seed, config.ShipId);
        var palette = PixelPaletteForge.ForContext(ctx);

        Color hullBase = palette.Colors.Length > 0 ? palette.Colors[0] : new Color("#1C2E4A");
        Color accent = StarShipEvolutionDriver.ResolveFluxAccent(config.FluxTag);

        var hullMat = new StandardMaterial3D { AlbedoColor = hullBase, Metallic = 0.55f, Roughness = 0.35f };
        var glowMat = new StandardMaterial3D { AlbedoColor = accent, EmissionEnabled = true, Emission = accent, EmissionEnergyMultiplier = 1.6f };

        float s = config.HullScale;
        Mesh coreMesh = config.BaseShape == "capsule"
            ? new CapsuleMesh { Radius = 0.45f * s, Height = 1.8f * s }
            : new BoxMesh     { Size = new Vector3(0.9f, 0.65f, 1.6f) * s };

        root.AddChild(new MeshInstance3D { Mesh = coreMesh, MaterialOverride = hullMat, RotationDegrees = new Vector3(90, 0, 0) });

        // Hook for opting into the shared 8x8 object-space voxel shader (rydia_surface.gdshader).
        if (config.FidelityTier == VisualFidelityTier.Pixel16Bit || config.FidelityTier == VisualFidelityTier.Pixel8Bit)
        {
            var voxelMat = PainterAdeptRydia.CreateVoxelSurfaceMaterial(ctx, useObjectSpace: true, gridRes: 16.0f, cycleFps: 6.0f);
            foreach (Node child in root.GetChildren())
                if (child is GeometryInstance3D geo)
                    PainterAdeptRydia.ApplyVoxelSurface(geo, voxelMat, config.Seed);
        }

        if (config.EquippedParts.ContainsKey(ShipPartSlot.Wings))
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(2.4f, 0.14f, 0.7f) * s }, MaterialOverride = hullMat });
        if (config.EquippedParts.ContainsKey(ShipPartSlot.Prow))
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.55f, 0.4f, 0.6f) * s }, MaterialOverride = glowMat, Position = new Vector3(0, 0, -1.05f * s) });
        if (config.EquippedParts.ContainsKey(ShipPartSlot.Utility))
            root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.25f * s, BottomRadius = 0.25f * s, Height = 0.5f * s }, MaterialOverride = glowMat, Position = new Vector3(0, -0.55f * s, 0) });
        if (config.EquippedParts.ContainsKey(ShipPartSlot.Pylon))
        {
            foreach (float side in new[] { -1f, 1f })
                root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.12f, 0.18f, 1.1f) * s }, MaterialOverride = glowMat, Position = new Vector3(side * 1.15f * s, 0.4f * s, -0.2f * s) });
        }

        // Attach a reusable buster cannon seam to every assembled ship hull / StarShipAI girl.
        if (root.GetNodeOrNull<BusterEmitter>("BusterEmitter") == null)
        {
            root.AddChild(new BusterEmitter
            {
                Name = "BusterEmitter",
                MuzzleForwardOffset = 1.15f * s,
                MuzzleHeightOffset = 0.25f * s
            });
        }

        return root;
    }
}
