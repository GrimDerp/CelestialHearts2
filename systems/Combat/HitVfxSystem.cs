using Godot;
using System.Collections.Generic;

namespace CelestialHearts2.Systems.Combat;

public enum HitPopupKind
{
    Normal,
    Crit,
    Break,
    Mining,
    Heal,
    Miss
}

/// <summary>
/// Pooled 3D floating damage numbers + arcade pixel-chunk hit sparks &amp; impact flashes.
/// Shared across CTB combat, overworld buster hits, terrain mining, and destructible monoliths.
/// Zero per-hit node allocations; safe no-op when headless or outside the scene tree.
/// </summary>
public partial class HitVfxSystem : Node3D
{
    private sealed class PopupEntry
    {
        public Label3D Label;
        public Vector3 Velocity;
        public float Age;
        public float Duration;
        public float BaseScale;
        public Color BaseColor;
        public bool Active;
    }

    private sealed class SparkEntry
    {
        public MeshInstance3D Mesh;
        public StandardMaterial3D Material;
        public Vector3 Velocity;
        public Vector3 Spin;
        public float Age;
        public float Duration;
        public float BaseScale;
        public bool Active;
    }

    private sealed class FlashEntry
    {
        public MeshInstance3D Mesh;
        public StandardMaterial3D Material;
        public float Age;
        public float Duration;
        public float TargetScale;
        public bool Active;
    }

    public static HitVfxSystem Instance { get; private set; }

    [Export] public int PopupPoolSize { get; set; } = 24;
    [Export] public int SparkPoolSize { get; set; } = 48;
    [Export] public int FlashPoolSize { get; set; } = 12;

    private readonly List<PopupEntry> _popups = new();
    private readonly List<SparkEntry> _sparks = new();
    private readonly List<FlashEntry> _flashes = new();
    private readonly RandomNumberGenerator _rng = new();

    private BoxMesh _sharedSparkMesh;
    private SphereMesh _sharedFlashMesh;

    public override void _Ready()
    {
        Instance = this;
        _rng.Randomize();

        _sharedSparkMesh = new BoxMesh { Size = new Vector3(0.16f, 0.16f, 0.16f) };
        _sharedFlashMesh = new SphereMesh { Radius = 0.25f, Height = 0.5f, RadialSegments = 8, Rings = 6 };

        for (int i = 0; i < PopupPoolSize; i++)
        {
            var lbl = new Label3D
            {
                Visible = false,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Shaded = false,
                OutlineSize = 6,
                FontSize = 36,
                PixelSize = 0.012f
            };
            AddChild(lbl);
            _popups.Add(new PopupEntry { Label = lbl });
        }

        for (int i = 0; i < SparkPoolSize; i++)
        {
            var mat = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                EmissionEnabled = true,
                EmissionEnergyMultiplier = 2.4f
            };
            var mi = new MeshInstance3D
            {
                Visible = false,
                Mesh = _sharedSparkMesh,
                MaterialOverride = mat
            };
            AddChild(mi);
            _sparks.Add(new SparkEntry { Mesh = mi, Material = mat });
        }

