# C# Repo Map


## .\autoloads\AudioManager.cs
- L3: `public partial class AudioManager : Node`
- L15: `public override void _Ready()`
- L26: `public void ApplyVolumes(float master, float music, float sfx, float ui)`
- L34: `public void SetBusVolume(string busName, float linear)`
- L42: `public void PlayMenuMusic()`
- L48: `private void EnsureBuses()`

## .\autoloads\Constellation.cs
- L10: `public readonly struct ConstellationResult<T>`
- L12: `public bool Ok { get; }`
- L13: `public T Value { get; }`
- L14: `public bool TimedOut { get; }`
- L15: `public string Error { get; }`
- L17: `private ConstellationResult(bool ok, T value, bool timedOut, string error)`
- L26: `public static ConstellationResult<T> Timeout(string topic, int timeoutMs) =>`
- L34: `public sealed record ConstellationCapability(`
- L50: `public partial class Constellation : Node`
- L80: `public static Constellation Instance =>`
- L83: `public override void _Ready()`
- L88: `public override void _ExitTree()`
- L104: `public void RegisterHandler<TRequest, TResponse>(`
- L119: `public void RegisterHandler<TResponse>(`
- L131: `public void RegisterAsyncHandler<TRequest, TResponse>(`
- L151: `public void RegisterAsyncHandler<TResponse>(`
- L163: `public void RegisterVariantHandler(`
- L177: `public bool UnregisterHandler(string topic)`
- L193: `public bool TryRequest<TRequest, TResponse>(string topic, TRequest request, out TResponse response)`
- L228: `public bool TryRequest<TResponse>(string topic, out TResponse response) =>`
- L231: `public TResponse Request<TRequest, TResponse>(string topic, TRequest request, TResponse fallback = default) =>`
- L234: `public TResponse Request<TResponse>(string topic, TResponse fallback = default) =>`
- L241: `public async Task<ConstellationResult<TResponse>> RequestAsync<TRequest, TResponse>(`
- L292: `public Task<ConstellationResult<TResponse>> RequestAsync<TResponse>(`
- L302: `public Variant RequestVariant(string topic, Variant request = default)`
- L333: `public ConstellationCapability GetCapability(string topic) =>`

## .\autoloads\SaveManager.cs
- L7: `public partial class SaveManager : Node`
- L35: `public static SaveManager Instance =>`
- L41: `public override void _Ready()`
- L48: `private void RegisterCapabilities()`
- L88: `public Godot.Collections.Array GetUnlockedBootKeys()`
- L97: `public bool AddUnlockedBootKey(string entitlementId)`
- L121: `private Godot.Collections.Dictionary LoadProfileRaw()`
- L137: `public string GetMostRecentSlotId()`
- L143: `public List<SaveSlotMetadata> ListSlots()`
- L198: `public void NewGame()`
- L225: `public void SaveProgress(float playtimeSeconds)`
- L235: `public void SaveSlot(`
- L286: `public bool LoadSlot(string slotId)`
- L307: `public bool DeleteSlot(string slotId)`
- L333: `public string GetSelectedShipCodename()`
- L340: `public void SetSelectedShipCodename(string codename)`
- L355: `private static void EnsureSavesDirectory()`
- L362: `private static void EnsureSaveDefaults(Godot.Collections.Dictionary save)`
- L374: `private static Godot.Collections.Dictionary LoadSlotRaw(string slotId)`
- L381: `private static (Godot.Collections.Dictionary Data, bool UsedBackup) LoadJsonWithBackup(string path)`
- L393: `private static bool TryReadJsonDict(string path, out Godot.Collections.Dictionary result)`
- L415: `private static void WriteAtomic(string path, Godot.Collections.Dictionary data)`
- L448: `private static string ReadString(Godot.Collections.Dictionary d, string key, string fallback) =>`
- L451: `private static int ReadInt(Godot.Collections.Dictionary d, string key, int fallback) =>`
- L454: `private static float ReadFloat(Godot.Collections.Dictionary d, string key, float fallback) =>`
- L457: `private static double ReadDouble(Godot.Collections.Dictionary d, string key, double fallback) =>`

## .\autoloads\SceneManager.cs
- L5: `public partial class SceneManager : Node`
- L26: `public override void _Ready()`
- L44: `private void RegisterCapabilities()`
- L56: `public void GoTo(string scenePath)`
- L61: `public void GoTo(string scenePath, float fadeSeconds)`
- L84: `public void GoBack()`
- L94: `private void FadeOut(float seconds, System.Action onDone)`
- L102: `private void FadeIn(float seconds)`

## .\autoloads\SettingsManager.cs
- L3: `public partial class SettingsManager : Node`
- L23: `public override void _Ready()`
- L30: `private void RegisterCapabilities()`
- L53: `public void SaveSettings()`
- L78: `private void LoadSettings()`

## .\autoloads\StarLight.cs
- L12: `public partial class StarLight : Node`
- L31: `public override void _Ready()`
- L36: `public void Subscribe<T>(string topic, Action<T> handler)`
- L47: `public void Unsubscribe<T>(string topic, Action<T> handler)`
- L53: `public void Publish<T>(string topic, T payload)`
- L65: `public void PublishZoneChanged(string zoneId, Godot.Collections.Array<string> tags, string description, int seed)`

## .\autoloads\WorldBlackboard.cs
- L12: `public partial class WorldBlackboard : Node`
- L16: `public static WorldBlackboard Instance =>`
- L22: `public override void _Ready()`
- L28: `private void RegisterCapabilities()`
- L58: `public void SetFlag(string key, string value)`
- L65: `public string GetFlag(string key, string fallback = "") =>`

## .\autoloads\ZoneManager.cs
- L15: `public partial class ZoneManager : Node3D`
- L24: `public Zone CurrentZone { get; private set; }`
- L27: `[Signal] public delegate void ActiveZoneChangedEventHandler(`
- L34: `[Export] public NodePath StarlightBusPath { get; set; } = "/root/StarLight";`
- L35: `[Export] public NodePath DungeonRoomManagerPath { get; set; } = "/root/Main/DungeonRoomManager";`
- L44: `public static AetherWeaveRegistry AetherWeave { get; set; }`
- L52: `public override void _Ready()`
- L67: `private void ValidateBusWiringAndBroadcastInitial()`
- L97: `private void RegisterCapabilities()`
- L122: `public void UpdatePlayerPosition(Vector3 worldPos)`
- L158: `public void OnActiveZoneChanged(Zone? newZone)`
- L181: `// 1. Emit Godot [Signal] for direct node subscribers`
- L216: `public Zone GetStartingPlanetZone()`
- L231: `public Zone GenerateNextZone(string kind, float directionX, float directionY, float directionZ)`

## .\heliotrope_enterprise\Program.cs
- L7: `class Program`
- L9: `static async Task Main(string[] args)`

## .\heliotrope_enterprise\content_engine\ActionRequest.cs
- L11: `public record ActionRequest(`
- L27: `public interface IActionable`

## .\heliotrope_enterprise\content_engine\ContentEngine.cs
- L14: `public class ContentEngine`
- L19: `public ContentEngine(ResonanceKernel kernel)`
- L29: `public async Task<bool> ProcessRequest(ActionRequest request)`
- L59: `public async Task<List<string>> GetActiveDesiresAsync(Guid entityId)`
- L66: `private async Task<bool> ExecuteAction(ActionRequest request)`
- L85: `private async Task<bool> HandleStateUpdate(ActionRequest request)`
- L95: `private async Task<bool> HandleLogExport(ActionRequest request)`

## .\heliotrope_enterprise\content_engine\Entity.cs
- L10: `public class Entity`
- L12: `public Guid Id { get; init; }`
- L13: `public string Name { get; init; }`
- L16: `public Entity(string name)`
- L25: `public async Task<string> PulseAsync(ContentEngine engine)`

## .\heliotrope_enterprise\ledger\KernelLogger.cs
- L9: `public class KernelLogger`
- L14: `public KernelLogger(string logPath)`
- L24: `public void RecordPulse(SystemPulse pulse)`

## .\heliotrope_enterprise\ledger\ManifestManager.cs
- L9: `public class ManifestManager`
- L13: `public ManifestManager(string manifestPath)`
- L18: `public void UpdateManifest(string systemName, SystemStatus status, string version)`

