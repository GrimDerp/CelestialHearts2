# C# Repo Map


## .\autoloads\AudioManager.cs
- L3: `public partial class AudioManager : Node`
- L15: `public override void _Ready()`
- L26: `public void ApplyVolumes(float master, float music, float sfx, float ui)`
- L34: `public void SetBusVolume(string busName, float linear)`
- L42: `public void PlayMenuMusic()`
- L48: `private void EnsureBuses()`

## .\autoloads\Constellation.cs
- L9: `public partial class Constellation : Node`
- L17: `public override void _Ready()`

## .\autoloads\SaveManager.cs
- L3: `public partial class SaveManager : Node`
- L11: `public override void _Ready()`
- L16: `public bool HasSave()`
- L21: `public void NewGame()`
- L39: `public void SaveProgress(float playtimeSeconds)`
- L47: `private Godot.Collections.Dictionary LoadRaw()`
- L69: `private void WriteSave(Godot.Collections.Dictionary save)`

## .\autoloads\SceneManager.cs
- L4: `public partial class SceneManager : Node`
- L19: `public override void _Ready()`
- L35: `public void GoTo(string scenePath)`
- L40: `public void GoTo(string scenePath, float fadeSeconds)`
- L53: `public void GoBack()`
- L63: `private void FadeOut(float seconds, System.Action onDone)`
- L71: `private void FadeIn(float seconds)`

## .\autoloads\SettingsManager.cs
- L3: `public partial class SettingsManager : Node`
- L23: `public override void _Ready()`
- L29: `public void SaveSettings()`
- L54: `private void LoadSettings()`

## .\autoloads\StarLight.cs
- L12: `public partial class StarLight : Node`
- L27: `public override void _Ready()`
- L32: `public void Subscribe<T>(string topic, Action<T> handler)`
- L43: `public void Unsubscribe<T>(string topic, Action<T> handler)`
- L49: `public void Publish<T>(string topic, T payload)`

## .\autoloads\WorldBlackboard.cs
- L12: `public partial class WorldBlackboard : Node`
- L16: `public static WorldBlackboard Instance =>`
- L22: `public override void _Ready()`
- L27: `public void SetFlag(string key, string value)`
- L34: `public string GetFlag(string key, string fallback = "") =>`

## .\autoloads\ZoneManager.cs
- L14: `public partial class ZoneManager : Node3D`
- L23: `public Zone CurrentZone { get; set; }`
- L32: `public static AetherWeaveRegistry AetherWeave { get; set; }`
- L37: `public override void _Ready()`
- L50: `public Zone GetStartingPlanetZone()`
- L64: `public Zone GenerateNextZone(string kind, float directionX, float directionY, float directionZ)`

## .\data\WorldFeatureManifest.cs
- L6: `public enum FeatureKind { Cave, CliffOverhang, Shrine, Dungeon, Ruins }`
- L8: `public sealed record WorldFeatureSite(`
- L16: `public sealed class WorldFeatureManifest`
- L22: `public IEnumerable<WorldFeatureSite> GetSitesInBounds(Rect2 xzBounds)`

## .\scripts\Bootstrap.cs
- L4: `public partial class bootstrap : Node`
- L7: `public override void _Ready()`
- L12: `public override void _Process(double delta)`

## .\scripts\CreditsScreen.cs
- L3: `public partial class CreditsScreen : Control`
- L7: `public override void _Ready()`
- L14: `private void OnBackPressed()`

