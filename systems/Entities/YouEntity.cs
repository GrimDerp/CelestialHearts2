using Godot;
using CelestialHearts2.Autoloads;
using CelestialHearts2.Systems.CharacterSheet;

namespace CelestialHearts2.Systems.Entities;

/// <summary>
/// "You" in the game: the AI/GM presence, represented as an entity just like the
/// player and any NPC. Kind is GM by default but the identity is data, so the same
/// node can stand in for a NetPlayer(seat, name) or a scripted NPC when the scene
/// needs it. Owns a small beacon visual, talks through the WorldBlackboard (so
/// what it says is saveable and deterministic), and grants story tags to the sheet
/// (the quest-giving hook).
/// </summary>
public partial class YouEntity : Node3D, ITargetable
{
    public GameEntity Identity { get; private set; }

    /// <summary>Fired after every line spoken, so UI can render a speech bubble.</summary>
    public System.Action<string> Spoke;

    /// <summary>
    /// Optional external line generator (e.g., TracerySimulator or DialogueFactory).
    /// Receives a topic key (like "landing", "interact", "aether_grant") and returns a resolved line.
    /// </summary>
    public System.Func<string, string> LineGenerator;

    private MeshInstance3D _beacon;
    private OmniLight3D _glow;

    public override void _Ready()
    {
        Identity = new GameEntity("gm", "Friday", EntityKind.Gm);

        // A small floating beacon: the GM is present in the world, not a voice in a sky.
        var box = new MeshInstance3D();
        box.Mesh = new BoxMesh { Size = new Vector3(0.4f, 1.2f, 0.4f) };
        box.MaterialOverride = CreateGlowMaterial();
        AddChild(box);
        _beacon = box;

        var glow = new OmniLight3D
        {
            LightColor = new Color(0.55f, 0.75f, 0.92f),
            LightEnergy = 3f,
            LightSize = 2f,
            ShadowEnabled = false,
        };
        AddChild(glow);
        _glow = glow;

        // Bob gently: a presence that is alive but not in a hurry.
        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(_beacon, "position:y", 0.35f, 1.2f).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(this, "rotation:y", Mathf.Tau, 8f).SetTrans(Tween.TransitionType.Linear);
        tween.SetLoops();
    }

    /// <summary>Initialize beacon height above terrain at (2f, -4f) with +1.8f clearance.</summary>
    public void InitializeBeaconHeight(float terrainY)
    {
        if (_beacon != null)
        {
            _beacon.Position = new Vector3(_beacon.Position.X, terrainY + 1.8f, _beacon.Position.Z);
            GD.Print($"[YouEntity] Beacon snapped to Y={terrainY + 1.8f:F1} above terrain");
        }
    }

    /// <summary>Stand in for a different kind of actor (net player, NPC) without a new node.</summary>
    public void Become(GameEntity identity)
    {
        Identity = identity;
        GD.Print($"[You] Presence now: {identity.DisplayName} ({identity.Kind})");
    }

    /// <summary>Diegetic mood read directly from GmBrain (Friday does not own routing state).</summary>
    public string CurrentMood => GmBrain.Instance?.Mood ?? "Calm";
    public float CurrentPatience => GmBrain.Instance?.Patience ?? 1.0f;
    public string LastLine => GmBrain.Instance?.LastLine ?? WorldBlackboard.Instance?.GetFlag("gm.last_line", "") ?? string.Empty;

    /// <summary>
    /// Resolve a topic via LineGenerator (e.g. TracerySimulator or DialogueFactory),
    /// falling back to <paramref name="fallbackLine"/> if no generator is bound or it returns empty.
    /// </summary>
    public void SayTopic(string topic, string fallbackLine)
    {
        string resolved = LineGenerator?.Invoke(topic);
        string line = string.IsNullOrEmpty(resolved) ? fallbackLine : resolved;
        if (GmBrain.Instance != null)
        {
            if (GmBrain.Instance.TrySpeak(topic, line, ignoreCooldown: topic == "gm_interact"))
            {
                GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("gm.spoke", line);
                Spoke?.Invoke(line);
            }
        }
        else
        {
            Say(line);
        }
    }

    /// <summary>
    /// Speak one line via GmBrain/WorldBlackboard's shared announcement channel.
    /// </summary>
    public void Say(string line)
    {
        if (GmBrain.Instance != null)
        {
            if (GmBrain.Instance.TrySpeak("gm.say", line, ignoreCooldown: true))
            {
                GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("gm.spoke", line);
                Spoke?.Invoke(line);
            }
            return;
        }

        WorldBlackboard.Instance?.Announce(line, Identity.DisplayName);
        GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("gm.spoke", line);
        Spoke?.Invoke(line);
    }

    /// <summary>Quest-giving hook: earn a story tag on the sheet, which may light abilities.</summary>
    public void GrantTag(string tag)
    {
        CharacterSheetManager.Instance.AddStoryTag(tag);
        GD.Print($"[GM] Granted story tag: {tag}");
    }

    /// <summary>Ask the world for a flag (what you've done so far) to branch on.</summary>
    public string Ask(string key, string fallback = "") => WorldBlackboard.Instance.GetFlag(key, fallback);

    // ---- ITargetable implementation

    Node3D ITargetable.WorldNode => this;

    bool ITargetable.IsFriendly => true;

    private static StandardMaterial3D CreateGlowMaterial()
    {
        return new StandardMaterial3D
        {
            AlbedoColor = new Color(0.1f, 0.2f, 0.35f),
            EmissionEnabled = true,
            Emission = new Color(0.55f, 0.75f, 0.92f),
            EmissionEnergyMultiplier = 2f,
        };
    }
}