## .\heliotrope_enterprise\resonance\EnterpriseOrchestrator.cs
- L15: `public class SystemMonitor`
- L20: `public SystemMonitor(ResonanceKernel kernel)`
- L29: `public async Task RunDiagnostic()`
- L47: `public class EnterpriseOrchestrator`
- L54: `public EnterpriseOrchestrator(string logPath)`
- L78: `public async Task BootSequence()`

## .\heliotrope_enterprise\resonance\Kernel.cs
- L10: `public class ResonanceKernel`
- L16: `public ResonanceKernel(string logPath, WorldState worldState)`
- L32: `public async Task ExecutePulse(string componentId, string action, string data, SystemStatus status, string intent = null)`
- L71: `private async Task<bool> ValidateIntentAsync(string intent)`
- L80: `public void RegisterSystem(string systemName, SystemStatus initialStatus)`
- L94: `public void Shutdown()`

## .\heliotrope_enterprise\resonance\StateStore.cs
- L12: `public class StateStore`
- L18: `public StateStore(ResonanceKernel kernel)`
- L34: `public T Get<T>(string key, T defaultValue = default)`
- L46: `public void Set(string key, object value)`
- L58: `public IDictionary<string, object> GetAll()`

## .\heliotrope_enterprise\resonance\WorldState.cs
- L12: `public class Entity`
- L14: `public string Id { get; set; }`
- L15: `public string Name { get; set; }`
- L16: `public float Resonance { get; set; }`
- L17: `public float Energy { get; set; }`
- L18: `public Dictionary<string, string> Metadata { get; set; }`
- L20: `public Entity(string id, string name)`
- L33: `public class WorldState`
- L39: `public WorldState(ResonanceKernel kernel)`
- L49: `public void RegisterEntity(Entity entity)`
- L56: `public Entity GetEntity(string id)`
- L62: `public void UpdateEntity(string id, Action<Entity> updateAction)`

## .\heliotrope_enterprise\shared\CoreTypes.cs
- L5: `public enum SystemStatus { Initializing, Active, Warning, Critical, Offline }`
- L7: `public record SystemPulse(`

## .\heliotrope_enterprise\shared\Journal.cs
- L8: `public class Journal`
- L12: `public Journal(string journalPath)`
- L17: `public async Task LogActionAsync(string agentId, string action, string status, string notes = "")`
- L25: `public async Task UpdateSystemStatusAsync(string status, string notes = "")`

## .\scripts\Bootstrap.cs
- L4: `public partial class Bootstrap : Node`
- L7: `public override void _Ready()`
- L12: `public override void _Process(double delta)`

## .\scripts\CreditsScreen.cs
- L3: `public partial class CreditsScreen : Control`
- L7: `public override void _Ready()`
- L14: `private void OnBackPressed()`

## .\scripts\Game.cs
- L15: `public partial class Game : Node3D`
- L32: `public enum StarfallState { Orbit, Intro, Handoff, Gameplay }`
- L36: `public bool _lookOnly;   // middle-mouse held: camera rotates, pilot holds position`
- L37: `public bool _lookMove;  // right-mouse held: look AND the pilot advances where you point`
- L42: `public static readonly Vector3 ShipDropEndBase = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y`
- L53: `public static Vector3 ShipDropEnd = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y`
- L56: `public static readonly Vector3 AvatarSpawnOffset = new(3f, 24.0f, 2f); // +2.5f clearance like intro camera`
- L59: `public float GetTerrainHeightAt(float x, float z)`
- L73: `public void SetupCameraAnchors()`
- L95: `public const float OrbitDuration = 9.0f; // Slow, high vulture circle`
- L113: `public static readonly string[] GmStatusMessages = {`
- L119: `public static readonly string[] GmInteractFallbacks = {`
- L136: `public static void BootWorld()`
- L150: `public override void _Ready()`
- L246: `public void Ready_StarfallSetup()`
- L331: `public void PlaceMarker(string name, string kind, Vector3 position)`
- L339: `public void OnShipLanded()`
- L381: `public void StartHandoffTween()`
- L399: `public void FinishHandoff()`
- L434: `public void DeliverGmStatusMessage()`
- L441: `public float SmoothStep(float t)`
- L446: `public void OnGmSpoke(string line)`
- L453: `public void SetStreamTarget(Node3D target)`
- L461: `public void OnInteractPressed()`
- L490: `public void OnKeyTabPressed()`
- L536: `private List<ITargetable> GetTargetsInRange(float range)`
- L552: `public void OnMarkerEntered(Node3D marker)`
- L563: `public override void _Process(double delta)`
- L571: `public void UpdateStarfallSequence(float delta)`
- L602: `public void UpdateOrbit(float delta)`
- L631: `public void UpdateStarfallIntro(float delta)`
- L683: `public void UpdateStarfallHandoff(float delta)`
- L688: `public void UpdateGameplayCamera(float delta)`
- L697: `public void OnResumePressed()`
- L702: `public void OnSavePressed()`
- L724: `private void ApplyActiveSave()`
- L771: `private void OnEscapeWhenPaused()`
- L779: `public void OnSettingsPressed()`
- L806: `public void OnMainMenuPressed()`
- L812: `public void OnQuitPressed()`
- L817: `public override void _UnhandledInput(InputEvent @event)`
- L879: `private void TogglePause()`
- L887: `private void SetPause(bool paused)`
- L904: `public void LogCameraState()`
- L923: `public void OnNewGame()`
- L945: `private void SpawnInitialChunks()`
- L1004: `private void SetupMonsters()`
- L1077: `private void OnBattleEncounterFinished(EncounterResult result)`
- L1093: `private void StartOrbitSequence()`
- L1100: `private void SpawnShip()`
- L1119: `private void LockCameraToShip()`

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

## .\scripts\LoadGamePanel.cs
- L10: `public partial class LoadGamePanel : Control`
- L12: `[Export] public PackedScene SaveSlotItemScene { get; set; }`
- L13: `[Export] private VBoxContainer _slotListContainer;`
- L14: `[Export] private Label _emptyLabel;`
- L15: `[Export] private Button _backButton;`
- L17: `public bool IsModalOverlay { get; set; }`
- L20: `public override void _Ready()`
- L36: `public override void _UnhandledInput(InputEvent @event)`
- L45: `public void RefreshSlots()`
- L74: `private void OnLoadRequested(string slotId)`
- L86: `private void OnDeleteRequested(string slotId)`
- L92: `private void OnBackPressed()`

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
- L16: `public override void _Ready()`
- L40: `private void UpdateContinueState()`
- L50: `private void OnNewGamePressed()`
- L57: `private void OnContinuePressed()`
- L70: `private void OnLoadGamePressed()`
- L93: `private void OnSettingsPressed()`
- L98: `private void OnCreditsPressed()`
- L103: `private void OnQuitPressed()`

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
- L16: `[Export] public float MaxZoom = 20.0f;`
- L17: `[Export] public float ZoomStep = 1.0f;`
- L18: `[Export] public float ZoomLerpSpeed = 12.0f;`
- L23: `public float Pitch { get => _pitch; set => _pitch = value; }`
- L31: `public bool IsGameplayActive`
- L47: `public bool InputLocked { get; set; }`
- L50: `public Camera3D Camera { get; private set; }`
- L53: `public override void _Ready()`
- L91: `public override void _ExitTree()`
- L99: `private void ApplySettingsFromManager()`
- L110: `public void ApplyCameraOffset()`
- L115: `public override void _UnhandledInput(InputEvent @event)`
- L149: `public override void _Process(double delta)`
- L165: `public void AddYaw(float deltaYaw)`

## .\scripts\MmoPlayerController.cs
- L5: `public partial class MmoPlayerController : CharacterBody3D`
- L7: `[Export] public MmoPlayerCameraRig CameraRig;`
- L10: `[Export] public float RunSpeed = 15.0f;`
- L11: `[Export] public float BackpedalMultiplier = 0.69f;`
- L12: `[Export] public float KeyboardTurnSpeed = 2.6f; // Radians/sec when turning with A/D`
- L13: `[Export] public float JumpVelocity = 25.0f;`
- L14: `[Export] public float CoyoteTime = 0.16f;`
- L15: `[Export] public int MaxAirJumps = 0;`
- L27: `public override void _Ready()`
- L42: `public override void _ExitTree()`
- L51: `public void SyncStatsFromSheet()`
- L70: `public override void _PhysicsProcess(double delta)`
- L158: `public override void _UnhandledInput(InputEvent @event)`
- L173: `public bool PlayerShoot(Vector3? directionOverride = null, ShotConfig configOverride = null) =>`
- L177: `public bool PlayerAltFire()`
- L184: `public bool PlayerGrenade()`