## .\scripts\CtbEncounterPrototype.cs
- L10: `public partial class CtbEncounterPrototype : Node3D`
- L15: `private const string SampleEncounterJson = @"`
- L70: `private readonly HashSet<string> _worldFlags = new()`
- L76: `public class EncounterData`
- L82: `public class EnemyData`
- L86: `[JsonPropertyName("speed")] public int Speed { get; set; }`
- L87: `[JsonPropertyName("hp")] public int Hp { get; set; }`
- L92: `public class ZoneData`
- L100: `[JsonPropertyName("base_hit")] public int BaseHit { get; set; }`
- L101: `[JsonPropertyName("dmg_mult")] public float DmgMult { get; set; }`
- L110: `public class ActiveZone`
- L115: `public Color BaseColor { get; set; }`
- L119: `public class Combatant`
- L121: `public string Id { get; }`
- L122: `public string Name { get; }`
- L123: `public string Team { get; } // "party" or "enemy"`
- L124: `public int Speed { get; }`
- L125: `public int Hp { get; set; }`
- L126: `public int MaxHp { get; }`
- L127: `public HashSet<string> Tags { get; }`
- L128: `public float Av { get; set; } // Action Value (lower acts sooner)`
- L129: `public Node3D? RootEntity { get; set; }`
- L132: `public Combatant(string id, string name, string team, int speed, int hp, IEnumerable<string>? tags = null)`
- L144: `public void ResetTurn(float delayMult = 1.0f)`
- L150: `private class SimEntry`
- L153: `public float Av { get; set; }`
- L156: `private static List<Combatant> PredictTurnOrder(IEnumerable<Combatant> combatants, int steps = 6)`
- L202: `private Vector3 _savedCamPos = new(0, 11, 18); // Godot +Z points toward viewer`
- L217: `public override void _Ready()`
- L225: `private void SetupLightingAndCamera()`
- L253: `private void SetupOverworld()`
- L276: `private void SetupBattleArena()`
- L300: `private void SetupHud()`
- L347: `private static Panel CreatePanel(Vector2 pos, Vector2 size, Color bgColor)`
- L361: `private static Label CreateLabel(string text, Vector2 pos, int fontSize, Color color)`
- L371: `private void LoadFromJson(string jsonStr)`
- L427: `private List<ActiveZone> GetActiveZones()`
- L439: `private async void AdvanceCtb()`
- L478: `private void UpdateCtbUi()`
- L490: `private void RefreshTargetUi()`
- L511: `private async void ExecutePlayerAttack()`
- L540: `private async void BlinkZone(ActiveZone zone, float duration)`
- L549: `private void TriggerCameraShake(float duration, float magnitude)`
- L557: `private async void EnterBattle()`
- L572: `private void ExitBattle()`
- L585: `public override void _Process(double delta)`
- L613: `public override void _UnhandledInput(InputEvent @event)`

## .\scripts\Game.cs
- L13: `public partial class Game : Node3D`
- L27: `public enum StarfallState { Orbit, Intro, Handoff, Gameplay }`
- L31: `public bool _lookOnly;   // middle-mouse held: camera rotates, pilot holds position`
- L32: `public bool _lookMove;  // right-mouse held: look AND the pilot advances where you point`
- L37: `public static readonly Vector3 ShipDropEndBase = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y`
- L48: `public static Vector3 ShipDropEnd = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y`
- L51: `public static readonly Vector3 AvatarSpawnOffset = new(3f, 24.0f, 2f); // +2.5f clearance like intro camera`
- L54: `public float GetTerrainHeightAt(float x, float z)`
- L68: `public void SetupCameraAnchors()`
- L90: `public const float OrbitDuration = 9.0f; // Slow, high vulture circle`
- L108: `public static readonly string[] GmStatusMessages = {`
- L120: `public static void BootWorld()`
- L128: `public override void _Ready()`
- L192: `public void Ready_StarfallSetup()`
- L260: `public void PlaceMarker(string name, string kind, Vector3 position)`
- L268: `public void OnShipLanded()`
- L310: `public void StartHandoffTween()`
- L320: `public void FinishHandoff()`
- L353: `public void DeliverGmStatusMessage()`
- L361: `public float SmoothStep(float t)`
- L366: `public void OnGmSpoke(string line)`
- L374: `public void SetStreamTarget(Node3D target)`
- L382: `public void OnInteractPressed()`
- L394: `public void OnMarkerEntered(Node3D body)`
- L403: `public override void _Process(double delta)`
- L411: `public void UpdateStarfallSequence(float delta)`
- L439: `public void UpdateOrbit(float delta)`
- L475: `public void UpdateStarfallIntro(float delta)`
- L535: `public void UpdateStarfallHandoff(float delta)`
- L540: `public void UpdateGameplayCamera(float delta)`
- L549: `public void OnResumePressed()`
- L554: `public void OnSavePressed()`
- L560: `public void OnSettingsPressed()`
- L565: `public void OnMainMenuPressed()`
- L570: `public void OnQuitPressed()`
- L575: `public override void _UnhandledInput(InputEvent @event)`
- L637: `private void TogglePause()`
- L646: `private void SetPause(bool paused)`
- L652: `public void LogCameraState()`
- L671: `public void OnNewGame()`
- L691: `private void SpawnInitialChunks()`
- L736: `private void StartOrbitSequence()`
- L743: `private void SpawnShip()`
- L762: `private void LockCameraToShip()`

