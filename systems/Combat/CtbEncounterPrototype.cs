using Godot;
using CelestialHearts2.Ui.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using CelestialHearts2.Systems.AetherWeave;
using CelestialHearts2.Systems.Audio;
using CelestialHearts2.Systems.MarchingHex;
using CelestialHearts2.Systems.SpitefulCartography;

namespace CelestialHearts.Combat
{
    public partial class CtbEncounterPrototype : Node3D
    {
        // ==========================================
        // 1. JSON DATA MODELS & WORLD FLAGS
        // ==========================================
        private const string SampleEncounterJson = @"
        {
            ""encounter_id"": ""sentinel_ambush_01"",
            ""enemies"": [
                {
                    ""id"": ""iron_sentinel"",
                    ""name"": ""Aegis Sentinel"",
                    ""speed"": 14,
                    ""hp"": 120,
                    ""active_tags"": [ ""ARMORED"", ""LIGHTNING_CONDUCTIVE"" ],
                    ""zones"": [
                        {
                            ""zone_id"": ""core_chassis"",
                            ""label"": ""CORE CHASSIS"",
                            ""mesh_type"": ""cube"",
                            ""offset"": [0, 1.4, 0],
                            ""scale"": [1.4, 1.8, 0.9],
                            ""color_rgb"": [110, 120, 135],
                            ""base_hit"": 85,
                            ""dmg_mult"": 1.0,
                            ""zone_tags"": [ ""HEAVY_PLATE"" ],
                            ""on_break_tag"": ""CHASSIS_CRACKED"",
                            ""spirit_hint"": ""Heavy plating. Reliable hit rate.""
                        },
                        {
                            ""zone_id"": ""optic_head"",
                            ""label"": ""OPTIC SENSOR"",
                            ""mesh_type"": ""sphere"",
                            ""offset"": [0, 2.7, 0],
                            ""scale"": [0.7, 0.7, 0.7],
                            ""color_rgb"": [255, 60, 60],
                            ""base_hit"": 45,
                            ""dmg_mult"": 2.2,
                            ""zone_tags"": [ ""WEAKPOINT"" ],
                            ""on_break_tag"": ""BLINDED"",
                            ""spirit_hint"": ""High crit! Delays enemy CTB turn on hit.""
                        },
                        {
                            ""zone_id"": ""arc_blade"",
                            ""label"": ""ARC CLEAVER"",
                            ""mesh_type"": ""cube"",
                            ""offset"": [-1.1, 1.5, 0.3],
                            ""scale"": [0.4, 1.6, 0.4],
                            ""color_rgb"": [70, 190, 255],
                            ""base_hit"": 60,
                            ""dmg_mult"": 0.9,
                            ""zone_tags"": [ ""LIGHTNING_CONDUCTIVE"" ],
                            ""on_break_tag"": ""DISARMED"",
                            ""spirit_hint"": ""Conductive blade. Sever to disable heavy skills.""
                        }
                    ]
                }
            ]
        }";

        private readonly HashSet<string> _worldFlags = new()
        {
            "HAS_SPIRIT_LENS",
            "STUDIED_CONSTRUCTS"
        };

        public class EncounterData
        {
            [JsonPropertyName("encounter_id")] public string EncounterId { get; set; } = "";
            [JsonPropertyName("enemies")] public List<EnemyData> Enemies { get; set; } = new();
        }

        public class EnemyData
        {
            [JsonPropertyName("id")] public string Id { get; set; } = "";
            [JsonPropertyName("name")] public string Name { get; set; } = "";
            [JsonPropertyName("speed")] public int Speed { get; set; }
            [JsonPropertyName("hp")] public int Hp { get; set; }
            [JsonPropertyName("active_tags")] public List<string> ActiveTags { get; set; } = new();
            [JsonPropertyName("zones")] public List<ZoneData> Zones { get; set; } = new();
        }

        public class ZoneData
        {
            [JsonPropertyName("zone_id")] public string ZoneId { get; set; } = "";
            [JsonPropertyName("label")] public string Label { get; set; } = "";
            [JsonPropertyName("mesh_type")] public string MeshType { get; set; } = "cube";
            [JsonPropertyName("offset")] public float[] Offset { get; set; } = new float[3];
            [JsonPropertyName("scale")] public float[] Scale { get; set; } = new float[3];
            [JsonPropertyName("color_rgb")] public int[] ColorRgb { get; set; } = new[] { 200, 200, 200 };
            [JsonPropertyName("base_hit")] public int BaseHit { get; set; }
            [JsonPropertyName("dmg_mult")] public float DmgMult { get; set; }
            [JsonPropertyName("zone_tags")] public List<string> ZoneTags { get; set; } = new();
            [JsonPropertyName("on_break_tag")] public string OnBreakTag { get; set; } = "";
            [JsonPropertyName("spirit_hint")] public string SpiritHint { get; set; } = "";
			[JsonPropertyName("zone_hp")] public int ZoneHp { get; set; } = 45;
        }

        // ==========================================
        // 2. CTB COMBATANT & ZONE RUNTIME CLASSES
        // ==========================================
        public class ActiveZone
        {
            public ZoneData Data { get; set; } = null!;
            public MeshInstance3D Node { get; set; } = null!;
            public StandardMaterial3D? Material { get; set; }
            public ShaderMaterial? RydiaMaterial { get; set; }
            public Color BaseColor { get; set; }
            public Combatant Owner { get; set; } = null!;
			// New Magic & Break State
			public int CurrentZoneHp { get; set; }
			public bool IsBroken { get; set; }
			public MagicSignature PrimedMagic { get; set; }
        }

        public class Combatant
        {
            public string Id { get; }
            public string Name { get; }
            public string Team { get; } // "party" or "enemy"
            public int Speed { get; }
            public int Hp { get; set; }
            public int MaxHp { get; }
            public HashSet<string> Tags { get; }
            public float Av { get; set; } // Action Value (lower acts sooner)
            public Node3D? RootEntity { get; set; }
            public List<ActiveZone> Zones { get; } = new();