## .\scripts\PauseInputRelay.cs
- L8: `public partial class PauseInputRelay : Node`
- L10: `public Action EscapeWhenPaused { get; set; }`
- L12: `public override void _UnhandledInput(InputEvent @event)`

## .\scripts\PlayerAvatar.cs
- L6: `public partial class PlayerAvatar : CharacterBody3D`
- L8: `[Export] public float MoveSpeed { get; set; } = 13.8f;`
- L9: `[Export] public float JumpVelocity { get; set; } = 17.0f;`
- L10: `[Export] public float CoyoteTime { get; set; } = 0.16f;`
- L11: `[Export] public int MaxAirJumps { get; set; } = 0;`
- L22: `public bool InputLocked { get; set; }`
- L33: `public Vector3 MouseWish { get; set; }`
- L35: `public override void _Ready()`
- L77: `public override void _ExitTree()`
- L86: `public void SyncStatsFromSheet()`
- L105: `public override void _PhysicsProcess(double delta)`
- L164: `public override void _UnhandledInput(InputEvent @event)`
- L179: `public bool PlayerShoot(Vector3? directionOverride = null, ShotConfig configOverride = null) =>`
- L183: `public bool PlayerAltFire()`
- L190: `public bool PlayerGrenade()`
- L196: `private Vector3 CameraForward()`
- L202: `private Vector3 CameraRight()`

## .\scripts\SettingsMenu.cs
- L3: `public partial class SettingsMenu : Control`
- L16: `public bool IsModalOverlay { get; set; }`
- L19: `public override void _Ready()`
- L76: `private void OnMasterChanged(double value)`
- L82: `private void OnMusicChanged(double value)`
- L88: `private void OnSfxChanged(double value)`
- L94: `private void OnUiChanged(double value)`
- L100: `private void OnMouseSensitivityChanged(double value)`
- L106: `private void OnCameraOffsetXChanged(double value)`
- L112: `private void OnInvertMouseYToggled(bool pressed)`
- L118: `private void OnInvertMouseXToggled(bool pressed)`
- L124: `private static HSlider EnsureSliderRow(`
- L159: `private static CheckButton EnsureToggleRow(`
- L186: `private void ApplyAndSave()`
- L193: `public void CloseOverlay()`
- L199: `private void OnBackPressed()`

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

## .\systems\AetherExtraction\AetherExtractor.cs
- L9: `public partial class AetherExtractor : Node3D`
- L11: `[Export] public AetherCrystalSpawner CrystalSpawner;`
- L12: `[Export] public Node ExtractionToolReference; // Use a Node for the export to avoid GD0102`
- L18: `public override void _Ready()`
- L25: `public void StartExtraction()`
- L35: `public override void _Process(double delta)`
- L47: `private void CompleteExtraction()`

## .\systems\AetherWeave\AetherCrystalSpawner.cs
- L11: `public partial class AetherCrystalSpawner : Node3D`
- L16: `public MultiMeshInstance3D? CreateAnomalySpireCluster(`
- L71: `public static class ProceduralCrystalMesh`
- L76: `public static ArrayMesh CreateTetrahedron(float scale)`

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

## .\systems\AetherWeave\CosmicPole.cs
- L6: `public enum CosmicPole`

## .\systems\AetherWeave\Signature.cs
- L6: `public record Signature(`

## .\systems\AetherWeave\TerrestrialElement.cs
- L6: `public enum TerrestrialElement`

## .\systems\Bridge\IResonanceBridge.cs
- L6: `public interface IResonanceBridge`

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
- L49: `private void RegisterCapabilities()`
- L73: `private void SeedSheet()`
- L132: `public void GrantPrologueRelics()`
- L172: `public void StripPrologueRelics()`
- L186: `public void SyncZone()`
- L196: `public void AddStoryTag(string tag)`
- L205: `public int MaxAirJumps`
- L222: `private void Rebuild()`
- L254: `public void AddItem(CharItem item)`
- L260: `public bool RemoveItem(string id)`
- L274: `public void EquipToSlot(int slot, CharItem item)`
- L284: `public void UnequipFromSlot(int slot)`

## .\systems\CharacterSheet\CharacterSheetPanel.cs
- L15: `public partial class CharacterSheetPanel : Control`
- L17: `public enum Face { Combined, Inventory, Sheet }`
- L24: `public Face CurrentFace { get; private set; }`
- L25: `public bool IsOpen { get; private set; }`
- L30: `public static CharacterSheetPanel Create()`
- L39: `private void BuildUi()`
- L75: `private Button MakeTab(string text, Face face)`
- L82: `public void Open(Face face)`
- L90: `public void Close()`
- L99: `public void Toggle(Face face)`
- L107: `private void SetFace(Face face)`
- L116: `private Game FindGameNode()`
- L128: `private void RebuildContent()`
- L160: `private void AddExpandableInventory(CharacterSheetData sheet)`
- L182: `private void AddSection(string title, string body)`
- L189: `private void AddSection(string title, Control content)`
- L197: `private static string StatsText(CharacterSheetData sheet, GameEntity identity = null)`
- L234: `private static string TagsText(CharacterSheetData sheet)`
- L244: `private static Control InventoryButtons(CharacterSheetData sheet)`
- L266: `private static Control PaperDollButtons(CharacterSheetData sheet)`
- L286: `private static int FirstEmptySlot(CharacterSheetData sheet)`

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

## .\systems\Combat\BiomeEncounterRegistry.cs
- L9: `public partial class BiomeEncounterRegistry : Node`
- L18: `public bool IsLoaded { get; private set; }`
- L20: `public override void _Ready()`
- L26: `public void LoadRegistry(string resPath)`
- L89: `public bool TryGetArchetype(string archetypeId, out MonsterArchetypeDef archetype)`
- L98: `public List<MonsterArchetypeDef> RollEncounterGroup(string biomeId)`
- L157: `public List<TMonster> SpawnRolledEncounter<TMonster>(`
- L175: `public sealed class EncounterDatabaseDto`
- L184: `public sealed class MonsterArchetypeDef`
- L205: `public sealed class MonsterZoneDef`
- L243: `public Vector3 GetOffsetVector() =>`
- L246: `public Vector3 GetScaleVector() =>`
- L249: `public Color GetGodotColor() =>`
- L257: `public sealed class BiomeSpawnEntry`

## .\systems\Combat\BusterEmitter.cs
- L11: `public partial class BusterEmitter : Node`
- L13: `[Export] public float MuzzleForwardOffset { get; set; } = 0.85f;`
- L14: `[Export] public float MuzzleHeightOffset { get; set; } = 1.1f;`
- L17: `[Export] public float CooldownOverride { get; set; } = -1f;`
- L27: `public override void _Ready()`
- L32: `public override void _PhysicsProcess(double delta)`
- L38: `public void SetConfig(ShotConfig config)`
- L44: `public bool CanShoot(ShotConfig config = null)`
- L53: `public bool TryShoot(Vector3? directionOverride = null) =>`
- L59: `public bool TryShoot(ShotConfig config, Vector3? directionOverride = null)`
- L91: `private Vector3 ResolveAimDirection(Node3D owner, Vector3? directionOverride)`

## .\systems\Combat\BusterShot.cs
- L9: `public enum ShotKind`
- L21: `public interface IBusterTarget`
- L29: `public readonly record struct BusterHitContext(`
- L40: `public readonly record struct ShotFiredEvent(`
- L51: `public sealed class ShotConfig`
- L74: `public partial class BusterProjectile : Area3D`
- L85: `public void Initialize(`
- L104: `private void BuildVisualAndCollider()`
- L133: `public override void _PhysicsProcess(double delta)`
- L145: `private void OnBodyEntered(Node3D body)`
- L151: `private void OnAreaEntered(Area3D area)`
- L157: `private void HandleHit(Node3D target)`
- L178: `private void Finish()`

## .\systems\Combat\CombatNarrativeBridge.cs
- L7: `public partial class CombatNarrativeBridge : Node`
- L13: `private static readonly Dictionary<string, string[]> ReactionBarks = new()`
- L37: `public void BindToEncounter(CtbEncounterPrototype encounter, Action<string>? onBarkGenerated = null)`
- L52: `private static string ExpandTraceryBark(string tagId, string targetId)`