## .\scripts\IntroCameraRig.cs
- L3: `public partial class IntroCameraRig : Camera3D`
- L5: `public enum CameraPhase`
- L14: `[Export] public CameraPhase CurrentPhase { get; private set; } = CameraPhase.OrbitIdle;`
- L17: `[Export] public Vector3 OrbitCenter = new Vector3(0f, 100f, 0f); // ~100u up`
- L18: `[Export] public float OrbitRadius = 10f;                           // 20u diameter`
- L19: `[Export] public float OrbitAngularSpeed = 0.35f;`
- L22: `[Export] public float SkyboxBreakY = 500f;`
- L23: `[Export] public Node3D ShipNode;`
- L24: `[Export] public PackedScene PlayerScene;`
- L25: `[Export] public Marker3D PlayerSpawnPoint;`
- L34: `public override void _Process(double delta)`
- L60: `private void UpdateOrbitIdle(float dt)`
- L78: `private void UpdateTrackReentry(float dt)`
- L88: `private void UpdateLandingImpact(float dt)`
- L98: `private void UpdateSwoopToPlayer(float dt)`
- L117: `private void UpdateGameplayFollow(float dt)`
- L126: `public async void OnShipLanded(MeshInstance3D shockwaveQuad, GpuParticles3D dustRing)`
- L156: `private void SpawnPlayerAndStartSwoop()`
- L173: `public void TriggerShake(float duration, float intensity)`
- L179: `private void ApplyCameraShake(float dt)`

## .\scripts\LoadingScreen.cs
- L6: `public partial class LoadingScreen : Control`
- L8: `[Export] private float LoadDuration = 2.5f;`
- L9: `[Export] private float CharactersPerSecond = 45f;`
- L10: `[Export] private string[] IntroLines = {`
- L27: `public override void _Ready()`
- L45: `public override void _Process(double delta)`
- L60: `public override void _GuiInput(Godot.InputEvent @event)`
- L66: `private string[] GenerateIntroLines()`
- L74: `private void TypeNextChar()`
- L88: `private void CheckComplete()`
- L94: `private void Skip()`
- L102: `private void Finish()`

## .\scripts\MainMenu.cs
- L4: `public partial class MainMenu : Control`
- L12: `public override void _Ready()`
- L33: `private void UpdateContinueState()`
- L40: `private void OnNewGamePressed()`
- L47: `private void OnContinuePressed()`
- L53: `private void OnSettingsPressed()`
- L58: `private void OnCreditsPressed()`
- L63: `private void OnQuitPressed()`