            public Combatant(string id, string name, string team, int speed, int hp, IEnumerable<string>? tags = null)
            {
                Id = id;
                Name = name;
                Team = team;
                Speed = Mathf.Max(1, speed);
                Hp = hp;
                MaxHp = hp;
                Tags = tags != null ? new HashSet<string>(tags) : new HashSet<string>();
                Av = 100.0f / Speed;
            }

            public void ResetTurn(float delayMult = 1.0f)
            {
                Av = (100.0f / Speed) * delayMult;
            }
        }

        private class SimEntry
        {
            public Combatant Actor { get; set; } = null!;
            public float Av { get; set; }
        }

        private static List<Combatant> PredictTurnOrder(IEnumerable<Combatant> combatants, int steps = 6)
        {
            var sim = combatants
                .Where(c => c.Hp > 0)
                .Select(c => new SimEntry { Actor = c, Av = c.Av })
                .ToList();

            var timeline = new List<Combatant>();
            if (sim.Count == 0) return timeline;

            for (int i = 0; i < steps; i++)
            {
                sim.Sort((a, b) => a.Av.CompareTo(b.Av));
                var nxt = sim[0];
                float dt = nxt.Av;

                foreach (var item in sim)
                {
                    item.Av -= dt;
                }

                timeline.Add(nxt.Actor);
                nxt.Av = 100.0f / nxt.Actor.Speed;
            }

            return timeline;
        }

        // ==========================================
        // 3. SCENE NODES, CAMERA & HUD REFERENCES
        // ==========================================
        private Camera3D _camera = null!;
        private Node3D _worldRoot = null!;
        private Node3D _battleRoot = null!;
        private MeshInstance3D _heroSprite = null!;
        private MeshInstance3D _targetReticle = null!;

        private CanvasLayer _overworldUi = null!;
        private CanvasLayer _battleUi = null!;
        private Label _ctbListText = null!;
        private Label _zoneTitle = null!;
        private Label _hitReadout = null!;
        private Label _tagReadout = null!;
        private Label _spiritAdvice = null!;
        private Label _statusBanner = null!;

        private Vector3 _savedCamPos = new(0, 11, 18); // Godot +Z points toward viewer
        private float _shakeTimer = 0f;
        private float _shakeMagnitude = 0f;

        // Encounter state
        private readonly List<Combatant> _combatants = new();
        private readonly List<Node3D> _spawnedEntities = new();
        private int _zoneIndex = 0;
        private bool _spiritLock = false;
        private bool _playerTurnActive = false;
        private int _turnSequenceId = 0;
        private int _battleTurnCount = 0;
        private int _battleReactionsTriggered = 0;
        private int _consecutiveEnemyTurns = 0;

        // ==========================================
        // 4. INITIALIZATION & PROCEDURAL SCENE SETUP
        // ==========================================
        public bool EmbeddedInOverworld { get; set; }

        public override void _Ready()
        {
            SetupLightingAndCamera();
            SetupOverworld();
            SetupBattleArena();
            SetupHud();

            if (EmbeddedInOverworld)
            {
                Visible = false;
                if (_overworldUi != null) _overworldUi.Visible = false;
                if (_battleUi != null) _battleUi.Visible = false;
                if (_camera != null) _camera.Current = false;
            }
        }

        private void SetupLightingAndCamera()
        {
            var light = new DirectionalLight3D
            {
                RotationDegrees = new Vector3(-45, 35, 0),
                ShadowEnabled = true
            };
            AddChild(light);

            var env = new WorldEnvironment
            {
                Environment = new Godot.Environment
                {
                    BackgroundMode = Godot.Environment.BGMode.Color,
                    BackgroundColor = new Color(0.08f, 0.1f, 0.14f),
                    AmbientLightSource = Godot.Environment.AmbientSource.Color,
                    AmbientLightColor = new Color(0.45f, 0.48f, 0.55f)
                }
            };
            AddChild(env);

            _camera = new Camera3D
{
Fov = 30f,
Position = _savedCamPos
};
AddChild(_camera);
}
private void SetupOverworld()
{
_worldRoot = new Node3D { Name = "OverworldRoot" };
AddChild(_worldRoot);
var ground = new MeshInstance3D
{
Mesh = new PlaneMesh { Size = new Vector2(20, 20) },
MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.52f, 0.25f) }
};
_worldRoot.AddChild(ground);
_heroSprite = new MeshInstance3D
{
Mesh = new QuadMesh { Size = new Vector2(1.0f, 1.5f) },
Position = new Vector3(0, 0.75f, 0),
MaterialOverride = new StandardMaterial3D
{
AlbedoColor = Colors.Azure,
ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
}
};
_worldRoot.AddChild(_heroSprite);
_camera.LookAt(_heroSprite.GlobalPosition, Vector3.Up);
GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("combat.state_changed", new CombatTensionEvent(false, 0.0f, false));
}
private MarchingHexField? _battleHexField;
private bool _hidPrimaryTerrain;
private BattleHudController _battleHud;
private Control _legacyCtbPanel;
private Control _legacyScanPanel;

/// <summary>Optional callback wired by Game.cs to safely hide/restore SpitefulCartographer during battle.</summary>
public Action<bool>? SetPrimaryTerrainVisible { get; set; }

