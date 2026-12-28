using System;
using Godot;

namespace CelestialHearts2.Systems.CreativeSeed;

/// <summary>
/// Animates drawing a FrioFusionSeed bind rune stroke-by-stroke on any Control/UI surface
/// (great for EvolutionShowcase.tscn, TerminalUi, or loading/boot overlays).
/// Follows traditional order: 1. Gebo (X) -> 2. Kenaz (<) -> 3. Ingwaz (diamond).
/// </summary>
public partial class FrioFusionGlyphView : Control
{
    [Export] public float SecondsPerStroke { get; set; } = 0.28f;
    [Export] public float StrokeWidth { get; set; } = 4.0f;
    [Export] public float GlyphPaddingRatio { get; set; } = 0.14f;
    [Export] public bool AutoPlayOnBind { get; set; } = true;

    [Export] public Color GeboColor   { get; set; } = new("#4FD1E8"); // Electric Cyan (container)
    [Export] public Color KenazColor  { get; set; } = new("#F5B971"); // Lantern Amber (spark)
    [Export] public Color IngwazColor { get; set; } = new("#F09CA5"); // Sparkler Rose (sealed vessel)

    public event Action<FrioFusionSeed>? RuneInscribed;

    private FrioFusionSeed? _seed;
    private (Vector2 From, Vector2 To, string Layer)[] _lines = Array.Empty<(Vector2, Vector2, string)>();
    private float _elapsed;
    private bool _playing;
    private bool _finishedFired;

    public override void _Ready()
    {
        // Demo preview if launched standalone with no external BindSeed() call
        if (_seed == null)
            BindSeed(FrioFusionSeed.Inscribe(1337, "KEEL-0"));
    }

    public void BindSeed(FrioFusionSeed seed, bool instant = false)
    {
        _seed = seed;
        _lines = seed.GetRuneGlyphLines();
        _finishedFired = false;

        if (instant)
        {
            _elapsed = _lines.Length * SecondsPerStroke;
            _playing = false;
            _finishedFired = true;
        }
        else
        {
            _elapsed = 0f;
            _playing = AutoPlayOnBind;
        }

        QueueRedraw();
    }

    public void Replay()
    {
        if (_lines.Length == 0) return;
        _elapsed = 0f;
        _playing = true;
        _finishedFired = false;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!_playing || _lines.Length == 0) return;

        _elapsed += (float)delta; // Rate-independent for 24fps paint cadence
        float total = _lines.Length * SecondsPerStroke;

        if (_elapsed >= total)
        {
            _elapsed = total;
            _playing = false;
            if (!_finishedFired && _seed != null)
            {
                _finishedFired = true;
                RuneInscribed?.Invoke(_seed);
            }
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_lines.Length == 0) return;

        Vector2 center = Size * 0.5f;
        float radius = Mathf.Min(Size.X, Size.Y) * 0.5f * (1f - GlyphPaddingRatio);

        float strokeCursor = _elapsed / Mathf.Max(SecondsPerStroke, 0.01f);

        for (int i = 0; i < _lines.Length; i++)
        {
            float t = Mathf.Clamp(strokeCursor - i, 0f, 1f);
            if (t <= 0f) break;

            var (from, to, layer) = _lines[i];
            Vector2 p0 = center + from * radius;
            Vector2 p1 = center + to * radius;
            Vector2 tip = p0.Lerp(p1, t);

            Color col = ResolveLayerColor(layer);
            // Soft outer glow pass + crisp bright core
            DrawLine(p0, tip, new Color(col, 0.28f), StrokeWidth * 2.6f, antialiased: true);
            DrawLine(p0, tip, col, StrokeWidth, antialiased: true);

            // Live spark dot on the currently inscribing stroke
            if (t < 1f)
            {
                DrawCircle(tip, StrokeWidth * 1.4f, new Color(col, 0.55f));
                DrawCircle(tip, StrokeWidth * 0.65f, Colors.White);
            }
        }
    }

    private Color ResolveLayerColor(string layer) => layer switch
    {
        "gebo"   => GeboColor,
        "kenaz"  => KenazColor,
        "ingwaz" => IngwazColor,
        _        => Colors.White
    };
}