## .\scripts\MmoPlayerCameraRig.cs
- L3: `public partial class MmoPlayerCameraRig : SpringArm3D`
- L5: `[Export] public Node3D CameraPivot;`
- L6: `[Export] public CharacterBody3D PlayerBody;`
- L9: `[Export] public float MouseSensitivity = 0.004f;`
- L10: `[Export] public bool InvertMouseX = false;`
- L11: `[Export] public bool InvertMouseY = false;`
- L12: `[Export] public float CameraOffsetX = -0.4f; // 1 unit to the left of the avatar`
- L13: `[Export] public float MinPitchDegrees = -75f;`
- L14: `[Export] public float MaxPitchDegrees = 65f;`
- L15: `[Export] public float MinZoom = 1.2f;`
- L16: `[Export] public float MaxZoom = 14.0f;`
- L17: `[Export] public float ZoomStep = 1.0f;`
- L18: `[Export] public float ZoomLerpSpeed = 12.0f;`
- L23: `public float Pitch { get => _pitch; set => _pitch = value; }`
- L29: `public bool InputLocked { get; set; }`
- L30: `public Camera3D Camera { get; private set; }`
- L32: `public bool IsGameplayActive`
- L48: `public bool InputLocked { get; set; }`
- L51: `public Camera3D Camera { get; private set; }`
- L54: `public override void _Ready()`
- L92: `public override void _ExitTree()`
- L100: `private void ApplySettingsFromManager()`
- L111: `public void ApplyCameraOffset()`
- L116: `public override void _UnhandledInput(InputEvent @event)`
- L153: `public override void _Process(double delta)`
- L169: `public void AddYaw(float deltaYaw)`

## .\scripts\MmoPlayerController.cs
- L3: `public partial class MmoPlayerController : CharacterBody3D`
- L5: `[Export] public MmoPlayerCameraRig CameraRig;`
- L8: `[Export] public float RunSpeed = 7.5f;`
- L9: `[Export] public float BackpedalMultiplier = 0.69f;`
- L10: `[Export] public float KeyboardTurnSpeed = 2.6f; // Radians/sec when turning with A/D`
- L11: `[Export] public float JumpVelocity = 12.5f;`
- L15: `public override void _PhysicsProcess(double delta)`

## .\scripts\PlayerAvatar.cs
- L4: `public partial class PlayerAvatar : CharacterBody3D`
- L6: `[Export] public float MoveSpeed { get; set; } = 6.9f;`
- L7: `[Export] public float JumpVelocity { get; set; } = 8.5f;`
- L12: `public bool InputLocked { get; set; }`
- L21: `public Vector3 MouseWish { get; set; }`
- L23: `public override void _Ready()`
- L51: `public override void _PhysicsProcess(double delta)`
- L86: `private Vector3 CameraForward()`
- L92: `private Vector3 CameraRight()`

## .\scripts\SettingsMenu.cs
- L3: `public partial class SettingsMenu : Control`
- L15: `public override void _Ready()`
- L69: `private void OnMasterChanged(double value)`
- L75: `private void OnMusicChanged(double value)`
- L81: `private void OnSfxChanged(double value)`
- L87: `private void OnUiChanged(double value)`
- L93: `private void OnMouseSensitivityChanged(double value)`
- L99: `private void OnCameraOffsetXChanged(double value)`
- L105: `private void OnInvertMouseYToggled(bool pressed)`
- L111: `private void OnInvertMouseXToggled(bool pressed)`
- L117: `private static HSlider EnsureSliderRow(`
- L152: `private static CheckButton EnsureToggleRow(`
- L179: `private void ApplyAndSave()`
- L186: `private void OnBackPressed()`