## .\systems\Combat\CtbEncounterPrototype.cs
- L11: `public partial class CtbEncounterPrototype : Node3D`
- L16: `private const string SampleEncounterJson = @"`
- L71: `private readonly HashSet<string> _worldFlags = new()`
- L77: `public class EncounterData`
- L83: `public class EnemyData`
- L87: `[JsonPropertyName("speed")] public int Speed { get; set; }`
- L88: `[JsonPropertyName("hp")] public int Hp { get; set; }`
- L93: `public class ZoneData`
- L101: `[JsonPropertyName("base_hit")] public int BaseHit { get; set; }`
- L102: `[JsonPropertyName("dmg_mult")] public float DmgMult { get; set; }`
- L112: `public class ActiveZone`
- L117: `public Color BaseColor { get; set; }`
- L120: `public int CurrentZoneHp { get; set; }`
- L121: `public bool IsBroken { get; set; }`
- L122: `public MagicSignature PrimedMagic { get; set; }`
- L125: `public class Combatant`
- L127: `public string Id { get; }`
- L128: `public string Name { get; }`
- L129: `public string Team { get; } // "party" or "enemy"`
- L130: `public int Speed { get; }`
- L131: `public int Hp { get; set; }`
- L132: `public int MaxHp { get; }`
- L133: `public HashSet<string> Tags { get; }`
- L134: `public float Av { get; set; } // Action Value (lower acts sooner)`
- L135: `public Node3D? RootEntity { get; set; }`
- L138: `public Combatant(string id, string name, string team, int speed, int hp, IEnumerable<string>? tags = null)`
- L150: `public void ResetTurn(float delayMult = 1.0f)`
- L156: `private class SimEntry`
- L159: `public float Av { get; set; }`
- L162: `private static List<Combatant> PredictTurnOrder(IEnumerable<Combatant> combatants, int steps = 6)`
- L208: `private Vector3 _savedCamPos = new(0, 11, 18); // Godot +Z points toward viewer`
- L223: `public bool EmbeddedInOverworld { get; set; }`
- L225: `public override void _Ready()`
- L241: `private void SetupLightingAndCamera()`
- L269: `private void SetupOverworld()`
- L292: `private void SetupBattleArena()`
- L316: `private void SetupHud()`
- L363: `private static Panel CreatePanel(Vector2 pos, Vector2 size, Color bgColor)`
- L377: `private static Label CreateLabel(string text, Vector2 pos, int fontSize, Color color)`
- L387: `private void LoadFromJson(string jsonStr)`
- L443: `private List<ActiveZone> GetActiveZones()`
- L455: `private async void AdvanceCtb()`
- L494: `private void UpdateCtbUi()`
- L506: `private void RefreshTargetUi()`
- L527: `private async void ExecutePlayerAttack()`
- L556: `private async void BlinkZone(ActiveZone zone, float duration)`
- L565: `private void TriggerCameraShake(float duration, float magnitude)`
- L571: `private readonly List<SkillData> _partySkills = new()`
- L586: `public void StartEncounter(EncounterRequest request)`
- L609: `private async void EnterBattleFromRequest(EncounterRequest request)`
- L679: `private async void EnterBattle()`
- L694: `private void ExitBattle()`
- L733: `public override void _Process(double delta)`
- L761: `public override void _UnhandledInput(InputEvent @event)`

## .\systems\Combat\ElementalReactionSystem.cs
- L8: `public enum CosmicPole`
- L20: `public enum TerrestrialElement`
- L29: `public enum HybridReaction`
- L84: `public struct MagicSignature`
- L86: `[JsonPropertyName("cosmic")] public CosmicPole Cosmic { get; set; }`
- L87: `[JsonPropertyName("element")] public TerrestrialElement Element { get; set; }`
- L88: `[JsonPropertyName("is_healing")] public bool IsHealingIntent { get; set; }`
- L90: `public MagicSignature(`
- L103: `public struct ReactionOutcome`
- L107: `public float ZoneBreakBonusMult; // Extra break damage to limbs/zones`
- L108: `public float CtbDelayBonus;      // Extra Action Value (AV) pushback on enemy`
- L112: `public string NarrativeTagId;    // Hook for AetherWeave & Tracery`
- L115: `public static class ElementalReactionSystem`
- L117: `private static readonly Dictionary<(TerrestrialElement, TerrestrialElement), HybridReaction> ElementCombos = new()`
- L138: `private static readonly Dictionary<(CosmicPole, TerrestrialElement), HybridReaction> Infusions = new()`
- L177: `public static ReactionOutcome ResolveHit(`
- L266: `private static bool IsPair(CosmicPole a, CosmicPole b, CosmicPole p1, CosmicPole p2)`
- L268: `private static void ApplyElementComboBonuses(ref ReactionOutcome outcome, HybridReaction combo, bool isConductive)`

## .\systems\Combat\EncounterRequest.cs
- L9: `public sealed class EncounterRequest`
- L12: `public bool IsAmbush { get; set; }`

## .\systems\Combat\EncounterResult.cs
- L10: `public sealed class EncounterResult`
- L16: `public bool Victory { get; set; }`

## .\systems\Combat\EncounterTriggerBridge.cs
- L16: `public partial class EncounterTriggerBridge : Node`
- L22: `[Export] public NodePath BattleSystemPath { get; set; } = new();`
- L25: `[Export] public float EncounterStepThreshold { get; set; } = 100.0f;`
- L79: `public override void _Ready()`
- L93: `public override void _ExitTree()`
- L109: `public void AccumulateSteps(float distanceMoved, float biomeDangerMultiplier, string biomeEncounterTableId)`
- L142: `public void TriggerNpcEncounter(Node3D monsterNpcNode, string enemyArchetypeId, bool isAmbush = false)`
- L166: `private void BuildAndLaunchRequest(`
- L217: `public void OnEncounterFinished(EncounterResult result)`

## .\systems\Combat\MonsterFactory.cs
- L16: `public class MonsterFactory`
- L22: `public class EnemyDatabase`
- L31: `public class BiomeSpawnEntry`
- L57: `public MonsterFactory(string jsonResPath = "res://data/enemies.json")`
- L67: `public void LoadFromDisk(string resPath)`
- L107: `public List<CtbEncounterPrototype.EnemyData> CreateEncounterGroup(string key, int dangerTier = 1)`
- L135: `private List<CtbEncounterPrototype.EnemyData> RollBiomeEncounter(List<BiomeSpawnEntry> entries, int dangerTier)`
- L169: `private static CtbEncounterPrototype.EnemyData CloneAndScaleEnemy(`
- L213: `private void RegisterBuiltInFallbacks()`

## .\systems\Combat\MonsterNpcPool.cs
- L12: `public partial class MonsterNpcPool : Node`
- L14: `[Export] public PackedScene? MonsterNpcScene { get; set; }`
- L15: `[Export] public int InitialPoolSize { get; set; } = 16;`
- L25: `public ShaderMaterial GetOrCreateEvolutionMaterial(string archetypeId, ZoneVisualContext zoneCtx)`
- L37: `public override void _Ready()`
- L45: `public void Prewarm(int count)`
- L58: `public OverworldMonsterNpc Acquire(`
- L87: `public void Release(OverworldMonsterNpc npc)`
- L102: `public void ReleaseAllForDungeon(string dungeonInstanceId)`
- L117: `private void ParkNode(OverworldMonsterNpc npc)`
- L125: `private OverworldMonsterNpc CreateNewInstance()`