private void SetupBattleArena()
{
_battleRoot = new Node3D { Name = "BattleRoot", Visible = false };
AddChild(_battleRoot);

// Battle-scoped marching-hex arena (CW front-facing winding, +Y normals, sleek thin tactical tiles).
var arenaMat = new StandardMaterial3D
{
    AlbedoColor = new Color("#121A26"), // calm dark slate-glass
    Metallic = 0.25f,
    Roughness = 0.55f,
    EmissionEnabled = false
};
_battleHexField = new MarchingHexField
{
    Name = "BattleHexArena",
    ActiveRadiusHex = 3,
    RecycleRadiusHex = 4,
    MaxCellsBuiltPerFrame = 37,
    HexRadiusMeters = 2.0f,
    VerticalOffsetMeters = 0.0f,
    SkirtDepthMeters = 0.45f,
    ElevationScaleMeters = 0.08f,
    WaveAmplitudeMeters = 0.0f,
    AnimateMarchingWave = false,
    CreateCollisionShapes = true,
    SurfaceMaterialOverride = arenaMat
};
_battleRoot.AddChild(_battleHexField);

if (EmbeddedInOverworld)
{
    _battleHexField.SetArenaActive(false);
    GD.Print($"[ArenaTrace] SetupBattleArena pos={_battleHexField.GlobalPosition} vis={_battleHexField.Visible} createCol={_battleHexField.CreateCollisionShapes} colDisabled={_battleHexField.AreCollidersDisabled}");
}

// Tactical targeting reticle with clip-space depth bias + RenderPriority = 1 (no z-fighting).
Material reticleMat;
if (ResourceLoader.Exists("res://shaders/tactical_overlay.gdshader"))
{
    var overlayShader = ResourceLoader.Load<Shader>("res://shaders/tactical_overlay.gdshader");
    var sm = new ShaderMaterial { Shader = overlayShader, RenderPriority = 1 };
    sm.SetShaderParameter("tint_color", new Color(0f, 1f, 1f, 0.35f));
    reticleMat = sm;
}
else
{
    reticleMat = new StandardMaterial3D
    {
        AlbedoColor = new Color(0f, 1f, 1f, 0.35f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        RenderPriority = 1
    };
}
_targetReticle = new MeshInstance3D
{
    Mesh = new SphereMesh { Radius = 0.5f, Height = 1.0f, RadialSegments = 16, Rings = 8 },
    MaterialOverride = reticleMat
};
_battleRoot.AddChild(_targetReticle);
}

public void StageArenaAt(Vector3 centerWorldPos)
{
    GlobalPosition = centerWorldPos;
    if (_battleHexField != null && IsInstanceValid(_battleHexField))
    {
        _battleHexField.SetTargetNode(null);
        _battleHexField.Position = Vector3.Zero;
        _battleHexField.RefreshPaletteForCurrentZone();
    }
    PositionBattleArenaSafely(centerWorldPos);
    _battleHexField?.SetArenaActive(true);
}

private void PositionBattleArenaSafely(Vector3 centerWorldPos)
{
    if (_battleHexField == null || !IsInstanceValid(_battleHexField))
        return;

    // Disable arena colliders while raycasting so probes never hit a previous battle's floor.
    bool wasActive = !_battleHexField.AreCollidersDisabled;
    _battleHexField.SetArenaActive(false);

    float maxY = centerWorldPos.Y;
    var space = GetWorld3D()?.DirectSpaceState;
    if (space != null && !_hidPrimaryTerrain)
    {
        const float ringRadius = 8.0f;
        for (int i = -1; i < 6; i++)
        {
            Vector3 probe = i < 0
                ? centerWorldPos
                : centerWorldPos + new Vector3(Mathf.Cos(i * Mathf.Tau / 6f) * ringRadius, 0f, Mathf.Sin(i * Mathf.Tau / 6f) * ringRadius);
            var q = PhysicsRayQueryParameters3D.Create(new Vector3(probe.X, probe.Y + 40f, probe.Z), new Vector3(probe.X, probe.Y - 40f, probe.Z));
            var hit = space.IntersectRay(q);
            if (hit.Count > 0 && hit.TryGetValue("position", out var posVar))
            {
                float y = ((Vector3)posVar).Y;
                if (y > maxY) maxY = y;
            }
        }
    }

    _battleHexField.VerticalOffsetMeters = maxY + 0.04f - GlobalPosition.Y;
    _battleHexField.RebuildVisibleHexes();
    if (wasActive)
        _battleHexField.SetArenaActive(true);
}

private void RestorePrimaryTerrain()
{
    if (_hidPrimaryTerrain)
    {
        SetPrimaryTerrainVisible?.Invoke(true);
        _hidPrimaryTerrain = false;
    }
}

public override void _ExitTree()
{
    RestorePrimaryTerrain();
}
private void SetupHud()
{
// Overworld Prompt
_overworldUi = new CanvasLayer();
AddChild(_overworldUi);
var owLabel = new Label
{
Text = "Press [B] to load JSON Encounter & CTB Queue",
Position = new Vector2(24, 24)
};
owLabel.AddThemeFontSizeOverride("font_size", 20);
_overworldUi.AddChild(owLabel);
// Battle UI
_battleUi = new CanvasLayer { Visible = false };
AddChild(_battleUi);
// Top-Left: CTB Turn Queue Panel
var ctbPanel = CreatePanel(new Vector2(20, 20), new Vector2(310, 290), new Color(0.06f, 0.08f, 0.12f, 0.85f));
ctbPanel.Visible = false; // Replaced visually by BattleHudController Aero-Cyber HUD.
_legacyCtbPanel = ctbPanel;
_battleUi.AddChild(ctbPanel);
var ctbHeader = CreateLabel("CTB TURN TIMELINE", new Vector2(16, 12), 18, Colors.Gold);
ctbPanel.AddChild(ctbHeader);
_ctbListText = CreateLabel("", new Vector2(16, 48), 16, Colors.White);
ctbPanel.AddChild(_ctbListText);
// Top-Right: Spirit / AI Tactical Panel
var scanPanel = CreatePanel(new Vector2(760, 20), new Vector2(500, 260), new Color(0.06f, 0.10f, 0.16f, 0.85f));
scanPanel.Visible = false; // Replaced visually by BattleHudController Aero-Cyber HUD.
_legacyScanPanel = scanPanel;
scanPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.KeepSize);
scanPanel.Position = new Vector2(-520, 20);
_battleUi.AddChild(scanPanel);
_zoneTitle = CreateLabel("", new Vector2(16, 14), 20, Colors.Cyan);
scanPanel.AddChild(_zoneTitle);
_hitReadout = CreateLabel("", new Vector2(16, 54), 17, Colors.White);
scanPanel.AddChild(_hitReadout);
_tagReadout = CreateLabel("", new Vector2(16, 88), 15, Colors.Lime);
scanPanel.AddChild(_tagReadout);
_spiritAdvice = CreateLabel("", new Vector2(16, 130), 16, Colors.Yellow);
_spiritAdvice.AutowrapMode = TextServer.AutowrapMode.Word;
_spiritAdvice.Size = new Vector2(468, 110);
scanPanel.AddChild(_spiritAdvice);
// Bottom Status Banner & Controls Hint
_statusBanner = CreateLabel("", new Vector2(40, 610), 22, Colors.Orange);
_statusBanner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft, Control.LayoutPresetMode.KeepSize);
_statusBanner.Position = new Vector2(30, -100);
_battleUi.AddChild(_statusBanner);
var controlsHint = CreateLabel("[TAB] Cycle Zone   [G] Spirit Lock   [ENTER] Attack   [ESC] Exit", new Vector2(30, -50), 18, Colors.LightGray);
controlsHint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft, Control.LayoutPresetMode.KeepSize);
controlsHint.Position = new Vector2(30, -55);
_battleUi.AddChild(controlsHint);