## .\scripts\ShipLandingController.cs
- L3: `public partial class ShipLandingController : Node3D`
- L5: `[Export] public float StartY = 600f;`
- L6: `[Export] public float RetroBurnStartY = 50f;`
- L7: `[Export] public float LandingTargetY = 0f;`
- L12: `[Export] public float FreeFallSpeed = 95f;`
- L13: `[Export] public float RetroBurnDuration = 1.6f;`
- L14: `[Export] public float EntryPitchDegrees = -35f; // Nose angled down during re-entry`
- L17: `[Export] public Node3D ThrusterPlumeNode;`
- L18: `[Export] public GpuParticles3D ThrusterParticles;`
- L19: `[Export] public IntroCameraRig CameraRig;`
- L20: `[Export] public MeshInstance3D ShockwaveQuad;`
- L21: `[Export] public GpuParticles3D LandingDustRing;`
- L30: `private void TriggerReEntryEffects()`
- L36: `public override void _Ready()`
- L47: `public override void _Process(double delta)`
- L100: `private void StartRetroBurn()`
- L112: `private void CompleteLanding()`

## .\systems\AetherWeave\AetherWeave.cs
- L11: `public sealed class NarrativeTag`
- L23: `public string? FluxAbilityName { get; set; }`
- L29: `public bool IsActive { get; set; }`
- L37: `public NarrativeTag(string tagId, string tagName, string description)`
- L47: `public NarrativeTag(string tagId, string tagName, string description, string fluxAbilityName, string topic)`
- L59: `public NarrativeTag Clone() => new NarrativeTag(TagId, TagName, Description)`

## .\systems\AetherWeave\AetherWeaveRegistry.cs
- L12: `public sealed class AetherWeaveRegistry`
- L19: `public static class FluxAbilities`
- L38: `public void ApplyToEntity(string entityId, string tagId, Dictionary<string, object?>? metadata = null)`
- L48: `public System.Collections.Generic.IEnumerable<NarrativeTag> GetEntityTags(string entityId)`
- L55: `public IEnumerable<string> ResolveAbilitiesByTagName(string tagName)`
- L64: `public void InitializeCoreFluxTags()`
- L73: `private void InitializeTag(string tagId, string tagName, string description, string fluxAbility, string topic)`

## .\systems\CharacterSheet\CharItem.cs
- L11: `public sealed class CharItem`
- L13: `public enum ItemKind { Consumable, Module, Aetheric }`
- L17: `public ItemKind Kind { get; set; }`
- L26: `public CharItem(string id, string name, ItemKind kind, string description)`
- L35: `public CharInstance AsInstance(string customName = null, List<StatModifier> extraMods = null) =>`
- L40: `public sealed class CharInstance`
- L43: `public CharItem Template { get; }`
- L44: `public string CustomName { get; set; }`
- L48: `public List<StatModifier> Modifiers { get; }`
- L50: `public CharInstance(CharItem template, string customName, List<StatModifier> extraMods)`

## .\systems\CharacterSheet\CharacterSheetData.cs
- L10: `public sealed class CharacterSheetData`

## .\systems\CharacterSheet\CharacterSheetManager.cs
- L15: `public partial class CharacterSheetManager : Node`
- L19: `public static CharacterSheetManager Instance =>`
- L41: `public override void _Ready()`
- L48: `private void SeedSheet()`
- L99: `public void SyncZone()`
- L109: `public void AddStoryTag(string tag)`
- L117: `private void Rebuild()`
- L149: `public void AddItem(CharItem item)`
- L155: `public bool RemoveItem(string id)`
- L169: `public void EquipToSlot(int slot, CharItem item)`
- L179: `public void UnequipFromSlot(int slot)`

## .\systems\CharacterSheet\CharacterSheetPanel.cs
- L12: `public partial class CharacterSheetPanel : Control`
- L14: `public enum Face { Combined, Inventory, Sheet }`
- L21: `public Face CurrentFace { get; private set; }`
- L22: `public bool IsOpen { get; private set; }`
- L27: `public static CharacterSheetPanel Create()`
- L36: `private void BuildUi()`
- L72: `private Button MakeTab(string text, Face face)`
- L79: `public void Open(Face face)`
- L87: `public void Close()`
- L94: `public void Toggle(Face face)`
- L102: `private void SetFace(Face face)`
- L108: `private void RebuildContent()`
- L135: `private void AddSection(string title, string body)`
- L142: `private void AddSection(string title, Control content)`
- L150: `private static string StatsText(CharacterSheetData sheet)`
- L158: `private static string TagsText(CharacterSheetData sheet)`
- L168: `private static Control InventoryButtons(CharacterSheetData sheet)`
- L190: `private static Control PaperDollButtons(CharacterSheetData sheet)`
- L210: `private static int FirstEmptySlot(CharacterSheetData sheet)`