## .\systems\Combat\OverworldMonsterNpc.cs
- L13: `public partial class OverworldMonsterNpc : CharacterBody3D, IBusterTarget`
- L15: `public enum AiBehaviorMode`
- L29: `[Export] public string ArchetypeId { get; set; } = "iron_sentinel";`
- L32: `[Export] public string EncounterGroupOverride { get; set; } = string.Empty;`
- L36: `[Export] public string DungeonInstanceId { get; set; } = string.Empty;`
- L39: `[Export] public string RoomId { get; set; } = string.Empty;`
- L42: `[Export] public bool PersistDefeat { get; set; } = true;`
- L45: `[Export] public string PersistentSpawnKey { get; set; } = string.Empty;`
- L48: `[Export] public AiBehaviorMode BehaviorMode { get; set; } = AiBehaviorMode.Wander;`
- L49: `[Export] public float PatrolSpeed { get; set; } = 2.4f;`
- L50: `[Export] public float ChaseSpeed { get; set; } = 4.6f;`
- L51: `[Export] public float AggroRadius { get; set; } = 8.5f;`
- L52: `[Export] public float LeashRadius { get; set; } = 18.0f;`
- L53: `[Export] public float WanderRadius { get; set; } = 5.0f;`
- L54: `[Export] public float ContactTriggerRadius { get; set; } = 1.35f;`
- L55: `[Export] public Vector3[] PatrolOffsets { get; set; } = Array.Empty<Vector3>();`
- L58: `[Export] public NodePath EncounterBridgePath { get; set; } = new();`
- L59: `[Export] public string PlayerGroupName { get; set; } = "player";`
- L81: `private bool _isRoomActive = true; // Toggled by dungeon room managers to sleep off-screen rooms`
- L87: `public override void _Ready()`
- L113: `public void InitializeSpawn(`
- L132: `public void ApplyEvolutionVisuals(`
- L156: `public void OnBusterHit(BusterHitContext hit)`
- L188: `private static MeshInstance3D? FindFirstMesh(Node root)`
- L202: `public void SetRoomActive(bool active)`
- L216: `public override void _PhysicsProcess(double delta)`
- L282: `private Vector3 ComputeChaseVelocity(Vector3 playerPos)`
- L289: `private Vector3 ComputeIdleOrPatrolVelocity(float dt)`
- L322: `private void PickNextWanderPoint()`
- L337: `private void BeginEncounterWithPlayer(Node3D player)`
- L378: `public async void ResetAfterRetreat(float graceSeconds = 2.5f)`

## .\systems\Combat\SkillData.cs
- L6: `public class SkillData`
- L34: `public MagicSignature Signature`
- L46: `public SkillData() { }`
- L48: `public SkillData(`

## .\systems\CreativeSeed\FrioFusionGlyphView.cs
- L11: `public partial class FrioFusionGlyphView : Control`
- L13: `[Export] public float SecondsPerStroke { get; set; } = 0.28f;`
- L14: `[Export] public float StrokeWidth { get; set; } = 4.0f;`
- L15: `[Export] public float GlyphPaddingRatio { get; set; } = 0.14f;`
- L16: `[Export] public bool AutoPlayOnBind { get; set; } = true;`
- L18: `[Export] public Color GeboColor   { get; set; } = new("#4FD1E8"); // Electric Cyan (container)`
- L19: `[Export] public Color KenazColor  { get; set; } = new("#F5B971"); // Lantern Amber (spark)`
- L20: `[Export] public Color IngwazColor { get; set; } = new("#F09CA5"); // Sparkler Rose (sealed vessel)`
- L30: `public override void _Ready()`
- L37: `public void BindSeed(FrioFusionSeed seed, bool instant = false)`
- L58: `public void Replay()`
- L67: `public override void _Process(double delta)`
- L88: `public override void _Draw()`
- L121: `private Color ResolveLayerColor(string layer) => layer switch`

## .\systems\CreativeSeed\FrioFusionSeed.cs
- L8: `public enum KenazStyle { SymmetricalDualTorch, DirectionalSpearhead }`
- L9: `public enum GestationState { Dormant, Incubating, Gestated, Manifested }`
- L12: `public enum GhostRuneFlags`
- L23: `public readonly record struct GeboExchange(`
- L34: `public readonly record struct KenazSpark(`
- L44: `public sealed record IngwazVessel(`
- L57: `public sealed class FrioFusionSeed`
- L62: `private static readonly string[] FluxPool =`
- L65: `public string SeedId { get; }`
- L66: `public GeboExchange Gebo { get; }`
- L67: `public KenazSpark Kenaz { get; }`
- L68: `public IngwazVessel Ingwaz { get; private set; }`
- L70: `private FrioFusionSeed(string seedId, GeboExchange gebo, KenazSpark kenaz, IngwazVessel ingwaz)`
- L82: `public static FrioFusionSeed Inscribe(`
- L150: `public static FrioFusionSeed CrossExchange(FrioFusionSeed a, FrioFusionSeed b, KenazStyle style = KenazStyle.SymmetricalDualTorch)`
- L160: `public bool TickGestation(float deltaSeconds, float chargeRate = 0.25f)`
- L179: `public (Vector2 From, Vector2 To, string Layer)[] GetRuneGlyphLines()`
- L212: `private static int DeriveHash(int seed, string purpose)`

## .\systems\CreativeSeed\ICreativeSeed.cs
- L4: `public enum VisualFidelityTier`
- L13: `public sealed record CreativeSeedDescriptor(`
- L23: `public interface ICreativeSeedGenerator`

## .\systems\Entities\CraftingBench.cs
- L10: `public sealed class CraftRecipe`
- L18: `public System.Func<CharItem> OutputFactory { get; set; }`
- L26: `public sealed class CraftingBench`
- L34: `public bool CanCraft(string recipeId, System.Func<string, int> itemCount)`
- L48: `public CharItem Craft(string recipeId, System.Func<string, int> itemCount, System.Action<string> consume)`

## .\systems\Entities\GameEntity.cs
- L11: `public enum EntityKind`
- L23: `public sealed class EntityStats`
- L31: `public int Str { get; set; } = 10;   // Strength`
- L32: `public int Dex { get; set; } = 10;   // Dexterity`
- L33: `public int Con { get; set; } = 10;   // Constitution (Vitality)`
- L35: `public int Int { get; set; } = 10;   // Intelligence (Mind)`
- L36: `public int Wis { get; set; } = 10;   // Wisdom (Mind)`
- L37: `public int Cha { get; set; } = 10;   // Charisma`
- L43: `public int Presence { get; set; } = 50;   // GM/authority aura`
- L44: `public int Luck { get; set; } = 5;       // Fortune dice roll bonus`
- L45: `public int Bravery { get; set; } = 25;    // Fear resistance, combat focus`
- L46: `public int Faith { get; set; } = 30;     // AetherWeave resonance`
- L49: `public int Hit { get; set; } = 80;       // Hit chance %`
- L50: `public int Crit { get; set; } = 15;      // Crit chance %`
- L63: `public sealed class GameEntity`
- L65: `public string Id { get; set; }`
- L66: `public string DisplayName { get; set; }`
- L67: `public EntityKind Kind { get; set; }`
- L70: `public int? NetSeat { get; set; }`
- L77: `public GameEntity(string id, string displayName, EntityKind kind)`
- L85: `public static GameEntity CreateNetPlayer(int seat, string name) =>`

## .\systems\Entities\ITargetable.cs
- L10: `public interface ITargetable`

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
- L15: `public partial class YouEntity : Node3D, ITargetable`
- L17: `public GameEntity Identity { get; private set; }`
- L31: `public override void _Ready()`
- L61: `public void InitializeBeaconHeight(float terrainY)`
- L71: `public void Become(GameEntity identity)`
- L81: `public void SayTopic(string topic, string fallbackLine)`
- L91: `public void Say(string line)`
- L99: `public void GrantTag(string tag)`
- L114: `private static StandardMaterial3D CreateGlowMaterial()`

## .\systems\Entitlements\BootKeyValidator.cs
- L30: `public enum BootKeyEntitlementType : byte`
- L37: `public sealed record BootKeyEntitlement(`
- L44: `public sealed record BootKeyValidationResult(`
- L49: `public interface IBootKeySigner`
- L54: `public interface IBootKeyVerifier`
- L59: `public sealed class BootKeyValidator : IBootKeySigner, IBootKeyVerifier`
- L66: `private const int SigByteLength = 5; // 40 bits -> 8 Base32 chars`
- L72: `private static readonly Dictionary<string, uint> CampaignTagToCode = new(StringComparer.OrdinalIgnoreCase)`
- L83: `public BootKeyValidator(byte[] hmacSecret)`
- L91: `public BootKeyValidator(string utf8Secret)`
- L96: `public string Mint(BootKeyEntitlementType type, ushort itemId, string campaignTag, byte version = SupportedVersion)`
- L116: `public BootKeyValidationResult Verify(string? token)`
- L167: `private void ComputeTruncatedHmac(ReadOnlySpan<byte> payload, Span<byte> destination5Bytes)`
- L178: `private static string Base32Encode(ReadOnlySpan<byte> data)`
- L200: `private static byte[]? Base32Decode(string input, int expectedByteLength)`
- L222: `private static Dictionary<uint, string> BuildReverseCampaignMap()`