_battleHud = new BattleHudController { Name = "AeroCyberBattleHud", Visible = false };
AddChild(_battleHud);
_battleHud.BindBattleSystem(this);
}
private static Panel CreatePanel(Vector2 pos, Vector2 size, Color bgColor)
{
var panel = new Panel { Position = pos, Size = size };
var style = new StyleBoxFlat
{
BgColor = bgColor,
CornerRadiusTopLeft = 6,
CornerRadiusTopRight = 6,
CornerRadiusBottomLeft = 6,
CornerRadiusBottomRight = 6
};
panel.AddThemeStyleboxOverride("panel", style);
return panel;
}
private static Label CreateLabel(string text, Vector2 pos, int fontSize, Color color)
{
var lbl = new Label { Text = text, Position = pos };
lbl.AddThemeFontSizeOverride("font_size", fontSize);
lbl.AddThemeColorOverride("font_color", color);
return lbl;
}
// ==========================================
// 5. ENCOUNTER CONTROLLER LOGIC
// ==========================================
private void LoadFromJson(string jsonStr)
{
foreach (var entity in _spawnedEntities)
{
if (IsInstanceValid(entity)) entity.QueueFree();
}
_spawnedEntities.Clear();
_combatants.Clear();
var data = JsonSerializer.Deserialize<EncounterData>(jsonStr);
if (data == null) return;
// Spawn Party Members
var hero = new Combatant("hero", "Kael (Vanguard)", "party", 18, 100, new[] { "BLADE_USER" });
var spirit = new Combatant("spirit", "Aether Wisp", "party", 22, 60, new[] { "SCANNER" });
_combatants.Add(hero);
_combatants.Add(spirit);
// Spawn Enemies & 3D Body Zones
for (int idx = 0; idx < data.Enemies.Count; idx++)
{
var eData = data.Enemies[idx];
var enemy = new Combatant(eData.Id, eData.Name, "enemy", eData.Speed, eData.Hp, eData.ActiveTags);
var eRoot = new Node3D { Position = new Vector3(idx * 3.0f, 0, -2.0f) };
_battleRoot.AddChild(eRoot);
_spawnedEntities.Add(eRoot);
enemy.RootEntity = eRoot;
foreach (var zData in eData.Zones)
{
Mesh mesh = zData.MeshType == "sphere"
? new SphereMesh { Radius = 0.5f, Height = 1.0f }
: new BoxMesh { Size = Vector3.One };
var baseColor = Color.Color8(
(byte)zData.ColorRgb[0],
(byte)zData.ColorRgb[1],
(byte)zData.ColorRgb[2]
);
var (stdMat, rydiaMat) = CreateZoneMaterialPair(enemy.Id, baseColor);
var zNode = new MeshInstance3D
{
Mesh = mesh,
MaterialOverride = (Material?)rydiaMat ?? stdMat,
Position = new Vector3(zData.Offset[0], zData.Offset[1], zData.Offset[2]),
Scale = new Vector3(zData.Scale[0], zData.Scale[1], zData.Scale[2])
};
eRoot.AddChild(zNode);
var az = new ActiveZone
{
Data = zData,
Node = zNode,
Material = stdMat,
RydiaMaterial = rydiaMat,
BaseColor = baseColor,
Owner = enemy,
CurrentZoneHp = Mathf.Max(1, enemy.MaxHp / Mathf.Max(1, eData.Zones.Count))
};
ApplyZoneVisualState(az);
enemy.Zones.Add(az);
}
_combatants.Add(enemy);
}
AdvanceCtb();
}
private List<ActiveZone> GetActiveZones()
{
    var zones = new List<ActiveZone>();
foreach (var c in _combatants)
{
if (c.Team == "enemy" && c.Hp > 0)
{
zones.AddRange(c.Zones);
}
}
return zones;
}
private async void AdvanceCtb()
{
int seq = ++_turnSequenceId;
_battleTurnCount++;
var enemiesAlive = _combatants.Where(c => c.Team == "enemy" && c.Hp > 0).ToList();
if (enemiesAlive.Count == 0)
{
_statusBanner.Text = "VICTORY! Returning to overworld...";
await ToSignal(GetTree().CreateTimer(1.2f, true, false, true), SceneTreeTimer.SignalName.Timeout);
if (seq == _turnSequenceId && _battleRoot.Visible) ExitBattle();
return;
}
var alive = _combatants.Where(c => c.Hp > 0).OrderBy(c => c.Av).ToList();
if (alive.Count == 0)
{
    ExitBattle();
    return;
}
var current = alive[0];
// Prevent infinite enemy turn loops in higher-danger zones so the player always gets a turn.
if (current.Team != "party" && _consecutiveEnemyTurns >= 2)
{
    var partyFallback = alive.FirstOrDefault(c => c.Team == "party");
    if (partyFallback != null)
    {
        current = partyFallback;
        _consecutiveEnemyTurns = 0;
    }
}
float dt = current.Av;
foreach (var c in alive)
{
    c.Av -= dt;
}
UpdateCtbUi();
if (current.Team == "party")
{
    _consecutiveEnemyTurns = 0;
    _playerTurnActive = true;
    _zoneIndex = 0;
    _spiritLock = false;
    Engine.TimeScale = 0.06; // Slow-mo Vagrant Story / V.A.T.S. window
    _statusBanner.Text = $"{current.Name}'s Turn — Select Target Zone";
    RefreshTargetUi();
    GD.Print($"[CtbTrace] Party turn active: name={current.Name} battleRootVis={_battleRoot.Visible} visible={Visible}");
}
else
{
    _consecutiveEnemyTurns++;
    _playerTurnActive = false;
Engine.TimeScale = 1.0;
_statusBanner.Text = $"{current.Name} executes Arc Strike!";
TriggerCameraShake(0.2f, 0.12f);
current.ResetTurn();
await ToSignal(GetTree().CreateTimer(1.0f, true, false, true), SceneTreeTimer.SignalName.Timeout);
if (seq == _turnSequenceId && _battleRoot.Visible) AdvanceCtb();
}
}
private void UpdateCtbUi()
{
var upcoming = PredictTurnOrder(_combatants, 6);
var lines = new List<string>();
for (int i = 0; i < upcoming.Count; i++)
{
var actor = upcoming[i];
string marker = i == 0 ? ">> " : $"{i + 1}. ";
lines.Add($"{marker}{actor.Name} (HP:{actor.Hp})");
}
_ctbListText.Text = string.Join("\n", lines);
}
private void RefreshTargetUi()
{
var zones = GetActiveZones();
if (zones.Count == 0) return;
var z = zones[_zoneIndex % zones.Count];
_targetReticle.GlobalPosition = z.Node.GlobalPosition;
_targetReticle.Scale = z.Node.Scale * 1.35f;
if (_targetReticle.MaterialOverride is StandardMaterial3D retMat)
{
retMat.AlbedoColor = _spiritLock
? new Color(1f, 0.84f, 0f, 0.45f)
: new Color(0f, 1f, 1f, 0.35f);
}
int flagBonus = (_worldFlags.Contains("STUDIED_CONSTRUCTS") && z.Owner.Tags.Contains("ARMORED")) ? 15 : 0;
int spiritBonus = _spiritLock ? 25 : 0;
int finalHit = Mathf.Min(99, z.Data.BaseHit + flagBonus + spiritBonus);
_zoneTitle.Text = $"ZONE: {z.Data.Label} [{z.Owner.Name}]";
_hitReadout.Text = $"HIT: {finalHit}% (Base {z.Data.BaseHit}% +{flagBonus + spiritBonus}%) | DMG: {z.Data.DmgMult:0.0}x";
_tagReadout.Text = $"TAGS: {string.Join(", ", z.Data.ZoneTags)} -> Break: {z.Data.OnBreakTag}";
_spiritAdvice.Text = $"Spirit Scan: {z.Data.SpiritHint}";
OnBattleStateChanged?.Invoke();
}
private async void ExecutePlayerAttack()
{
if (!_playerTurnActive) return;
int seq = ++_turnSequenceId;
_battleTurnCount++;
_playerTurnActive = false;
Engine.TimeScale = 1.0;
OnBattleStateChanged?.Invoke();
var zones = GetActiveZones();
if (zones.Count == 0) return;
var z = zones[_zoneIndex % zones.Count];
var enemy = z.Owner;
int dmg = (int)(28 * z.Data.DmgMult);
enemy.Hp = Mathf.Max(0, enemy.Hp - dmg);
Vector3 hitPos = IsInstanceValid(z.Node) ? z.Node.GlobalPosition : Vector3.Zero;
var audioBus = GetNodeOrNull<StarLight>("/root/StarLight");
audioBus?.Publish("combat.hit", hitPos);
if (enemy.Hp == 0 && !string.IsNullOrEmpty(z.Data.OnBreakTag))
    audioBus?.Publish("combat.zone_broken", hitPos);
if (z.Data.ZoneTags.Contains("WEAKPOINT"))
{
    _battleReactionsTriggered++;
    audioBus?.Publish("combat.reaction", new ElementalReactionEvent(hitPos, ReactionSignature.GenericFusion));
}
BlinkZone(z, 0.25f);
TriggerCameraShake(0.2f, 0.15f);
if (z.Data.ZoneTags.Contains("WEAKPOINT"))
{
enemy.Av += 4.5f;
_statusBanner.Text = $"WEAKPOINT HIT for {dmg} DMG! {enemy.Name} turn delayed!";
}
else
{
_statusBanner.Text = $"Hit {z.Data.Label} for {dmg} DMG!";
}
var alive = _combatants.Where(c => c.Hp > 0).OrderBy(c => c.Av).ToList();
if (alive.Count > 0) alive[0].ResetTurn();
UpdateCtbUi();
await ToSignal(GetTree().CreateTimer(0.9f, true, false, true), SceneTreeTimer.SignalName.Timeout);
if (seq == _turnSequenceId && _battleRoot.Visible) AdvanceCtb();
}
private async void BlinkZone(ActiveZone zone, float duration)
{
    if (zone.RydiaMaterial != null && IsInstanceValid(zone.RydiaMaterial))
    {
        zone.RydiaMaterial.SetShaderParameter("emissive_boost", 2.6f);
        zone.RydiaMaterial.SetShaderParameter("row7_emissive_boost", 3.0f);
        zone.RydiaMaterial.SetShaderParameter("wake_accent_color", Colors.White);
    }
    else if (zone.Material != null)
    {
        zone.Material.AlbedoColor = Colors.White;
    }

    await ToSignal(GetTree().CreateTimer(duration, true, false, true), SceneTreeTimer.SignalName.Timeout);
    if (IsInstanceValid(zone.Node))
        ApplyZoneVisualState(zone);
}