## .\systems\CharacterSheet\ModifierSources.cs
- L15: `public sealed class EquippedModuleSource : IModifierSource`
- L21: `public void SetModules(IEnumerable<CharItem> modules)`
- L28: `public IEnumerable<string> GrantedTags`
- L41: `public IEnumerable<StatModifier> GetModifiers(TagContext context)`
- L48: `public IEnumerable<string> GetGrantedAbilityIds(TagContext context)`
- L59: `public sealed class ZoneWeaveSource : IModifierSource`
- L67: `public IEnumerable<string> GrantedTags`
- L76: `public IEnumerable<StatModifier> GetModifiers(TagContext context)`
- L83: `public IEnumerable<string> GetGrantedAbilityIds(TagContext context)`
- L91: `public sealed class DialogueTagSource : IModifierSource`
- L97: `public void AddTag(string tag)`
- L105: `public IEnumerable<StatModifier> GetModifiers(TagContext context)`
- L111: `public IEnumerable<string> GetGrantedAbilityIds(TagContext context)`
- L121: `public static class WeaveSynthesis`
- L126: `private static readonly Rule[] Rules =`
- L139: `public static IEnumerable<string> ResolveAbilities(TagContext context)`
- L147: `public static IEnumerable<StatModifier> ResolveModifiers(TagContext context)`
- L154: `private static bool AllTagsPresent(TagContext context, IReadOnlyList<string> requires)`

## .\systems\CharacterSheet\StatPipeline.cs
- L12: `public enum ModOp { Flat, PercentAdd, PercentMult, Override }`
- L18: `public sealed class TagContext`
- L24: `public void Add(string tag)`
- L30: `public void AddRange(IEnumerable<string> tags)`
- L44: `public interface IModifierSource`
- L56: `public static class SheetMath`
- L58: `public static Dictionary<string, float> Evaluate(`
- L72: `public static Dictionary<string, float> Evaluate(`

## .\systems\Entities\CraftingBench.cs
- L10: `public sealed class CraftRecipe`
- L18: `public System.Func<CharItem> OutputFactory { get; set; }`
- L26: `public sealed class CraftingBench`
- L34: `public bool CanCraft(string recipeId, System.Func<string, int> itemCount)`
- L48: `public CharItem Craft(string recipeId, System.Func<string, int> itemCount, System.Action<string> consume)`

## .\systems\Entities\GameEntity.cs
- L8: `public enum EntityKind`
- L24: `public sealed class GameEntity`
- L26: `public string Id { get; set; }`
- L27: `public string DisplayName { get; set; }`
- L28: `public EntityKind Kind { get; set; }`
- L31: `public int? NetSeat { get; set; }`
- L36: `public GameEntity(string id, string displayName, EntityKind kind)`
- L44: `public static GameEntity CreateNetPlayer(int seat, string name) =>`

## .\systems\Entities\PlayerEntity.cs
- L16: `public partial class PlayerEntity : Node`
- L18: `public GameEntity Identity { get; private set; }`
- L21: `public CharacterBody3D Body { get; set; }`
- L31: `public override void _Ready()`
- L44: `public int CountItem(string id)`
- L57: `public void GiveItem(CharItem item)`
- L67: `public CharItem Craft(string recipeId)`
- L80: `public void PlayMusic(string streamPath)`
- L98: `public void Jump()`

