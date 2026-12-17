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
- L17: `public override void _Ready()`
- L23: `public void SaveSettings()`
- L42: `private void LoadSettings()`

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

## .\scripts\Bootstrap.cs
- L4: `public partial class bootstrap : Node`
- L7: `public override void _Ready()`
- L12: `public override void _Process(double delta)`

## .\scripts\CreditsScreen.cs
- L3: `public partial class CreditsScreen : Control`
- L7: `public override void _Ready()`
- L14: `private void OnBackPressed()`

## .\scripts\Game.cs
- L13: `public partial class Game : Node3D`
- L27: `private enum StarfallState { Orbit, Intro, Handoff, Gameplay }`
- L31: `private bool _lookOnly;   // middle-mouse held: camera rotates, pilot holds position`
- L32: `private bool _lookMove;  // right-mouse held: look AND the pilot advances where you point`
- L41: `private static readonly Vector3 ShipDropEndBase = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y`
- L52: `private static Vector3 ShipDropEnd = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y`
- L55: `private static readonly Vector3 AvatarSpawnOffset = new(3f, 24.0f, 2f); // +2.5f clearance like intro camera`
- L58: `private float GetTerrainHeightAt(float x, float z)`
- L72: `private void SetupCameraAnchors()`
- L95: `private const float OrbitDuration = 24.0f; // Slow, high vulture circle`
- L113: `private static readonly string[] GmStatusMessages = {`
- L125: `public static void BootWorld()`
- L133: `public override void _Ready()`
- L207: `private void Ready_StarfallSetup()`
- L268: `private void PlaceMarker(string name, string kind, Vector3 position)`
- L276: `private void OnShipLanded()`
- L300: `private void StartHandoffTween()`
- L315: `private void FinishHandoff()`
- L347: `private void DeliverGmStatusMessage()`
- L355: `private float SmoothStep(float t)`
- L360: `private void OnGmSpoke(string line)`
- L368: `private void SetStreamTarget(Node3D target)`
- L376: `private void OnInteractPressed()`
- L388: `private void OnMarkerEntered(Node3D body)`
- L397: `public override void _Process(double delta)`
- L405: `private void UpdateStarfallSequence(float delta)`
- L433: `private void UpdateOrbit(float delta)`
- L469: `private void UpdateStarfallIntro(float delta)`
- L524: `private void UpdateStarfallHandoff(float delta)`
- L529: `private void UpdateGameplayCamera(float delta)`
- L566: `private void OnResumePressed()`
- L571: `private void OnSavePressed()`
- L577: `private void OnSettingsPressed()`
- L582: `private void OnMainMenuPressed()`
- L587: `private void OnQuitPressed()`
- L592: `public override void _UnhandledInput(InputEvent @event)`
- L656: `private void TogglePause()`
- L665: `private void SetPause(bool paused)`
- L671: `public void LogCameraState()`
- L691: `public void OnNewGame()`
- L711: `private void SpawnInitialChunks()`
- L756: `private void StartOrbitSequence()`
- L764: `private void SpawnShip()`
- L783: `private void LockCameraToShip()`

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
- L10: `[Export] public float MinPitchDegrees = -75f;`
- L11: `[Export] public float MaxPitchDegrees = 65f;`
- L12: `[Export] public float MinZoom = 1.2f;`
- L13: `[Export] public float MaxZoom = 14.0f;`
- L14: `[Export] public float ZoomStep = 1.0f;`
- L15: `[Export] public float ZoomLerpSpeed = 12.0f;`
- L25: `public override void _Ready()`
- L34: `public override void _UnhandledInput(InputEvent @event)`
- L65: `public override void _Process(double delta)`

## .\scripts\MmoPlayerController.cs
- L3: `public partial class MmoPlayerController : CharacterBody3D`
- L5: `[Export] public MmoPlayerCameraRig CameraRig;`
- L8: `[Export] public float RunSpeed = 7.5f;`
- L9: `[Export] public float BackpedalMultiplier = 0.55f;`
- L10: `[Export] public float KeyboardTurnSpeed = 2.6f; // Radians/sec when turning with A/D`
- L11: `[Export] public float JumpVelocity = 8.5f;`
- L15: `public override void _PhysicsProcess(double delta)`

## .\scripts\PlayerAvatar.cs
- L3: `public partial class PlayerAvatar : CharacterBody3D`
- L5: `[Export] public float MoveSpeed { get; set; } = 6f;`
- L6: `[Export] public float JumpVelocity { get; set; } = 5.5f;`
- L11: `public bool InputLocked { get; set; }`
- L15: `public Vector3 MouseWish { get; set; }`
- L17: `public override void _Ready()`
- L34: `public override void _PhysicsProcess(double delta)`
- L69: `private Vector3 CameraForward()`
- L75: `private Vector3 CameraRight()`

## .\scripts\SettingsMenu.cs
- L3: `public partial class SettingsMenu : Control`
- L11: `public override void _Ready()`
- L46: `private void OnMasterChanged(double value)`
- L52: `private void OnMusicChanged(double value)`
- L58: `private void OnSfxChanged(double value)`
- L64: `private void OnUiChanged(double value)`
- L70: `private void ApplyAndSave()`
- L77: `private void OnBackPressed()`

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
- L12: `public static class LithoForgeBasalt`
- L14: `public struct ChunkData`
- L29: `public static ChunkData Forge(int seed, int gridSize, float cellSize, float padRadius = 0f)`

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
- L23: `[Export] public int PoolSize { get; set; } = 12;`
- L24: `[Export] public float SpawnRadius { get; set; } = 80f;`
- L25: `[Export] public float RecycleRadius { get; set; } = 110f;`
- L26: `[Export] public float ScatterCellSize { get; set; } = 16f;`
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