private (StandardMaterial3D? StdMat, ShaderMaterial? RydiaMat) CreateZoneMaterialPair(string enemyId, Color baseColor)
{
    try
    {
        var currentZone = CelestialHearts2.Autoloads.ZoneManager.Instance?.CurrentZone;
        int seed = (enemyId?.GetHashCode() ?? 1337) ^ (currentZone?.DerivedPaletteSeed ?? 42);
        var tags = new List<string> { "defender", enemyId ?? "enemy" };
        if (currentZone?.PrimaryTag != null && !string.IsNullOrWhiteSpace(currentZone.PrimaryTag.TagId))
            tags.Add(currentZone.PrimaryTag.TagId);
        var ctx = new ZoneVisualContext(seed, currentZone?.Id ?? "battle", tags, Array.Empty<string>());
        var baseMat = PainterAdeptRydia.CreateVoxelSurfaceMaterial(
            ctx,
            useObjectSpace: true,
            gridRes: 8.0f,
            cycleFps: 5.5f);
        if (baseMat != null)
        {
            var zoneMat = baseMat.Duplicate() as ShaderMaterial ?? baseMat;
            zoneMat.SetShaderParameter("wake_accent_color", baseColor);
            zoneMat.SetShaderParameter("emissive_boost", 0.45f);
            zoneMat.SetShaderParameter("row7_emissive_boost", 1.45f);
            return (null, zoneMat);
        }
    }
    catch (Exception ex)
    {
        GD.PrintErr($"[CtbEncounter] Rydia enemy material fallback: {ex.Message}");
    }

    return (new StandardMaterial3D { AlbedoColor = baseColor }, null);
}