## .\systems\Entities\YouEntity.cs
- L15: `public partial class YouEntity : Node3D`
- L17: `public GameEntity Identity { get; private set; }`
- L25: `public override void _Ready()`
- L55: `public void Become(GameEntity identity)`
- L65: `public void Say(string line)`
- L73: `public void GrantTag(string tag)`
- L82: `private static StandardMaterial3D CreateGlowMaterial()`

## .\systems\SpitefulCartography\CartographerMath.cs
- L9: `public static class CartographerMath`

## .\systems\SpitefulCartography\LithoForgeBasalt.cs
- L9: `public enum CoarseNeighborFlags`
- L22: `public static class LithoForgeBasalt`
- L24: `public struct ChunkData`
- L39: `public static ChunkData Forge(int seed, int gridSize, float cellSize, float padRadius = 0f)`
- L72: `static void StitchBorders(float[,] heights, int vertsPerSide, CoarseNeighborFlags coarseEdges)`

## .\systems\SpitefulCartography\PainterAdeptRydia.cs
- L9: `public static class PainterAdeptRydia`
- L15: `private static Shader GetBiomeShader()`
- L28: `public static ShaderMaterial CreateBiomeMaterial(int seed)`
- L42: `public static void ApplyBiomeColor(GeometryInstance3D geometry, int seed)`

## .\systems\SpitefulCartography\PixelPaletteForge.cs
- L12: `public static class PixelPaletteForge`
- L14: `public enum StyleProfile { Zelda, SF2Anime }`
- L16: `public struct PaletteData`
- L20: `public Color[] Colors; // 16 colors`
- L21: `public ImageTexture Texture;   // 4x4 RGBA8, ready to hand to a shader`
- L29: `public static PaletteData ForZone(int worldSeed, string zoneId)`
- L39: `public static PaletteData ForSeed(int seed)`
- L58: `public static Color Quantize(Color c, PaletteData data)`
- L79: `private static Color[] BuildColors(StyleProfile profile, int seed)`
- L93: `private static Color[] ZeldaPalette(RandomNumberGenerator rng)`
- L124: `private static Color[] SF2AnimePalette(RandomNumberGenerator rng)`
- L155: `private static ImageTexture BuildTexture(Color[] colors)`
- L171: `private static float[] ToLab(Color c)`
- L186: `private static float SrgbToLinear(float v)`
- L191: `private static float LabF(float v)`

## .\systems\SpitefulCartography\SkylineScatter.cs
- L14: `public partial class SkylineScatter : Node3D`
- L16: `private struct ScatterSlot`
- L23: `[Export] public int PoolSize { get; set; } = 24;`
- L24: `[Export] public float SpawnRadius { get; set; } = 128f;`
- L25: `[Export] public float RecycleRadius { get; set; } = 256f;`
- L26: `[Export] public float ScatterCellSize { get; set; } = 32f;`
- L29: `public Node3D Target { get; set; }`
- L36: `public override void _Ready()`
- L74: `public override void _PhysicsProcess(double delta)`
- L100: `private void EnsureScatter(Vector2I cell)`
- L141: `private void ReleaseScatter(Vector2I cell)`
- L150: `private int GetFreeSlot()`
- L165: `private static StandardMaterial3D CreateBeaconMaterial(Color accent)`

## .\systems\SpitefulCartography\SpitefulCartographer.cs
- L14: `public partial class SpitefulCartographer : Node3D`
- L16: `[Export] public int ChunkGridSize { get; set; } = 32;`
- L17: `[Export] public float ChunkCellSize { get; set; } = 2.0f;`
- L19: `public struct ChunkPair`
- L34: `public Node3D Target { get; set; }`
- L41: `public override void _Ready()`
- L63: `public override void _PhysicsProcess(double delta)`
- L95: `private void EnsureChunk(Vector2I cell)`
- L111: `public void SpawnChunk(Vector2I cell, LithoForgeBasalt.ChunkData data)`
- L145: `public void RecycleChunk(Vector2I cell)`
- L157: `private ChunkPair GetOrCreatePair()`