## .\systems\Saves\SaveSlotItem.cs
- L6: `public partial class SaveSlotItem : PanelContainer`
- L8: `[Signal] public delegate void LoadRequestedEventHandler(string slotId);`
- L9: `[Signal] public delegate void DeleteRequestedEventHandler(string slotId);`
- L11: `[Export] private TextureRect? _thumbnail;`
- L12: `[Export] private Label? _titleLabel;`
- L13: `[Export] private Label? _metaLabel;`
- L14: `[Export] private Label? _badgeLabel;`
- L15: `[Export] private Button? _loadButton;`
- L16: `[Export] private Button? _deleteButton;`
- L20: `public override void _Ready()`
- L29: `public void Bind(SaveSlotMetadata meta)`
- L58: `private void LoadThumbnail(string? userPath)`

## .\systems\Saves\SaveSlotMetadata.cs
- L10: `public sealed class SaveSlotMetadata`
- L12: `public required string SlotId { get; init; }          // e.g., "autosave", "slot_01"`
- L13: `public required string DisplayTitle { get; init; }    // e.g., "KEEL-0 // Home World"`
- L14: `public required string ShipCodename { get; init; }    // Resolved via ShipAiFactory`
- L15: `public required string ZoneId { get; init; }          // e.g., "origin_planet"`
- L16: `public required string ZoneName { get; init; }        // e.g., "Home World"`
- L17: `public required int WorldSeed { get; init; }`
- L18: `public required int SchemaVersion { get; init; }`
- L19: `public required DateTime SavedAtUtc { get; init; }`
- L20: `public required TimeSpan PlayTime { get; init; }`
- L21: `public string? ThumbnailPath { get; init; }           // e.g., "user://saves/slot_01.png"`
- L22: `public bool IsAutoSave { get; init; }`
- L23: `public bool UsedBackupRecovery { get; init; }         // True if loaded from .bak`

## .\systems\Ships\ShipAiDefinition.cs
- L18: `public enum ShipAiOriginTag`
- L29: `public enum PrimitiveGeometryType`
- L41: `public sealed record ShipAiValidationError(`
- L51: `public sealed class ShipAiDefinition`
- L60: `public ShipAiOriginTag OriginTag { get; init; }`
- L72: `public string? CanonBookRef { get; init; }`
- L96: `public CreativeSeedDescriptor ToCreativeSeedDescriptor() => new(`
- L105: `public ZoneVisualContext ToZoneVisualContext() => new(`
- L112: `private static uint ComputeStableSeed(string codename, string assetPackId)`
- L132: `public sealed class Stage1PrimitiveSpec`
- L135: `public PrimitiveGeometryType GeometryType { get; init; }`
- L145: `public sealed class Stage2PixelSpec`
- L148: `public string? SpriteSheetPath { get; init; }`
- L151: `public uint? DeterministicSeed { get; init; }`
- L158: `public sealed class Stage3AnimeSpec`
- L168: `public sealed class AnchorOffset2D`
- L171: `public float X { get; init; }`
- L174: `public float Y { get; init; }`
- L178: `public sealed class ShipAiBaseStats`
- L180: `[JsonPropertyName("str")] public int Str { get; init; }`
- L181: `[JsonPropertyName("dex")] public int Dex { get; init; }`
- L182: `[JsonPropertyName("con")] public int Con { get; init; }`
- L183: `[JsonPropertyName("int")] public int Int { get; init; }`
- L184: `[JsonPropertyName("wis")] public int Wis { get; init; }`
- L185: `[JsonPropertyName("cha")] public int Cha { get; init; }`
- L186: `[JsonPropertyName("presence")] public int Presence { get; init; }`
- L187: `[JsonPropertyName("luck")] public int Luck { get; init; }`
- L188: `[JsonPropertyName("bravery")] public int Bravery { get; init; }`
- L189: `[JsonPropertyName("faith")] public int Faith { get; init; }`
- L195: `public sealed record CreativeSeedDescriptor(`
- L204: `public sealed record ZoneVisualContext(`
- L211: `internal sealed class ShipAiOriginTagConverter : JsonConverter<ShipAiOriginTag>`
- L213: `public override ShipAiOriginTag Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)`
- L225: `public override void Write(Utf8JsonWriter writer, ShipAiOriginTag value, JsonSerializerOptions options) =>`
- L235: `internal sealed class PrimitiveGeometryTypeConverter : JsonConverter<PrimitiveGeometryType>`
- L237: `public override PrimitiveGeometryType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)`
- L251: `public override void Write(Utf8JsonWriter writer, PrimitiveGeometryType value, JsonSerializerOptions options) =>`

## .\systems\Ships\ShipAiFactory.cs
- L18: `public sealed record ShipAiLoadResult(`
- L27: `public sealed class ShipAiFactory`
- L31: `private static readonly Regex SemVerRegex = new(`
- L35: `private static readonly Regex PackIdRegex = new(`
- L39: `private static readonly Regex CodenameRegex = new(`
- L43: `private static readonly Regex HookIdRegex = new(`
- L47: `private static readonly Regex HexColorRegex = new(`
- L51: `private static readonly Regex SpriteResRegex = new(`
- L55: `private static readonly Regex PortraitResRegex = new(`
- L59: `private static readonly JsonSerializerOptions StrictJsonOptions = new()`
- L76: `public static ShipAiLoadResult ParseAndValidate(string json)`
- L109: `public bool TryRegisterFromJson(string json, out IReadOnlyList<ShipAiValidationError> errors)`
- L139: `public ShipAiDefinition ResolveOrFallback(string? requestedCodename, out bool usedFallback)`
- L169: `public static ShipAiDefinition CreateBuiltInKeel0Fallback() => new()`
- L204: `private static void ValidateDefinition(ShipAiDefinition d, List<ShipAiValidationError> errors)`
- L266: `private static void RequireMatch(string value, Regex pattern, string path, string code, List<ShipAiValidationError> errors)`
- L272: `private static void RequireNonEmpty(string value, int maxLen, string path, List<ShipAiValidationError> errors)`
- L278: `private static void CheckRange(int value, int min, int max, string path, List<ShipAiValidationError> errors)`

## .\systems\Ships\ShipAssembler.cs
- L5: `public static class ShipAssembler`
- L7: `public static Node3D BuildHull(ShipConfig config, ZoneVisualContext? zoneCtx = null)`

## .\systems\Ships\ShipYard.cs
- L10: `public enum ShipPartSlot { Core, Wings, Prow, Utility, Pylon }`
- L14: `public sealed record ShipConfig(`
- L26: `public static class ShipYard`
- L28: `private static readonly string[] KnownFlux =`
- L32: `public static CreativeSeedDescriptor ToDescriptor(this FrioFusionSeed seed, EntityKind kind = EntityKind.Player) =>`
- L51: `public static ShipConfig BuildFromDescriptor(CreativeSeedDescriptor desc, int? worldSeedOverride = null)`
- L81: `public static ShipConfig InstallPart(ShipConfig ship, ShipPartSlot slot, CharItem partItem, string meshStyle = "upgraded")`

## .\systems\SpitefulCartography\AetherCrystalSpawner.cs
- L6: `public static class AetherCrystalSpawner`
- L12: `public static MultiMeshInstance3D? CreateAnomalySpireCluster(`

## .\systems\SpitefulCartography\CartographerMath.cs
- L10: `public static class CartographerMath`
- L21: `public static ulong SplitMix64(ulong seed)`
- L35: `public static ulong Fnv1a64(string value)`
- L58: `public static ulong CombineSeed64(ulong seed, string zoneId) =>`
- L64: `public static int CombineSeedInt(int seed, string zoneId) =>`
- L67: `private sealed class NoiseRig`
- L74: `public NoiseRig(int seed)`
- L120: `private static NoiseRig GetOrCreateNoiseRig(int seed) =>`
- L134: `public static float Fbm2D(float x, float z, int seed)`
- L158: `public static float SampleContinentalMask(float x, float z, int seed)`

## .\systems\SpitefulCartography\ForgeTransitionAtlas.cs