private static Color GetMagicAccentColor(MagicSignature sig) =>
    sig.Element switch
    {
        TerrestrialElement.Aqua => new Color(0.22f, 0.72f, 1.0f),
        TerrestrialElement.Ignis => new Color(1.0f, 0.38f, 0.16f),
        TerrestrialElement.Ventus => new Color(0.35f, 1.0f, 0.58f),
        TerrestrialElement.Terra => new Color(0.92f, 0.74f, 0.25f),
        _ => sig.Cosmic switch
        {
            CosmicPole.Solar => new Color(1.0f, 0.86f, 0.30f),
            CosmicPole.Lunar => new Color(0.70f, 0.62f, 1.0f),
            CosmicPole.Astral => new Color(0.30f, 0.95f, 1.0f),
            CosmicPole.Abyssal => new Color(0.85f, 0.22f, 0.68f),
            _ => new Color(0.38f, 0.95f, 1.0f)
        }
    };

private void ApplyZoneVisualState(ActiveZone zone)
{
    if (zone == null || !IsInstanceValid(zone.Node)) return;

    int zoneCount = Mathf.Max(1, zone.Owner?.Zones?.Count ?? 1);
    int maxZoneHp = Mathf.Max(1, (zone.Owner?.MaxHp ?? 100) / zoneCount);
    bool isDamaged = !zone.IsBroken && zone.CurrentZoneHp < maxZoneHp * 0.5f;

    if (zone.RydiaMaterial != null && IsInstanceValid(zone.RydiaMaterial))
    {
        var sm = zone.RydiaMaterial;
        if (zone.IsBroken)
        {
            sm.SetShaderParameter("grid_res", 4.0f);
            sm.SetShaderParameter("emissive_boost", 0.12f);
            sm.SetShaderParameter("row7_emissive_boost", 0.5f);
            sm.SetShaderParameter("wake_accent_color", zone.BaseColor * 0.32f);
            zone.Node.SetInstanceShaderParameter("palette_shift", 3.0f);
        }
        else if (!zone.PrimedMagic.IsEmpty)
        {
            sm.SetShaderParameter("grid_res", 8.0f);
            sm.SetShaderParameter("emissive_boost", 1.15f);
            sm.SetShaderParameter("row7_emissive_boost", 2.2f);
            sm.SetShaderParameter("wake_accent_color", GetMagicAccentColor(zone.PrimedMagic));
            zone.Node.SetInstanceShaderParameter("palette_shift", 1.0f);
        }
        else if (isDamaged)
        {
            sm.SetShaderParameter("grid_res", 6.0f);
            sm.SetShaderParameter("emissive_boost", 0.65f);
            sm.SetShaderParameter("row7_emissive_boost", 1.25f);
            sm.SetShaderParameter("wake_accent_color", zone.BaseColor.Lerp(new Color(1.0f, 0.52f, 0.18f), 0.55f));
            zone.Node.SetInstanceShaderParameter("palette_shift", 2.0f);
        }
        else
        {
            sm.SetShaderParameter("grid_res", 8.0f);
            sm.SetShaderParameter("emissive_boost", 0.45f);
            sm.SetShaderParameter("row7_emissive_boost", 1.45f);
            sm.SetShaderParameter("wake_accent_color", zone.BaseColor);
            zone.Node.SetInstanceShaderParameter("palette_shift", 0.0f);
        }
    }
    else if (zone.Material != null)
    {
        if (zone.IsBroken) zone.Material.AlbedoColor = zone.BaseColor * 0.32f;
        else if (!zone.PrimedMagic.IsEmpty) zone.Material.AlbedoColor = GetMagicAccentColor(zone.PrimedMagic);
        else if (isDamaged) zone.Material.AlbedoColor = zone.BaseColor.Lerp(new Color(1.0f, 0.52f, 0.18f), 0.45f);
        else zone.Material.AlbedoColor = zone.BaseColor;
    }
}
private void TriggerCameraShake(float duration, float magnitude)
{
_shakeTimer = duration;
_shakeMagnitude = magnitude;
}

private readonly List<SkillData> _partySkills = new()
{
    new SkillData("aqua_jet", "Tidal Slash [Aqua]", 24f, CosmicPole.None, TerrestrialElement.Aqua),
    new SkillData("ventus_arc", "Gale Cleave [Ventus]", 26f, CosmicPole.None, TerrestrialElement.Ventus),
    new SkillData("solar_ignis", "Helios Flare [Solar+Ignis]", 32f, CosmicPole.Solar, TerrestrialElement.Ignis),
    new SkillData("phoenix_tear", "Aether Phoenix [Aether Heal]", 55f, CosmicPole.Aether, TerrestrialElement.None, isHealing: true)
};
private int _skillIndex = 0;

// Optional delegate/event to notify AetherWeave & Tracery cleanly without tight coupling:
public event Action<string, string>? OnNarrativeReactionTriggered;
public event Action? OnEncounterStarted;
public event Action<EncounterResult>? OnEncounterFinished;
public event Action? OnBattleStateChanged;

// Read-only bindings for BattleHudController (direct access to real ActiveZone / Combatant records).
public Camera3D? BattleCamera => _camera;
public bool IsBattleVisible => _battleRoot != null && _battleRoot.Visible;
public bool IsPlayerTurnActive => _playerTurnActive;
public int SelectedZoneIndex => _zoneIndex;
public bool IsSpiritLockActive => _spiritLock;
public IReadOnlyList<ActiveZone> ActiveZones => GetActiveZones();
public IReadOnlyList<Combatant> GetPredictedTurnOrder(int steps = 6) => PredictTurnOrder(_combatants, steps);