        for (int i = 0; i < FlashPoolSize; i++)
        {
            var mat = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                EmissionEnabled = true,
                EmissionEnergyMultiplier = 2.8f
            };
            var mi = new MeshInstance3D
            {
                Visible = false,
                Mesh = _sharedFlashMesh,
                MaterialOverride = mat
            };
            AddChild(mi);
            _flashes.Add(new FlashEntry { Mesh = mi, Material = mat });
        }
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        for (int i = 0; i < _popups.Count; i++)
        {
            var p = _popups[i];
            if (!p.Active) continue;

            p.Age += dt;
            if (p.Age >= p.Duration)
            {
                p.Active = false;
                p.Label.Visible = false;
                continue;
            }

            float t = p.Age / p.Duration;
            p.Label.GlobalPosition += p.Velocity * dt;
            p.Velocity = p.Velocity.Lerp(new Vector3(0f, 0.35f, 0f), Mathf.Clamp(dt * 4.0f, 0f, 1f));

            float punch = t < 0.18f
                ? Mathf.Lerp(1.35f, 1.0f, t / 0.18f)
                : 1.0f;
            p.Label.Scale = Vector3.One * (p.BaseScale * punch);

            float alpha = t < 0.45f ? 1.0f : Mathf.Clamp(1.0f - (t - 0.45f) / 0.55f, 0f, 1f);
            p.Label.Modulate = new Color(p.BaseColor.R, p.BaseColor.G, p.BaseColor.B, alpha);
            p.Label.OutlineModulate = new Color(0f, 0f, 0f, alpha);
        }

        for (int i = 0; i < _sparks.Count; i++)
        {
            var s = _sparks[i];
            if (!s.Active) continue;

            s.Age += dt;
            if (s.Age >= s.Duration)
            {
                s.Active = false;
                s.Mesh.Visible = false;
                continue;
            }

            float t = s.Age / s.Duration;
            s.Velocity.Y -= 12.0f * dt;
            s.Mesh.GlobalPosition += s.Velocity * dt;
            s.Mesh.Rotation += s.Spin * dt;
            s.Mesh.Scale = Vector3.One * Mathf.Max(0.01f, s.BaseScale * (1.0f - t));
        }

        for (int i = 0; i < _flashes.Count; i++)
        {
            var f = _flashes[i];
            if (!f.Active) continue;

            f.Age += dt;
            if (f.Age >= f.Duration)
            {
                f.Active = false;
                f.Mesh.Visible = false;
                continue;
            }

            float t = f.Age / f.Duration;
            f.Mesh.Scale = Vector3.One * Mathf.Lerp(0.35f, f.TargetScale, 1.0f - Mathf.Pow(1.0f - t, 2f));
            var c = f.Material.AlbedoColor;
            f.Material.AlbedoColor = new Color(c.R, c.G, c.B, 0.72f * (1.0f - t));
        }
    }

    public void SpawnNumber(Vector3 worldPos, string text, HitPopupKind kind = HitPopupKind.Normal)
    {
        if (!IsInsideTree() || _popups.Count == 0)
            return;

        PopupEntry slot = null;
        PopupEntry oldest = _popups[0];
        for (int i = 0; i < _popups.Count; i++)
        {
            if (!_popups[i].Active) { slot = _popups[i]; break; }
            if (_popups[i].Age > oldest.Age) oldest = _popups[i];
        }
        slot ??= oldest;

        Color col = kind switch
        {
            HitPopupKind.Crit => new Color("#FFBE3B"),
            HitPopupKind.Break => new Color("#38F2FF"),
            HitPopupKind.Mining => new Color("#F5C518"),
            HitPopupKind.Heal => new Color("#39FF14"),
            HitPopupKind.Miss => new Color("#99AACC"),
            _ => Colors.White
        };

        float baseScale = (kind == HitPopupKind.Crit || kind == HitPopupKind.Break) ? 1.38f : 1.0f;
        slot.Active = true;
        slot.Age = 0f;
        slot.Duration = 0.75f;
        slot.BaseScale = baseScale;
        slot.BaseColor = col;
        slot.Velocity = new Vector3(_rng.RandfRange(-0.9f, 0.9f), 3.1f, _rng.RandfRange(-0.9f, 0.9f));
        slot.Label.Text = text ?? string.Empty;
        slot.Label.Modulate = col;
        slot.Label.OutlineModulate = Colors.Black;
        slot.Label.Scale = Vector3.One * (baseScale * 1.35f);
        slot.Label.GlobalPosition = worldPos + new Vector3(_rng.RandfRange(-0.25f, 0.25f), 0.7f, _rng.RandfRange(-0.25f, 0.25f));
        slot.Label.Visible = true;
    }

    public void SpawnHitSparks(Vector3 worldPos, Vector3 normal, Color color, int count = 6, bool heavy = false)
    {
        if (!IsInsideTree())
            return;

        Vector3 dirBase = normal.LengthSquared() > 0.0001f ? normal.Normalized() : Vector3.Up;
        int n = Mathf.Clamp(count, 1, 14);
        for (int sIdx = 0; sIdx < n; sIdx++)
        {
            if (_sparks.Count == 0) break;
            SparkEntry slot = null;
            SparkEntry oldest = _sparks[0];
            for (int i = 0; i < _sparks.Count; i++)
            {
                if (!_sparks[i].Active) { slot = _sparks[i]; break; }
                if (_sparks[i].Age > oldest.Age) oldest = _sparks[i];
            }
            slot ??= oldest;

            Vector3 dir = (dirBase + new Vector3(_rng.RandfRange(-0.95f, 0.95f), _rng.RandfRange(0.15f, 1.15f), _rng.RandfRange(-0.95f, 0.95f))).Normalized();
            float speed = heavy ? _rng.RandfRange(5.5f, 10.5f) : _rng.RandfRange(3.2f, 6.8f);
            slot.Active = true;
            slot.Age = 0f;
            slot.Duration = heavy ? _rng.RandfRange(0.35f, 0.45f) : _rng.RandfRange(0.28f, 0.36f);
            slot.BaseScale = heavy ? _rng.RandfRange(1.25f, 1.9f) : _rng.RandfRange(0.7f, 1.15f);
            slot.Velocity = dir * speed;
            slot.Spin = new Vector3(_rng.RandfRange(-12f, 12f), _rng.RandfRange(-12f, 12f), _rng.RandfRange(-12f, 12f));
            slot.Material.AlbedoColor = color;
            slot.Material.Emission = color;
            slot.Mesh.GlobalPosition = worldPos + dirBase * 0.12f;
            slot.Mesh.Scale = Vector3.One * slot.BaseScale;
            slot.Mesh.Visible = true;
        }

        if (_flashes.Count > 0)
        {
            FlashEntry fSlot = null;
            for (int i = 0; i < _flashes.Count; i++)
            {
                if (!_flashes[i].Active) { fSlot = _flashes[i]; break; }
            }
            fSlot ??= _flashes[0];
            fSlot.Active = true;
            fSlot.Age = 0f;
            fSlot.Duration = heavy ? 0.24f : 0.16f;
            fSlot.TargetScale = heavy ? 2.6f : 1.35f;
            fSlot.Material.AlbedoColor = new Color(color.R, color.G, color.B, 0.72f);
            fSlot.Material.Emission = color;
            fSlot.Mesh.GlobalPosition = worldPos;
            fSlot.Mesh.Scale = Vector3.One * 0.35f;
            fSlot.Mesh.Visible = true;
        }
    }
}