## .\systems\SpitefulCartography\GroundMicroScatter.cs
- L11: `public static class GroundMicroScatter`
- L13: `public const int DefaultInstanceCount = 260; // Within 200–350 RX 6800 chunk budget`
- L19: `private static PrismMesh GetSharedMesh()`
- L43: `public static MultiMeshInstance3D PopulateOrCreate(`
- L153: `public static void Park(MultiMeshInstance3D node)`
- L164: `private static Color SampleRow(Color[] palette, int row, int col)`

## .\systems\SpitefulCartography\LithoForgeBasalt.cs
- L11: `public enum CoarseNeighborFlags`
- L24: `public static class LithoForgeBasalt`
- L26: `public struct ChunkData`
- L40: `public static ChunkData Forge(int seed, int gridSize, float cellSize, float padRadius = 0f)`
- L45: `public static ChunkData Forge(`
- L193: `public static float SampleWorldHeight(int seed, float x, float z, float padRadius = 0f)`
- L210: `public static void AppendSkirts(`
- L243: `private static void StitchBorders(float[,] heights, int vertsPerSide, CoarseNeighborFlags coarseEdges)`
- L264: `public static bool IsInsideCaveEntrance(`
- L306: `public enum CoarseNeighborFlags`
- L319: `public static class LithoForgeBasalt`
- L321: `public struct ChunkData`
- L330: `public ArrayMesh? EntranceHoleMesh;  // Trimesh for cave/dungeon openings`
- L344: `public static ChunkData Forge(int seed, int gridSize, float cellSize, float padRadius = 0f)`
- L352: `public static ChunkData Forge(`
- L507: `public static float SampleWorldHeight(int seed, float x, float z, float padRadius = 0f)`
- L524: `public static void AppendSkirts(`
- L558: `private static void StitchBorders(float[,] heights, int vertsPerSide, CoarseNeighborFlags coarseEdges)`
- L589: `public static bool IsInsideCaveEntrance(`

## .\systems\SpitefulCartography\PainterAdeptRydia.cs
- L7: `public readonly record struct RydiaBiomePrompt(`
- L17: `public static class PainterAdeptRydia`
- L23: `private static Shader GetBiomeShader()`
- L36: `public static ShaderMaterial CreateBiomeMaterial(int seed)`
- L45: `public static ShaderMaterial CreateBiomeMaterial(ZoneVisualContext ctx)`
- L53: `public static void UpdateBiomeMaterial(ShaderMaterial material, ZoneVisualContext ctx)`
- L89: `public static ShaderMaterial CreateBiomeMaterial(RydiaBiomePrompt prompt)`
- L160: `public static void ApplyBiomeColor(GeometryInstance3D geometry, int seed)`

## .\systems\SpitefulCartography\PixelPaletteForge.cs
- L15: `public static class PixelPaletteForge`
- L17: `public enum StyleProfile { Zelda, SF2Anime }`
- L19: `public struct PaletteData`
- L23: `public string ThemeTag;      // e.g., "volcanic", "frost", "aether", "lush"`
- L24: `public Color[] Colors; // 16 colors`
- L25: `public ImageTexture Texture;   // 4x4 RGBA8, ready to hand to a shader`
- L34: `public static PaletteData ForZone(`
- L52: `public static PaletteData ForContext(ZoneVisualContext ctx)`
- L71: `public static Color Quantize(Color c, PaletteData data)`
- L92: `private static Color[] BuildColors(StyleProfile profile, int seed)`
- L105: `private static Color[] ApplyTheme(Color[] c, string themeTag, StyleProfile profile)`
- L118: `private static Color[] BuildColors(StyleProfile profile, int seed, string themeTag)`
- L135: `private static Color[] ApplyVolcanicTheme(Color[] c, StyleProfile profile)`
- L154: `private static Color[] ApplyFrostTheme(Color[] c, StyleProfile profile)`
- L173: `private static Color[] ApplyAridTheme(Color[] c, StyleProfile profile)`
- L188: `private static Color[] ApplyAetherTheme(Color[] c, StyleProfile profile)`
- L203: `private static Color[] ApplyRuinTheme(Color[] c, StyleProfile profile)`
- L213: `private static string ResolveDominantTheme(`
- L236: `private static ImageTexture BuildTexture(Color[] colors)`
- L254: `private static Color[] ZeldaPalette(RandomNumberGenerator rng)`
- L285: `private static Color[] SF2AnimePalette(RandomNumberGenerator rng)`
- L316: `private static float[] ToLab(Color c)`
- L331: `private static float SrgbToLinear(float v)`
- L336: `private static float LabF(float v)`

## .\systems\SpitefulCartography\PixelTileRecipeForge.cs
- L2: `public static Image ForgeNormalMapFromIndices(int[,] indexGrid, int`
- L7: `static float IndexToHeight(int idx) => idx switch`

## .\systems\SpitefulCartography\SkylineClusterSpawner.cs
- L8: `public static class SkylineClusterSpawner`
- L10: `public struct ClusterHandle`
- L16: `public static bool TrySpawnCluster(`
- L124: `public static void RecycleCluster(List<SkylineScatter.ScatterSlot>`
- L138: `private static float Halton(int index, int b)`

## .\systems\SpitefulCartography\SkylineScatter.cs
- L8: `public partial class SkylineScatter : Node3D`
- L10: `private class ScatterSlot`
- L18: `[Export] public int PoolSize { get; set; } = 64;`
- L19: `[Export] public float SpawnRadius { get; set; } = 128f;`
- L20: `[Export] public float RecycleRadius { get; set; } = 256f;`
- L21: `[Export] public float ScatterCellSize { get; set; } = 64f;`
- L25: `public System.Func<float, float, float> SampleTerrainHeight { get; set; }`
- L28: `public Node3D Target { get; set; }`
- L36: `public override void _Ready()`
- L72: `public override void _PhysicsProcess(double delta)`
- L123: `private void EnsureScatter(Vector2I cell)`
- L173: `private void ReleaseScatter(Vector2I cell)`
- L183: `private bool HasFreeSlot()`
- L190: `private ScatterSlot ClaimFreeSlot()`
- L203: `private static StandardMaterial3D CreateBeaconMaterial(Color accent)`
- L230: `public partial class SkylineScatter : Node3D`
- L232: `private struct ScatterSlot`
- L239: `[Export] public int PoolSize { get; set; } = 24;`
- L240: `[Export] public float SpawnRadius { get; set; } = 128f;`
- L241: `[Export] public float RecycleRadius { get; set; } = 256f;`
- L242: `[Export] public float ScatterCellSize { get; set; } = 32f;`
- L245: `public Node3D Target { get; set; }`
- L252: `public override void _Ready()`
- L290: `public override void _PhysicsProcess(double delta)`
- L316: `private void EnsureScatter(Vector2I cell)`
- L357: `private void ReleaseScatter(Vector2I cell)`
- L366: `private int GetFreeSlot()`
- L381: `private static StandardMaterial3D CreateBeaconMaterial(Color accent)`

## .\systems\SpitefulCartography\SpitefulCartographer.cs
- L16: `public partial class SpitefulCartographer : Node3D`
- L18: `[Export] public bool Enable3DPockets { get; set; } = true;`
- L19: `[Export] public float ChunkCellSize { get; set; } = 8.0f;`
- L20: `[Export] public float ChunkGridSize { get; set; } = 32.0f;`
- L23: `private const int MaxPocketsPerChunk = 8; // Allow multiple pockets/caves per chunk`
- L27: `public struct ChunkPair`
- L32: `public MeshInstance3D? PocketMeshInstance;  // Child mesh for pocket/cave sites (local space)`
- L33: `public CollisionShape3D? PocketColShape;  // Collision shape for pocket mesh`
- L34: `public MultiMeshInstance3D? CrystalMultiMesh;  // Crystal anomaly spire cluster`
- L35: `public Node? PocketMeshNode;  // Reference to spawned pocket mesh (for cleanup)`
- L36: `public MultiMeshInstance3D? AnomalySpireNode;  // Reference to crystal anomaly spire (for cleanup)`
- L37: `public MultiMeshInstance3D? MicroScatter;  // Pooled ground micro-scatter (no lights/shadows)`
- L38: `public ArrayMesh? HoleMesh;  // Mesh for pocket/cave sites`
- L39: `public Node3D Root;  // Parent node that positions both Mesh and Body together`
- L66: `public Node3D Target { get; set; }`
- L73: `public override void _Ready()`
- L109: `public override void _PhysicsProcess(double delta)`
- L175: `private void EnsureChunk(Vector2I cell)`
- L197: `public void SpawnChunk(Vector2I cell, LithoForgeBasalt.ChunkData data)`
- L273: `public void RefreshPocketsForActiveChunks()`
- L288: `private void TrySpawnPocketsForChunk(Vector2I cell, ref ChunkPair pair, CelestialHearts2.Systems.Zones.Zone? _zone)`
- L387: `private void TrackChunkSite(Vector2I cell, string siteId)`
- L401: `private void SpawnPocketMesh(WorldFeatureSite site, ArrayMesh holeMesh)`
- L421: `private void SpawnCrystalAnomalies(WorldFeatureSite site, ArrayMesh holeMesh)`
- L445: `private MultiMeshInstance3D? CreateAnomalySpireCluster(List<Vector3> anomalies, Vector3 origin)`
- L461: `public void RecycleChunk(Vector2I cell)`
- L536: `private ChunkPair GetOrCreatePair()`