public int ComputeHitChance(ActiveZone z)
{
    int flagBonus = (_worldFlags.Contains("STUDIED_CONSTRUCTS") && z.Owner.Tags.Contains("ARMORED")) ? 15 : 0;
    int spiritBonus = _spiritLock ? 25 : 0;
    return Mathf.Min(99, z.Data.BaseHit + flagBonus + spiritBonus);
}

public int ComputePredictedDamage(ActiveZone z) => (int)(28 * z.Data.DmgMult);

public void SelectZone(int index)
{
    var zones = GetActiveZones();
    if (zones.Count == 0) return;
    _zoneIndex = ((index % zones.Count) + zones.Count) % zones.Count;
    RefreshTargetUi();
}

public void TriggerPlayerAttack() => ExecutePlayerAttack();

private string _activeEncounterId = string.Empty;

/// <summary>Keep false so SpitefulCartographer terrain stays visible beneath/around the floating battle arena.</summary>
[Export] public bool HidePrimaryTerrainInBattle { get; set; } = false;

public void StartEncounter(EncounterRequest request)
{
    if (request == null) return;
    _turnSequenceId++; // Cancel any stale timer/tween from previous encounters.
    _battleTurnCount = 0;
    _battleReactionsTriggered = 0;
    _consecutiveEnemyTurns = 0;
    if (EmbeddedInOverworld)
    {
        Visible = true;
        if (_camera != null) _camera.Current = true;
        PositionBattleArenaSafely(GlobalPosition);
        if (HidePrimaryTerrainInBattle && SetPrimaryTerrainVisible != null)
        {
            SetPrimaryTerrainVisible(false);
            _hidPrimaryTerrain = true;
        }
    }
    _activeEncounterId = request.EncounterId;
    _worldFlags.Clear();
    foreach (var flag in request.WorldFlags)
        _worldFlags.Add(flag);

    if (request.PartySkills.Count > 0)
    {
        _partySkills.Clear();
        _partySkills.AddRange(request.PartySkills);
        _skillIndex = 0;
    }

    EnterBattleFromRequest(request);
    OnEncounterStarted?.Invoke();
    bool isBoss = request.EncounterId != null && request.EncounterId.Contains("boss", StringComparison.OrdinalIgnoreCase);
    GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("combat.state_changed", new CombatTensionEvent(true, 0.65f, isBoss));
}