## .\systems\SpitefulCartography\StarfieldSkybox.cs
- L11: `public partial class StarfieldSkybox : MeshInstance3D`
- L15: `[Export] public float Radius { get; set; } = 300f;`
- L16: `[Export] public float DriftDegreesPerSecond { get; set; } = 0.25f;`
- L22: `public static StarfieldSkybox Create(int worldSeed, string zoneId)`
- L51: `public override void _Process(double delta)`

## .\systems\TerminalGui\TerminalUi.cs
- L9: `public static class TerminalUi`
- L24: `public static Theme GetTheme()`
- L103: `public static void ApplyTheme(Control root)`
- L117: `public static CanvasLayer AddCrtOverlay(Node parent)`

## .\systems\Tracery\BuiltInScripts.cs
- L9: `public static class BuiltInScripts`
- L12: `public static StoryNode LoadingIntro()`
- L24: `private static StoryNode BuildGrid(string[][] pools, int level = 0)`

## .\systems\Tracery\StoryNode.cs
- L9: `public sealed class StoryNode`
- L21: `public float[] Weights { get; set; }`
- L35: `public StoryNode AddChild(StoryNode child, float weight = 1f)`
- L42: `public StoryNode Requires(string flag)`
- L49: `public StoryNode OnVisit(StoryAction action)`
- L60: `public sealed record StoryAction(string Type, string Payload)`

## .\systems\Tracery\TracerySeedRegistry.cs
- L9: `public static class TracerySeedRegistry`
- L15: `public static int Derive(int worldSeed, string purpose)`

## .\systems\Tracery\TracerySimulator.cs
- L14: `public sealed class TracerySimulator`
- L20: `public static List<string> Resolve(StoryNode root, int seed, Dictionary<string, string>? blackboard = null, Action<StoryAction>? onAction = null)`
- L32: `private static void ResolveNode(StoryNode node, Random rng, Dictionary<string, string> blackboard, Action<StoryAction>? onAction, int depth, List<string> lines)`
- L54: `private static bool FlagsSatisfied(List<string> required, Dictionary<string, string> blackboard)`
- L62: `private static IEnumerable<StoryNode> PickBranches(StoryNode node, Random rng, Dictionary<string, string> blackboard)`
- L99: `private static float SumWeights(StoryNode parent, List<StoryNode> open)`
- L107: `private static float WeightFor(StoryNode parent, StoryNode child)`
- L116: `private static string Substitute(string text, IReadOnlyDictionary<string, string> context)`

## .\systems\WorldBoot\LandingNarrative.cs
- L11: `public static class LandingNarrative`
- L16: `private static readonly string[][] SnippetPools = new[]`
- L24: `public static List<string> ResolveLandingLines(int storySeed)`

## .\systems\WorldBoot\StarfallIntro.cs
- L9: `public static class StarfallIntro`
- L11: `public static void Run(Node parent, MeshInstance3D ship, Vector3 start, Vector3 end, float duration, System.Action onLanded)`

## .\systems\WorldBoot\ZoneMarker.cs
- L9: `public partial class ZoneMarker : Area3D`
- L11: `[Export] public string MarkerKind { get; set; } = "zone_exit";`
- L17: `public override void _Ready()`
- L38: `private void OnBodyEntered(Node3D body)`

## .\systems\Zones\Zone.cs
- L12: `public sealed class Zone`
- L24: `public int Seed { get; set; }`
- L27: `public string? ParentId { get; set; }`
- L30: `public float X { get; set; }`
- L31: `public float Y { get; set; }`
- L32: `public float Z { get; set; }`
- L35: `public NarrativeTag PrimaryTag { get; set; }`
- L38: `public float Radius { get; set; }`
- L43: `public Zone(string id, string name, int seed, float x = 0, float y = 0, float z = 0)`