## .\systems\SpitefulCartography\StarfieldSkybox.cs
- L11: `public partial class StarfieldSkybox : MeshInstance3D`
- L15: `[Export] public float Radius { get; set; } = 300f;`
- L16: `[Export] public float DriftDegreesPerSecond { get; set; } = 0.25f;`
- L22: `public static StarfieldSkybox Create(int worldSeed, string zoneId)`
- L52: `public override void _Process(double delta)`

## .\systems\SpitefulCartography\SubterraneanPocketForge.cs
- L8: `public static class SubterraneanPocketForge`
- L14: `public sealed class PocketMeshData`
- L16: `public required Vector3[] Vertices { get; init; }`
- L17: `public required List<Vector3> CrystalAnomalies { get; init; }`
- L18: `public required Vector3 WorldOrigin { get; init; }`
- L22: `private static readonly Vector3I[] CornerOffsets =`
- L28: `private static readonly int[,] EdgeCorners =`
- L35: `public static bool IsNearChunkSeam(Vector3 worldPos, float chunkWorldSize, float seamBand = 6.0f)`
- L48: `public static Vector2 SnapXZToNearestSeam(float wx, float wz, float chunkWorldSize, float maxSeamOffset = 4.0f)`
- L86: `public static RoomNode[] BuildRoomGraph(WorldFeatureSite site, out float effectiveMaxRadius)`
- L161: `public static float SampleDensity(`
- L276: `private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)`
- L289: `public static PocketMeshData? BuildPocketMeshData(`
- L439: `public static PocketMeshData? BuildPocketMesh(`
- L581: `public static ArrayMesh? CommitPocketMeshMainThread(PocketMeshData data)`
- L600: `public static ConcavePolygonShape3D? BuildCollisionShapeMainThread(PocketMeshData data)`
- L610: `private static void EmitSanitizedQuad(`
- L629: `private static void TryEmitTriangle(`

## .\systems\SpitefulCartography\TerrainDeltaRegistry.cs
- L6: `public enum EditOp { Carve, Fill, Flatten }`
- L8: `public sealed record TerrainEditStamp(`
- L15: `public sealed class TerrainDeltaRegistry`
- L19: `public IEnumerable<Vector2I> ApplyStamp(TerrainEditStamp stamp, float chunkWorldSize)`
- L43: `public IReadOnlyList<TerrainEditStamp> GetStampsForChunk(Vector2I cell) =>`

## .\systems\SpitefulCartography\WorldFeatureManifest.cs
- L6: `public enum FeatureKind { Cave, CliffOverhang, Shrine, Dungeon, Ruins }`
- L14: `public sealed record WorldFeatureSite(`
- L25: `public sealed class WorldFeatureManifest`
- L35: `public void SayAboutFeature(WorldFeatureSite site, string fallbackLine)`
- L41: `public IEnumerable<WorldFeatureSite> GetSitesInBounds(Rect2 xzBounds)`

## .\systems\SpitefulCartography\WorldSiteDirector.cs
- L10: `public static class WorldSiteDirector`
- L12: `public static WorldFeatureManifest BuildZoneManifest(`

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

## .\systems\Visuals\StarShipEvolutionDriver.cs
- L14: `public sealed record EvolutionAssetSet(`
- L27: `public partial class StarShipEvolutionDriver : Node`
- L29: `[Export] public string ShaderPath { get; set; } = "res://shaders/starship_evolution.gdshader";`
- L30: `[Export] public TextureRect? TargetRect { get; set; }`
- L31: `[Export] public float StageDurationSeconds { get; set; } = 3.5f;`
- L44: `public float EvolutionT { get; private set; }`
- L46: `public static Color ResolveFluxAccent(string? fluxTag) => fluxTag switch`
- L60: `public void BindAssetSet(`
- L115: `public void TweenToStage(float targetStage, float? durationOverride = null, StarLight? starLight = null)`
- L145: `public async Task<ImageTexture?> BakeFinalImageAsync(Vector2I size, int stage)`
- L185: `public void SyncSpitefulCartographyMaterial(ShaderMaterial biomeMaterial)`

## .\systems\WorldBoot\LandingNarrative.cs
- L11: `public static class LandingNarrative`
- L16: `private static readonly string[][] SnippetPools = new[]`
- L24: `public static List<string> ResolveLandingLines(int storySeed)`

## .\systems\WorldBoot\StarfallIntro.cs
- L9: `public static class StarfallIntro`
- L11: `public static void Run(Node parent, MeshInstance3D ship, Vector3 start, Vector3 end, float duration, System.Action onLanded)`

## .\systems\Zones\Zone.cs
- L14: `public sealed class Zone`
- L26: `public int Seed { get; set; }`
- L29: `public string? ParentId { get; set; }`
- L32: `public float X { get; set; }`
- L33: `public float Y { get; set; }`
- L34: `public float Z { get; set; }`
- L37: `public NarrativeTag PrimaryTag { get; set; }`
- L40: `public float Radius { get; set; }`
- L52: `public int DerivedPaletteSeed { get; set; }`
- L55: `public int DerivedTerrainSeed { get; set; }`
- L66: `public Zone(string id, string name, int seed, float x = 0, float y = 0, float z = 0)`
- L87: `public bool ContainsWithHysteresis(Vector3 worldPos, bool wasActive)`

## .\systems\Zones\ZoneDefinition.cs
- L7: `public enum ZoneSpaceMode`
- L13: `public enum ZoneScaleTier`
- L20: `public sealed record ZoneDefinition(`
- L45: `public bool ContainsWithHysteresis(Vector3 point, bool isCurrentlyActive, float bufferMeters = 2.5f)`

## .\systems\Zones\ZoneMarker.cs
- L9: `public partial class ZoneMarker : Area3D`
- L11: `[Export] public string MarkerKind { get; set; } = "zone_exit";`
- L17: `public override void _Ready()`
- L38: `private void OnBodyEntered(Node3D body)`

## .\systems\Zones\ZoneTagResolver.cs
- L5: `public static class ZoneTagResolver`
- L8: `private static readonly HashSet<string> InheritableAmbientPrefixes = new()`
- L16: `private static readonly HashSet<string> InheritableAmbientExact = new()`
- L28: `public static HashSet<string> ResolveEffectiveTags(IReadOnlyList<ZoneDefinition>`
- L51: `private static bool IsInheritableAmbientTag(string tag)`

## .\systems\Zones\ZoneVisualContext.cs
- L12: `public readonly record struct ZoneVisualContext(`
- L19: `public static ZoneVisualContext FromSeed(int seed, string zoneId = "") =>`
- L26: `public static ZoneVisualContext FromZone(ZoneDefinition zone) =>`

## .\tests\BootKeyValidatorTests.cs
- L7: `public sealed class BootKeyValidatorTests`
- L14: `public void Verify_AcceptsKnownValidPythonVectors(`
- L33: `public void Verify_RejectsTamperedSignatureVector()`
- L44: `public void Mint_MatchesPythonDeterministically()`

## .\tests\ShipAiFactoryTests.cs
- L8: `public sealed class ShipAiFactoryTests`
- L10: `private const string ValidKeel0Json = """`
- L43: `public void ParseAndValidate_AcceptsCanonicalKeel0()`
- L54: `public void ParseAndValidate_RejectsUnknownProperty()`
- L64: `public void ResolveOrFallback_ReturnsKeel0WhenAdditivePackMissing()`