private async void EnterBattleFromRequest(EncounterRequest request)
{
    int seq = _turnSequenceId;
    Engine.TimeScale = 1.0;
    GetViewport()?.GuiReleaseFocus();
    _savedCamPos = _camera.Position;
    var tween = CreateTween();
    tween.TweenProperty(_camera, "fov", 12.0f, 0.28f)
        .SetTrans(Tween.TransitionType.Expo)
        .SetEase(Tween.EaseType.In);
    await ToSignal(tween, Tween.SignalName.Finished);
    if (seq != _turnSequenceId) return; // Aborted or superseded by a newer encounter.
    _worldRoot.Visible = false;
    _overworldUi.Visible = false;
    _battleHexField?.SetArenaActive(true);
    _battleRoot.Visible = true;
    _battleUi.Visible = true;
    if (_battleHud != null) _battleHud.Visible = true;
    _camera.Fov = 35.0f;
    GD.Print($"[CtbTrace] EnterBattleFromRequest id={request.EncounterId} party={request.Party.Count} enemies={request.Enemies.Count} battleRootVis={_battleRoot.Visible}");

    foreach (var entity in _spawnedEntities)
    {
        if (IsInstanceValid(entity)) entity.QueueFree();
    }
    _spawnedEntities.Clear();
    _combatants.Clear();

    foreach (var member in request.Party)
    {
        if (request.IsAmbush) member.ResetTurn(1.5f);
        _combatants.Add(member);
    }

    for (int idx = 0; idx < request.Enemies.Count; idx++)
    {
        var eData = request.Enemies[idx];
        var enemy = new Combatant(eData.Id, eData.Name, "enemy", eData.Speed, eData.Hp, eData.ActiveTags);
        // Drop enemies in from above so placeholder geometries settle cleanly above the hex floor.
        var eRoot = new Node3D { Position = new Vector3(idx * 3.0f, 3.2f, -2.0f) };
        _battleRoot.AddChild(eRoot);
        _spawnedEntities.Add(eRoot);
        enemy.RootEntity = eRoot;

        var dropTween = CreateTween();
        dropTween.TweenProperty(eRoot, "position:y", 1.05f, 0.38f)
            .SetTrans(Tween.TransitionType.Bounce)
            .SetEase(Tween.EaseType.Out);
        foreach (var zData in eData.Zones)
        {
            Mesh mesh = zData.MeshType == "sphere"
                ? new SphereMesh { Radius = 0.5f, Height = 1.0f }
                : new BoxMesh { Size = Vector3.One };
            var baseColor = Color.Color8(
                (byte)zData.ColorRgb[0],
                (byte)zData.ColorRgb[1],
                (byte)zData.ColorRgb[2]
            );
            var (stdMat, rydiaMat) = CreateZoneMaterialPair(enemy.Id, baseColor);
            var zNode = new MeshInstance3D
            {
                Mesh = mesh,
                MaterialOverride = (Material?)rydiaMat ?? stdMat,
                Position = new Vector3(zData.Offset[0], zData.Offset[1], zData.Offset[2]),
                Scale = new Vector3(zData.Scale[0], zData.Scale[1], zData.Scale[2])
            };
            eRoot.AddChild(zNode);
            var az = new ActiveZone
            {
                Data = zData,
                Node = zNode,
                Material = stdMat,
                RydiaMaterial = rydiaMat,
                BaseColor = baseColor,
                Owner = enemy,
                CurrentZoneHp = Mathf.Max(1, enemy.MaxHp / Mathf.Max(1, eData.Zones.Count))
            };
            ApplyZoneVisualState(az);
            enemy.Zones.Add(az);
        }
        _combatants.Add(enemy);
    }
    AdvanceCtb();
}
// ==========================================
// 6. TRANSITIONS, PROCESS & INPUT LOOP
// ==========================================
private async void EnterBattle()
{
_savedCamPos = _camera.Position;
var tween = CreateTween();
tween.TweenProperty(_camera, "fov", 12.0f, 0.28f)
.SetTrans(Tween.TransitionType.Expo)
.SetEase(Tween.EaseType.In);
await ToSignal(tween, Tween.SignalName.Finished);
_worldRoot.Visible = false;
_overworldUi.Visible = false;
_battleHexField?.SetArenaActive(true);
_battleRoot.Visible = true;
_battleUi.Visible = true;
if (_battleHud != null) _battleHud.Visible = true;
_camera.Fov = 35.0f;
LoadFromJson(SampleEncounterJson);
}
private void ExitBattle()
{
_turnSequenceId++;
Engine.TimeScale = 1.0;
_playerTurnActive = false;
_battleRoot.Visible = false;
_battleUi.Visible = false;
_battleHexField?.SetArenaActive(false);
if (_battleHud != null) _battleHud.Visible = false;
OnBattleStateChanged?.Invoke();
_battleUi.Visible = false;
_worldRoot.Visible = true;
_overworldUi.Visible = true;
RestorePrimaryTerrain();
_camera.Fov = 30.0f;
_camera.Position = _savedCamPos;
_camera.LookAt(_heroSprite.GlobalPosition, Vector3.Up);
GetNodeOrNull<StarLight>("/root/StarLight")?.Publish("combat.state_changed", new CombatTensionEvent(false, 0.0f, false));

if (OnEncounterFinished != null)
{
    var remainingHp = new Dictionary<string, int>();
    bool anyPartyAlive = false;
    bool anyEnemyAlive = false;
    foreach (var c in _combatants)
    {
        if (c.Team == "party")
        {
            remainingHp[c.Id] = c.Hp;
            if (c.Hp > 0) anyPartyAlive = true;
        }
        else if (c.Team == "enemy" && c.Hp > 0)
        {
            anyEnemyAlive = true;
        }
    }

    int brokenLimbs = 0;
    foreach (var c in _combatants)
    {
        if (c.Team == "enemy")
        {
            foreach (var z in c.Zones)
                if (z.IsBroken) brokenLimbs++;
        }
    }

    bool isVictory = anyPartyAlive && !anyEnemyAlive;
    var previewReward = CelestialHearts2.Systems.CharacterSheet.ProgressionCalculator.ComputeCombatRewards(
        new CelestialHearts2.Systems.CharacterSheet.CombatRewardInput(
            Victory: isVictory,
            BrokenLimbCount: brokenLimbs,
            ReactionTriggers: _battleReactionsTriggered,
            TurnCount: Mathf.Max(1, _battleTurnCount)));
    GD.Print($"[CombatRewards] victory={isVictory} limbs={brokenLimbs} reactions={_battleReactionsTriggered} turns={Mathf.Max(1, _battleTurnCount)} -> +{previewReward.XpGained} XP / +{previewReward.JobJpGained} JP");

    OnEncounterFinished.Invoke(new EncounterResult
    {
        EncounterId = _activeEncounterId,
        Victory = isVictory,
        RemainingPartyHp = remainingHp,
        BrokenLimbCount = brokenLimbs,
        ReactionTriggers = _battleReactionsTriggered,
        TurnCount = Mathf.Max(1, _battleTurnCount)
    });
}
}
public override void _Process(double delta)
{
// Use unscaled delta so camera smooth-tracking works cleanly during slow-mo
float unscaledDelta = Engine.TimeScale > 0 ? (float)(delta / Engine.TimeScale) : (float)delta;
if (_battleRoot.Visible && _playerTurnActive)
{
var zones = GetActiveZones();
if (zones.Count > 0)
{
var targetNode = zones[_zoneIndex % zones.Count].Node;
// +Z offset places camera in front of the target in Godot's right-handed space
Vector3 desiredCam = targetNode.GlobalPosition + new Vector3(2.4f, 0.9f, 6.5f);
_camera.GlobalPosition = _camera.GlobalPosition.Lerp(desiredCam, Mathf.Clamp(unscaledDelta * 7.5f, 0f, 1f));
_camera.LookAt(targetNode.GlobalPosition, Vector3.Up);
}
}
if (_shakeTimer > 0f)
{
_shakeTimer -= unscaledDelta;
_camera.HOffset = (float)GD.RandRange(-_shakeMagnitude, _shakeMagnitude);
_camera.VOffset = (float)GD.RandRange(-_shakeMagnitude, _shakeMagnitude);
if (_shakeTimer <= 0f)
{
_camera.HOffset = 0f;
_camera.VOffset = 0f;
}
}
}
public override void _Input(InputEvent @event)
{
if (@event is not InputEventKey keyEvent || !keyEvent.Pressed || keyEvent.Echo)
return;
if (_worldRoot.Visible && keyEvent.Keycode == Key.B)
{
EnterBattle();
}
else if (_battleRoot.Visible)
{
if (keyEvent.Keycode == Key.Tab || keyEvent.Keycode == Key.Enter || keyEvent.Keycode == Key.KpEnter || keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.J)
{
    GD.Print($"[CtbTrace] Key={keyEvent.Keycode} playerTurnActive={_playerTurnActive} battleRootVis={_battleRoot.Visible} timeScale={Engine.TimeScale}");
}
if (keyEvent.Keycode == Key.Tab && _playerTurnActive)
{
_zoneIndex++;
RefreshTargetUi();
GetViewport().SetInputAsHandled();
}
else if (keyEvent.Keycode == Key.G && _playerTurnActive)
{
_spiritLock = !_spiritLock;
Engine.TimeScale = _spiritLock ? 0.02 : 0.06;
RefreshTargetUi();
GetViewport().SetInputAsHandled();
}
else if ((keyEvent.Keycode == Key.Enter || keyEvent.Keycode == Key.KpEnter || keyEvent.Keycode == Key.Space || keyEvent.Keycode == Key.J) && _playerTurnActive)
{
ExecutePlayerAttack();
GetViewport().SetInputAsHandled();
}
else if (keyEvent.Keycode == Key.Escape)
{
ExitBattle();
GetViewport().SetInputAsHandled();
}
}
}
}
}
