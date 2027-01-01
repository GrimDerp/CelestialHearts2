# C# Repo Map


## .\autoloads\AudioManager.cs
- L3: `public partial class AudioManager : Node`
- L19: `public override void _Ready()`
- L32: `public void ApplyVolumes(float master, float music, float sfx, float ui)`
- L40: `public void SetBusVolume(string busName, float linear)`
- L48: `public void PlayMenuMusic()`
- L54: `public void PlayAnnouncementChime(string mood, AudioStream clip = null)`
- L66: `public void PlayMoodCueSfx(string cueId, float intensity = 0.5f, AudioStream clip = null)`
- L77: `private void EnsureBuses()`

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

## .\autoloads\GmBrain.cs
- L16: `public partial class GmBrain : Node, IGmCommandSink`
- L24: `public static GmBrain Instance =>`
- L39: `public override void _Ready()`
- L60: `public override void _ExitTree()`
- L70: `[Export] public float SpawnIntervalSeconds { get; set; } = 25f;`
- L71: `[Export] public int MaxActiveRoamingEnemies { get; set; } = 8;`
- L72: `[Export] public float AgentTickIntervalSeconds { get; set; } = 5.5f;`
- L80: `public IResonanceBridge ExternalBridge { get; set; }`
- L84: `public Func<int> ActiveRoamingEnemyCountProvider { get; set; }`
- L85: `public Func<bool> IsInCombatOrMenuProvider { get; set; }`
- L91: `public void SyncActiveShipAgent(string codename)`
- L114: `public List<GmCommandResult> SubmitLispProgram(string sexp, string rationale = "lisp_bridge")`
- L124: `public override void _Process(double delta)`
- L177: `private void TickNextShipAgent()`
- L235: `public List<string> DeriveNextZoneTags()`
- L276: `public GmCommandResult ForceTagSpawnNow()`
- L301: `public GmCommandResult ExecuteCommand(IGmCommand command)`
- L413: `public bool TrySpeak(`
- L446: `private bool TrySpeakInternal(string tag, string line, double tagCooldownSeconds, bool ignoreCooldown)`
- L472: `public Dictionary<string, string> GetSnapshot() => new()`
- L480: `private void OnActionEmitted(ActionEventPayload evt)`
- L535: `private void OnZoneChanged(ZoneChangedEvent evt)`
- L556: `private void SyncMoodToBlackboard()`

## .\autoloads\SaveManager.cs
- L7: `public partial class SaveManager : Node`
- L36: `public static SaveManager Instance =>`
- L42: `public override void _Ready()`
- L49: `private void RegisterCapabilities()`
- L89: `public Godot.Collections.Array GetUnlockedBootKeys()`
- L98: `public bool AddUnlockedBootKey(string entitlementId)`
- L122: `private Godot.Collections.Dictionary LoadProfileRaw()`
- L138: `public string GetMostRecentSlotId()`
- L144: `public List<SaveSlotMetadata> ListSlots()`
- L199: `public void NewGame()`
- L226: `public void SaveProgress(float playtimeSeconds)`
- L236: `public void SaveSlot(`
- L287: `public bool LoadSlot(string slotId)`
- L308: `public bool DeleteSlot(string slotId)`
- L334: `public int GetUnlockedFidelityTier()`
- L340: `public void SetUnlockedFidelityTier(int tier)`
- L350: `public string GetSelectedShipCodename()`
- L357: `public void SetSelectedShipCodename(string codename)`
- L372: `private static void EnsureSavesDirectory()`
- L379: `private static void EnsureSaveDefaults(Godot.Collections.Dictionary save)`
- L393: `private static Godot.Collections.Dictionary LoadSlotRaw(string slotId)`
- L400: `private static (Godot.Collections.Dictionary Data, bool UsedBackup) LoadJsonWithBackup(string path)`
- L412: `private static bool TryReadJsonDict(string path, out Godot.Collections.Dictionary result)`
- L434: `private static void WriteAtomic(string path, Godot.Collections.Dictionary data)`
- L467: `private static string ReadString(Godot.Collections.Dictionary d, string key, string fallback) =>`
- L470: `private static int ReadInt(Godot.Collections.Dictionary d, string key, int fallback) =>`
- L473: `private static float ReadFloat(Godot.Collections.Dictionary d, string key, float fallback) =>`
- L476: `private static double ReadDouble(Godot.Collections.Dictionary d, string key, double fallback) =>`

## .\autoloads\SceneManager.cs
- L5: `public partial class SceneManager : Node`
- L27: `public override void _Ready()`
- L45: `private void RegisterCapabilities()`
- L57: `public void GoTo(string scenePath)`
- L62: `public void GoTo(string scenePath, float fadeSeconds)`
- L71: `public void GoBack()`
- L89: `private void ChangeSceneInternal(string scenePath, float fadeSeconds)`
- L108: `private void FadeOut(float seconds, System.Action onDone)`
- L116: `private void FadeIn(float seconds)`

## .\autoloads\SettingsManager.cs
- L3: `public partial class SettingsManager : Node`
- L24: `public override void _Ready()`
- L32: `private void ApplyShaderGlobals()`
- L37: `private void RegisterCapabilities()`
- L60: `public void SaveSettings()`
- L87: `private void LoadSettings()`

## .\autoloads\StarLight.cs
- L12: `public partial class StarLight : Node`
- L37: `public override void _Ready()`
- L42: `public void Subscribe<T>(string topic, Action<T> handler)`
- L53: `public void Unsubscribe<T>(string topic, Action<T> handler)`
- L59: `public void Publish<T>(string topic, T payload)`
- L71: `public void EmitAction(string actionId, string source, IReadOnlyDictionary<string, string> context = null)`
- L87: `public void PublishZoneChanged(string zoneId, Godot.Collections.Array<string> tags, string description, int seed)`
- L104: `public sealed record ActionEventPayload(`

## .\autoloads\WorldBlackboard.cs
- L14: `public partial class WorldBlackboard : Node`
- L18: `public static WorldBlackboard Instance =>`
- L27: `public override void _Ready()`
- L33: `private void RegisterCapabilities()`
- L63: `public void SetFlag(string key, string value)`
- L70: `public string GetFlag(string key, string fallback = "") =>`
- L74: `public void Announce(string line, string source = "Friday")`
- L81: `public int GetCounter(string tag)`
- L89: `public int IncrementCounter(string tag)`

## .\autoloads\ZoneManager.cs
- L16: `public partial class ZoneManager : Node3D`
- L25: `public Zone CurrentZone { get; private set; }`
- L28: `[Signal] public delegate void ActiveZoneChangedEventHandler(`
- L35: `[Export] public NodePath StarlightBusPath { get; set; } = "/root/StarLight";`
- L36: `[Export] public NodePath DungeonRoomManagerPath { get; set; } = "/root/Main/DungeonRoomManager";`
- L45: `public static AetherWeaveRegistry AetherWeave { get; set; }`
- L53: `public override void _Ready()`
- L68: `private void ValidateBusWiringAndBroadcastInitial()`
- L98: `private void RegisterCapabilities()`
- L123: `public void UpdatePlayerPosition(Vector3 worldPos)`
- L159: `public void OnActiveZoneChanged(Zone? newZone)`
- L182: `// 1. Emit Godot [Signal] for direct node subscribers`
- L221: `public Zone GetStartingPlanetZone()`
- L238: `public void EnsureZoneExits(Zone zone)`
- L269: `public Zone ResolveOrCreateExitTarget(Zone fromZone, ZoneExitSpec exit, List<string>? derivedTags = null)`
- L304: `public Zone GenerateNextZone(string kind, float directionX, float directionY, float directionZ)`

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

## .\scripts\ChoiceChip.cs
- L4: `public partial class ChoiceChip : Button`
- L6: `[Export] public Texture2D VerbIcon { get; set; }`
- L7: `[Export] public string VerbLabel { get; set; } = "SCAN";`
- L8: `[Export] public string ShortActionText { get; set; } = "Inspect Signal";`
- L9: `[Export] public string RiskCostBadge { get; set; } = "";`
- L10: `[Export] public string KeycapHint { get; set; } = "1";`
- L11: `[Export] public AudioStream HoverSfx { get; set; }`
- L12: `[Export] public AudioStream ClickSfx { get; set; }`
- L27: `public override void _Ready()`
- L46: `public void Bind(string commandId, string verb, string actionText, string costBadge, string keycap, Texture2D icon = null)`
- L60: `public void SetLocked(bool locked)`
- L67: `private void ApplyVisuals()`
- L80: `private void OnHoverStart()`
- L87: `private void OnHoverEnd()`
- L93: `private void OnChipPressed()`
- L102: `private void AnimateTo(Vector2 targetScale, Vector2 targetPos, float duration)`
- L111: `private void PlaySfx(AudioStream stream)`

## .\scripts\ControlProfile.cs
- L8: `public sealed record ControlProfile(`
- L42: `public static ControlProfile HumanoidPreset() => new(`
- L71: `public static ControlProfile ShipCapsulePreset(float partScaleBonus = 0.0f)`
- L104: `public static ControlProfile CubePreset() => new(`

## .\scripts\CreditsScreen.cs
- L3: `public partial class CreditsScreen : Control`
- L7: `public override void _Ready()`
- L14: `private void OnBackPressed()`

## .\scripts\CubeController.cs
- L18: `public partial class CubeController : CharacterBody3D`
- L20: `[Signal]`
- L23: `[Signal]`
- L27: `[Export] public float MoveSpeedMetersPerSec { get; set; } = 6.5f;`
- L28: `[Export] public float Acceleration { get; set; } = 24.0f;`
- L29: `[Export] public float Deceleration { get; set; } = 28.0f;`
- L30: `[Export] public float Gravity { get; set; } = 20.0f;`
- L31: `[Export] public float JumpVelocity { get; set; } = 7.5f;`
- L32: `[Export] public float HexRadiusMeters { get; set; } = HexCoord.DefaultRadiusMeters;`
- L35: `[Export] public string MoveLeftAction { get; set; } = "move_left";`
- L36: `[Export] public string MoveRightAction { get; set; } = "move_right";`
- L37: `[Export] public string MoveForwardAction { get; set; } = "move_forward";`
- L38: `[Export] public string MoveBackAction { get; set; } = "move_back";`
- L39: `[Export] public string JumpAction { get; set; } = "ui_accept";`
- L42: `[Export] public NodePath CubeVisualPath { get; set; } = new();`
- L43: `[Export] public float PulseAmplitude { get; set; } = 0.08f;`
- L44: `[Export] public float PulseFrequencyHz { get; set; } = 3.2f;`
- L45: `[Export] public float SpinSpeedRadians { get; set; } = 2.6f;`
- L46: `[Export] public bool AlignToSurfaceNormal { get; set; } = true;`
- L47: `[Export] public NodePath HexFieldPath { get; set; } = new();`
- L48: `[Export] public float AvatarHalfHeight { get; set; } = 0.8f;`
- L50: `public HexCoord CurrentHex { get; private set; }`
- L51: `public bool IsMoving { get; private set; }`
- L56: `public Action<string, Vector3, HexCoord>? StarLightActionSink { get; set; }`
- L69: `public override void _Ready()`
- L111: `public override void _PhysicsProcess(double delta)`
- L193: `private void TrackHexCrossing()`
- L209: `private void UpdateCubeVisual(float dt, Vector3 horizVel)`
- L257: `public override void _UnhandledInput(InputEvent @event)`
- L268: `public bool PlayerShoot(Vector3? directionOverride = null, ShotConfig? configOverride = null) =>`
- L271: `public bool PlayerAltFire()`
- L277: `public bool PlayerGrenade()`
- L283: `private Vector2 ReadMoveInput()`

## .\scripts\Game.cs
- L15: `public partial class Game : Node3D`
- L40: `public void SetFidelityTier(int tier)`
- L48: `public void UpdatePlayerHealthRatio(float hpRatio)`
- L54: `private void EnsureEvolutionDriver()`
- L63: `private void SyncFidelityVisuals(int effectiveTier, bool isDamageRevert)`
- L80: `public static void RecordObstacleHit(CharacterBody3D body)`
- L100: `public enum StarfallState { Orbit, Intro, Handoff, Gameplay }`
- L104: `public bool _lookOnly;   // middle-mouse held: camera rotates, pilot holds position`
- L105: `public bool _lookMove;  // right-mouse held: look AND the pilot advances where you point`
- L110: `public static readonly Vector3 ShipDropEndBase = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y`
- L121: `public static Vector3 ShipDropEnd = new(4f, 0f, -6f); // Base X/Z for terrain-aware Y`
- L124: `public static readonly Vector3 AvatarSpawnOffset = new(3f, 24.0f, 2f); // +2.5f clearance like intro camera`
- L128: `private bool TrySampleTerrainHitY(float x, float z, out float hitY, Rid excludeRid = default)`
- L151: `private void EnsureBodyAboveTerrain(CharacterBody3D body, float clearance = 2.0f, float minBelowThreshold = 0.0f)`
- L171: `public override void _PhysicsProcess(double delta)`
- L177: `public float GetTerrainHeightAt(float x, float z)`
- L186: `public void SetupCameraAnchors()`
- L211: `[Export] public bool QuickStartInDebug { get; set; } = false;`
- L212: `public const float OrbitDuration = 9.0f; // Slow, high vulture circle`
- L230: `public static readonly string[] GmStatusMessages = {`
- L236: `public static readonly string[] GmInteractFallbacks = {`
- L253: `public static void BootWorld()`
- L267: `public override void _Ready()`
- L533: `public void Ready_StarfallSetup()`
- L639: `public void PlaceMarker(string name, string kind, Vector3 position)`
- L647: `private Vector2 ComputeArrivalXZ()`
- L654: `private void DisableDecorativeShipCollision()`
- L660: `private static void DisableCollisionRecursive(Node node)`
- L673: `public void OnShipLanded()`
- L717: `public void StartHandoffTween()`
- L735: `public void FinishHandoff()`
- L780: `public void DeliverGmStatusMessage()`
- L791: `public float SmoothStep(float t)`
- L796: `public void OnGmSpoke(string line)`
- L802: `public override void _ExitTree()`
- L817: `public void SetStreamTarget(Node3D target)`
- L825: `public void OnInteractPressed()`
- L854: `public void SetTarget(ITargetable target)`
- L896: `private void RefreshSelfUnitFrame()`
- L918: `public void OnKeyTabPressed()`
- L960: `private List<ITargetable> GetTargetsInRange(float range)`
- L997: `private void EnsureExitMarkerPool()`
- L1017: `private int SpawnExitsForZone(Zone zone, Vector3 arrival)`
- L1080: `private void EnsureExitQuestForZone(Zone zone)`
- L1101: `private void CompleteExitQuestForZone(Zone zone)`
- L1113: `private void EnsureFadeOverlay()`
- L1131: `private async void TransitionToZone(Zone nextZone, List<string> derivedTags, bool isReturnToPrior = false)`
- L1214: `public void WarpToEastExit()`
- L1236: `public void OnMarkerEntered(Node3D marker)`
- L1288: `public override void _Process(double delta)`
- L1359: `public void UpdateStarfallSequence(float delta)`
- L1390: `public void UpdateOrbit(float delta)`
- L1419: `public void UpdateStarfallIntro(float delta)`
- L1471: `public void UpdateStarfallHandoff(float delta)`
- L1476: `public void UpdateGameplayCamera(float delta)`
- L1485: `public void OnResumePressed()`
- L1490: `public void OnSavePressed()`
- L1512: `private void ApplyActiveSave()`
- L1574: `private void OnEscapeWhenPaused()`
- L1582: `public void OnSettingsPressed()`
- L1609: `public void OnMainMenuPressed()`
- L1615: `public void OnQuitPressed()`
- L1620: `public override void _UnhandledInput(InputEvent @event)`
- L1709: `private void TogglePause()`
- L1717: `private void SetPause(bool paused)`
- L1734: `public void LogCameraState()`
- L1753: `public void OnNewGame()`
- L1775: `private void SpawnInitialChunks()`
- L1834: `private int SpawnRoamingWaveForZone(Zone zone, Vector3 center)`
- L1887: `private void SetupMonsters()`
- L1948: `private void OnGmEncounterSpawnRequested(SkeletonGreen.Core.Commands.SpawnEncounterCommand cmd)`
- L2006: `private void OnBattleEncounterStarted()`
- L2040: `private void OnBattleEncounterFinished(EncounterResult result)`
- L2068: `public enum ActiveControlMode`
- L2087: `private void ApplySpawnClearanceGuard()`
- L2111: `private void LogControllerTrace(string source)`
- L2127: `public static ActiveControlMode ControlModeFromPrimitive(CelestialHearts2.ShipAi.PrimitiveGeometryType geometry) =>`
- L2139: `public void SetActiveController(ActiveControlMode mode)`
- L2199: `public void SwapActiveShip(string codename, bool emitEvent = true)`
- L2264: `public void SwapActiveIdentity(GameEntity next)`
- L2272: `public void WarpToActiveHook()`
- L2284: `private void OnGameActionEvent(ActionEventPayload evt)`
- L2315: `private sealed partial class HookBeaconTarget : StaticBody3D, CelestialHearts2.Systems.Combat.IBusterTarget`
- L2317: `public void OnBusterHit(CelestialHearts2.Systems.Combat.BusterHitContext hit)`
- L2326: `private void SetupDioramaAtmosphere()`
- L2372: `private bool ShouldQuickStart()`
- L2390: `private void RunQuickStartBypass()`
- L2409: `private void StartOrbitSequence()`
- L2416: `private void SpawnShip()`
- L2436: `private void LockCameraToShip()`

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
- L17: `public override void _Ready()`
- L45: `private void UpdateContinueState()`
- L55: `private void OnNewGamePressed()`
- L63: `private void OnContinuePressed()`
- L77: `private void OnLoadGamePressed()`
- L100: `private void OnSettingsPressed()`
- L105: `private void OnCreditsPressed()`
- L110: `private void OnQuitPressed()`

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
- L33: `public bool IsGameplayActive`
- L49: `public bool InputLocked { get; set; }`
- L52: `public Camera3D Camera { get; private set; }`
- L55: `public override void _Ready()`
- L92: `public override void _ExitTree()`
- L100: `private void ApplySettingsFromManager()`
- L111: `public void ApplyCameraOffset()`
- L116: `public override void _UnhandledInput(InputEvent @event)`
- L150: `public override void _Process(double delta)`
- L185: `public void AddMoodShake(float intensity)`
- L202: `public void ApplyProfileLimits(`
- L219: `public void RetargetBody(CharacterBody3D nextBody)`
- L238: `public void AddYaw(float deltaYaw)`

## .\scripts\MmoPlayerController.cs
- L8: `public partial class MmoPlayerController : CharacterBody3D`
- L10: `[Export] public MmoPlayerCameraRig CameraRig;`
- L13: `[Export] public float RunSpeed = 15.0f;`
- L14: `[Export] public float BackpedalMultiplier = 0.69f;`
- L15: `[Export] public float KeyboardTurnSpeed = 2.6f; // Radians/sec when turning with A/D`
- L16: `[Export] public float JumpVelocity = 25.0f;`
- L17: `[Export] public float CoyoteTime = 0.16f;`
- L18: `[Export] public int MaxAirJumps = 0;`
- L21: `[Export] public NodePath HumanoidVisualPath { get; set; } = new();`
- L22: `[Export] public NodePath ShipVisualPath { get; set; } = new();`
- L23: `[Export] public NodePath CubeVisualPath { get; set; } = new();`
- L24: `[Export] public NodePath HumanoidColliderPath { get; set; } = new();`
- L25: `[Export] public NodePath ShipColliderPath { get; set; } = new();`
- L26: `[Export] public NodePath CubeColliderPath { get; set; } = new();`
- L53: `public override void _Ready()`
- L78: `private T ResolveOptional<T>(NodePath path) where T : Node =>`
- L85: `public void ApplyProfile(ControlProfile profile, float partScaleBonus = 0f)`
- L163: `public override void _ExitTree()`
- L172: `public void SyncStatsFromSheet()`
- L199: `public override void _PhysicsProcess(double delta)`
- L338: `public override void _UnhandledInput(InputEvent @event)`
- L353: `public bool PlayerShoot(Vector3? directionOverride = null, ShotConfig configOverride = null) =>`
- L360: `public void ApplyFidelityTier(int effectiveTier, bool isDamageRevert)`
- L440: `private static void ApplyGridResRecursive(Node node, float gridRes)`
- L452: `public bool PlayerAltFire()`
- L471: `public bool PlayerGrenade()`

## .\scripts\PauseInputRelay.cs
- L8: `public partial class PauseInputRelay : Node`
- L10: `public Action EscapeWhenPaused { get; set; }`
- L12: `public override void _UnhandledInput(InputEvent @event)`

## .\scripts\PlayerAvatar.cs
- L8: `public partial class PlayerAvatar : CharacterBody3D`
- L10: `[Export] public float MoveSpeed { get; set; } = 13.8f;`
- L11: `[Export] public float JumpVelocity { get; set; } = 17.0f;`
- L12: `[Export] public float CoyoteTime { get; set; } = 0.16f;`
- L13: `[Export] public int MaxAirJumps { get; set; } = 0;`
- L26: `public bool InputLocked { get; set; }`
- L48: `public Vector3 MouseWish { get; set; }`
- L50: `public override void _Ready()`
- L110: `public void ApplyControlProfile(ControlProfile profile, Node3D shipHull = null, Node3D parkedShipNode = null)`
- L179: `private void EnsurePlayerRydiaMaterial(Game.ActiveControlMode mode)`
- L205: `private void UpdateRow7ActionState(float horizSpeed, bool onFloor, bool isSliding)`
- L271: `public override void _ExitTree()`
- L280: `public void SyncStatsFromSheet()`
- L302: `public override void _PhysicsProcess(double delta)`
- L415: `public override void _UnhandledInput(InputEvent @event)`
- L430: `public bool PlayerShoot(Vector3? directionOverride = null, ShotConfig configOverride = null) =>`
- L434: `public bool PlayerAltFire()`
- L451: `public bool PlayerGrenade()`
- L470: `private Vector3 CameraForward()`
- L476: `private Vector3 CameraRight()`

## .\scripts\SettingsMenu.cs
- L4: `public partial class SettingsMenu : Control`
- L18: `public bool IsModalOverlay { get; set; }`
- L21: `public override void _Ready()`
- L119: `private void OnMasterChanged(double value)`
- L125: `private void OnMusicChanged(double value)`
- L131: `private void OnSfxChanged(double value)`
- L137: `private void OnUiChanged(double value)`
- L143: `private void OnMouseSensitivityChanged(double value)`
- L149: `private void OnCameraOffsetXChanged(double value)`
- L155: `private void OnInvertMouseYToggled(bool pressed)`
- L161: `private void OnInvertMouseXToggled(bool pressed)`
- L167: `private void OnReactivityChanged(double value)`
- L173: `private static HSlider EnsureSliderRow(`
- L208: `private static CheckButton EnsureToggleRow(`
- L235: `private void ApplyAndSave()`
- L242: `public void CloseOverlay()`
- L248: `private void OnBackPressed()`

## .\scripts\ShipBayScene.cs
- L17: `public partial class ShipBayScene : Node3D`
- L41: `private readonly Dictionary<ShipPartSlot, string> _selectedParts = new()`
- L62: `public override void _Ready()`
- L94: `private void SetupEnvironmentAndLighting()`
- L129: `private void BuildCutawayRoom()`
- L165: `private void AddSlab(string name, Vector3 size, Vector3 pos, Material mat)`
- L176: `private void SpawnActiveShip()`
- L188: `private void SaveSnapshot()`
- L196: `private void RebuildShipPreview()`
- L238: `public override void _ExitTree()`
- L244: `private void SetupCamera()`
- L251: `private void UpdateCameraTransform()`
- L259: `private void BuildHud()`
- L437: `private void OnFilesDropped(string[] files)`
- L444: `private void ProcessCardFile(string path)`
- L475: `private void ValidateAndApplyPayload(string raw)`
- L519: `public override void _UnhandledInput(InputEvent @event)`
- L539: `public override void _Process(double delta)`

## .\scripts\ShipController.cs
- L10: `public enum ShipFlightMode`
- L25: `public partial class ShipController : CharacterBody3D`
- L27: `[Signal]`
- L30: `[Signal]`
- L33: `[Signal]`
- L37: `[Export] public NodePath LegacyControllerPath { get; set; } = new();`
- L38: `[Export] public bool MirrorLegacyTransform { get; set; } = true;`
- L41: `[Export] public float BaseHoverSpeed { get; set; } = 8.0f;`
- L42: `[Export] public float CruiseSpeed { get; set; } = 16.0f;`
- L43: `[Export] public float BoostMultiplier { get; set; } = 1.75f;`
- L44: `[Export] public float Acceleration { get; set; } = 18.0f;`
- L45: `[Export] public float Gravity { get; set; } = 18.0f;`
- L48: `[Export] public NodePath VisualRootPath { get; set; } = new();`
- L49: `[Export] public string MoveLeftAction { get; set; } = "move_left";`
- L50: `[Export] public string MoveRightAction { get; set; } = "move_right";`
- L51: `[Export] public string MoveForwardAction { get; set; } = "move_forward";`
- L52: `[Export] public string MoveBackAction { get; set; } = "move_back";`
- L53: `[Export] public string BoostAction { get; set; } = "sprint";`
- L69: `public Action<string, Vector3>? StarLightEmitter { get; set; }`
- L71: `public override void _Ready()`
- L97: `public override void _PhysicsProcess(double delta)`
- L150: `public void SetFlightMode(ShipFlightMode nextMode)`
- L164: `protected void EmitStarLightEvent(string actionName, Vector3 worldPos)`
- L170: `private Vector2 ReadMoveInput()`
- L177: `private static float ReadAxis(string negativeAction, string positiveAction)`
- L185: `private void UpdateFlightMode(Vector2 input, bool boosting)`
- L206: `private float ComputeTargetSpeed(bool boosting)`
- L217: `public override void _UnhandledInput(InputEvent @event)`
- L228: `public bool PlayerShoot(Vector3? directionOverride = null, ShotConfig? configOverride = null) =>`
- L231: `public bool PlayerAltFire()`
- L237: `public bool PlayerGrenade()`
- L244: `protected virtual void OnAfterLegacySync(float delta) { }`
- L245: `protected virtual void OnPostPhysicsStep(float delta, Vector3 desiredDirection, bool boosting) { }`
- L246: `protected virtual void OnFlightModeChanged(ShipFlightMode previous, ShipFlightMode next)`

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
- L33: `private void TriggerReEntryEffects()`
- L50: `private void CollectHeatMaterials(Node root)`
- L56: `private void CollectHeatMaterialsRecursive(Node node)`
- L72: `private void TryAddHeatMaterial(Material mat)`
- L82: `private void ApplyEntryHeat(float heat)`
- L93: `public override void _Ready()`
- L110: `public override void _Process(double delta)`
- L183: `private void StartRetroBurn()`
- L203: `private void CompleteLanding()`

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

## .\systems\Audio\AudioEventPayloads.cs
- L11: `public readonly record struct PlayerGroundMotionEvent(`

## .\systems\Audio\CelestialFoleyEngine.cs
- L7: `public partial class CelestialFoleyEngine : Node3D`
- L9: `public enum FoleyCue`
- L20: `[Export] public int VoicePoolSize { get; set; } = 12;`
- L21: `[Export] public float MaxHearingDistance { get; set; } = 45.0f;`
- L23: `private sealed class FoleyVoice`
- L34: `public float Y1, Y2; // Biquad state`
- L39: `private const int SampleRate = 22050; // Crisp & fast for 3D procedural SFX`
- L42: `public override void _Ready()`
- L66: `public void PlayAt(FoleyCue cue, Vector3 worldPos, float intensity = 1.0f, PhysicalMaterialType material = PhysicalMaterialType.Stone)`
- L142: `private FoleyVoice? ClaimVoice()`
- L149: `public override void _Process(double delta)`
- L174: `public void UpdatePlayerGroundMotion(`
- L198: `public void PlayReactionAt(ReactionSignature sig, Vector3 worldPos)`
- L211: `private void SynthesizeVoice(FoleyVoice v, int count)`

## .\systems\Audio\CelestialMusicConductor.cs
- L9: `public enum ReactionSignature`
- L18: `public partial class CelestialMusicConductor : AudioStreamPlayer`
- L20: `[Export] public NodePath SkyboxPath { get; set; } = new();`
- L21: `[Export] public float StarBreathCycleSeconds { get; set; } = 12.0f;`
- L23: `[Export] public bool EnableMainThemeMotif { get; set; } = true;`
- L28: `private static readonly int[] MainThemeLead =`
- L30: `private static readonly int[] MainThemeBass =`
- L91: `public override void _Ready()`
- L107: `public void UpdateZoneContext(int derivedSeed, IReadOnlyCollection<string> tags, string tracerySummary)`
- L134: `public override void _ExitTree()`
- L139: `public void SetCombatState(bool inCombat, float tension = 0.65f, bool isBoss = false)`
- L162: `public void TriggerGmSpeechMotif(string line)`
- L188: `public void RestartThemeWithFade(float fadeInSeconds = 1.2f)`
- L204: `public void FadeOut(float fadeOutSeconds = 0.35f)`
- L213: `public void TriggerMainThemeQuote()`
- L225: `public void TriggerReactionStinger(ReactionSignature sig)`
- L240: `private void PlayNextStingerNote()`
- L248: `private void BuildAetherTagWavetables(string tags)`
- L287: `private void GenerateRhythmPattern(int seed, bool inCombat, bool isBoss)`
- L327: `private void ApplyCurrentChord()`
- L335: `public override void _Process(double delta)`
- L447: `private void FillBuffer(int count)`
- L525: `private float SampleChannel(int ch, float freq)`
- L536: `private static bool ContainsAny(string text, params string[] words)`

## .\systems\Audio\ProceduralAudioDebugDock.cs
- L10: `public partial class ProceduralAudioDebugDock : PanelContainer`
- L12: `[Export] public NodePath MusicConductorPath { get; set; } = new();`
- L13: `[Export] public NodePath FoleyEnginePath { get; set; } = new();`
- L20: `public override void _Ready()`
- L57: `public override void _UnhandledInput(InputEvent @event)`
- L65: `private static void AddButton(VBoxContainer parent, string text, System.Action onPressed)`

## .\systems\Audio\StarLightAudioBridge.cs
- L10: `public partial class StarLightAudioBridge : Node`
- L12: `[Export] public NodePath MusicConductorPath { get; set; } = new();`
- L13: `[Export] public NodePath FoleyEnginePath { get; set; } = new();`
- L33: `public override void _Ready()`
- L79: `public override void _ExitTree()`
- L105: `private void OnZoneChanged(string id, string description, Godot.Collections.Array<string> tags, int seed)`
- L117: `private void OnZoneChangedFromZone(Zone zone)`

## .\systems\Bridge\IResonanceBridge.cs
- L7: `public interface IResonanceBridge`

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
- L23: `public static readonly string[] PaperDollSlotNames =`

## .\systems\CharacterSheet\CharacterSheetManager.cs
- L15: `public partial class CharacterSheetManager : Node`
- L19: `public static CharacterSheetManager Instance =>`
- L46: `public int Xp { get; private set; }`
- L51: `public void AwardXp(int amount)`
- L86: `public int AwardJobJp(int amount)`
- L112: `public void LogProgressionSnapshot(string reason = "")`
- L120: `public CombatRewardOutput AwardCombatRewards(in CombatRewardInput input)`
- L137: `private void SyncProgressionToBlackboard()`
- L150: `public override void _Ready()`
- L158: `private void RegisterCapabilities()`
- L182: `private void SeedSheet()`
- L246: `public void GrantPrologueRelics()`
- L294: `public bool HasRelicTag(string tag)`
- L315: `public void StripPrologueRelics()`
- L329: `public void SyncZone()`
- L339: `public void AddStoryTag(string tag)`
- L348: `public int MaxAirJumps`
- L364: `public void RegisterModifierSource(IModifierSource source)`
- L372: `public void UnregisterModifierSource(IModifierSource source)`
- L380: `public void Rebuild()`
- L422: `public void AddItem(CharItem item)`
- L428: `public bool RemoveItem(string id)`
- L442: `public void EquipToSlot(int slot, CharItem item)`
- L452: `public void UnequipFromSlot(int slot)`

## .\systems\CharacterSheet\CharacterSheetPanel.cs
- L15: `public partial class CharacterSheetPanel : Control`
- L17: `public enum Face { Combined, Inventory, Sheet }`
- L24: `public Face CurrentFace { get; private set; }`
- L25: `public bool IsOpen { get; private set; }`
- L30: `public static CharacterSheetPanel Create()`
- L39: `private void BuildUi()`
- L101: `public override void _ExitTree()`
- L107: `private void OnSheetChanged()`
- L113: `private Button MakeTab(string text, Face face)`
- L120: `public void Open(Face face)`
- L128: `public void Close()`
- L137: `public void Toggle(Face face)`
- L145: `private void SetFace(Face face)`
- L154: `private Game FindGameNode()`
- L166: `private void RebuildContent()`
- L220: `private void AddExpandableInventory(CharacterSheetData sheet)`
- L242: `private void AddSection(string title, string body)`
- L249: `private void AddSection(string title, Control content)`
- L257: `private static string StatsText(CharacterSheetData sheet, GameEntity identity = null)`
- L303: `private static string TagsText(CharacterSheetData sheet)`
- L313: `private static Control InventoryButtons(CharacterSheetData sheet)`
- L335: `private static Control PaperDollButtons(CharacterSheetData sheet)`
- L355: `private static int FirstEmptySlot(CharacterSheetData sheet)`

## .\systems\CharacterSheet\JobMasterySource.cs
- L9: `public sealed class JobProgressRecord`
- L14: `public int Jp { get; set; }`
- L15: `public int TotalJp { get; set; }`
- L18: `public sealed class LearnedTalentEntry`
- L32: `public sealed class JobMasterySource : IModifierSource`
- L39: `private sealed class JobsCatalogDto`
- L46: `public sealed class RankBonusDto`
- L50: `[JsonPropertyName("per_rank")] public float PerRank { get; set; }`
- L53: `public sealed class StatModDto`
- L57: `[JsonPropertyName("value")] public float Value { get; set; }`
- L60: `public sealed class MilestoneDto`
- L62: `[JsonPropertyName("rank")] public int Rank { get; set; }`
- L71: `public sealed class JobDefDto`
- L101: `public JobMasterySource(string path = DefaultJobsPath)`
- L135: `private void LoadCatalog(string path)`
- L166: `private static LearnedTalentEntry BuildEntryFromMilestone(string jobId, MilestoneDto ms)`
- L189: `public JobProgressRecord GetOrCreateJob(string jobId, string displayName = "")`
- L203: `public int GetUnlockedCrossJobSlotCount() =>`
- L206: `public void RecordCatalogTalent(LearnedTalentEntry entry)`
- L213: `public bool TryEquipCrossJobTalent(int slotIndex, string talentId)`
- L235: `public void ClearCrossJobSlot(int slotIndex)`
- L243: `public IEnumerable<LearnedTalentEntry> GetAvailableCrossJobPassives()`
- L253: `public bool SetActiveJob(string jobId)`
- L264: `public int GetRank(string jobId) =>`
- L267: `public int GetJp(string jobId) =>`
- L270: `public void AddPerkPoints(int amount)`
- L276: `public bool TrySpendPerkPoint(int cost = 1)`
- L285: `public int AwardJobJp(int amount, out int newRank)`
- L328: `public void RebuildCache()`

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

## .\systems\CharacterSheet\ProgressionCalculator.cs
- L9: `public readonly record struct CombatRewardInput(`
- L21: `public readonly record struct CombatRewardOutput(`
- L30: `public static class ProgressionCalculator`
- L36: `public static int XpRequiredForLevel(int level)`
- L44: `public static int JpRequiredForRank(int rank)`
- L52: `public static int TotalJpForJobRank(int rank)`
- L62: `public static CombatRewardOutput ComputeCombatRewards(in CombatRewardInput input) =>`
- L69: `public static CombatRewardOutput CalculateCombatRewards(in CombatRewardInput input)`
- L94: `public static int PerkPointsForLevelUp(int newLevel) =>`
- L98: `public static int CrossJobSlotsForRank(int rank) =>`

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
- L28: `public override void _Ready()`
- L33: `public override void _PhysicsProcess(double delta)`
- L39: `public void SetConfig(ShotConfig config)`
- L45: `public bool CanShoot(ShotConfig config = null)`
- L54: `public bool TryShoot(Vector3? directionOverride = null) =>`
- L60: `public bool TryShoot(ShotConfig config, Vector3? directionOverride = null)`
- L115: `private Vector3 ResolveAimDirection(Node3D owner, Vector3? directionOverride)`

## .\systems\Combat\BusterShot.cs
- L9: `public enum ShotKind`
- L21: `public interface IBusterTarget`
- L29: `public readonly record struct BusterHitContext(`
- L40: `public readonly record struct ShotFiredEvent(`
- L51: `public sealed class ShotConfig`
- L72: `public static ShotConfig RapidBuster { get; } = new()`
- L87: `public static ShotConfig DefenderBolt { get; } = new()`
- L104: `public static ShotConfig AltFireBolt { get; } = new()`
- L120: `public static ShotConfig GrenadeLob { get; } = new()`
- L142: `public partial class BusterProjectile : Area3D`
- L162: `public void Initialize(`
- L182: `private void BuildVisualAndCollider()`
- L231: `private void ApplyConfigVisuals()`
- L282: `private static (Color A, Color B, Color C) ResolveDefenderPalette()`
- L306: `public override void _PhysicsProcess(double delta)`
- L330: `private void OnBodyEntered(Node3D body)`
- L336: `private void OnAreaEntered(Area3D area)`
- L342: `private void HandleHit(Node3D target)`
- L370: `private void DetonateAreaOfEffect()`
- L399: `private void SpawnBlastFlash(Vector3 center, float radius, Color color)`
- L432: `public bool IsPooled { get; private set; }`
- L435: `public void Reactivate(Vector3 origin, Vector3 direction, ShotConfig config, Node3D shooter, System.Action onDone)`
- L452: `private void Finish()`

## .\systems\Combat\CombatNarrativeBridge.cs
- L7: `public partial class CombatNarrativeBridge : Node`
- L13: `private static readonly Dictionary<string, string[]> ReactionBarks = new()`
- L37: `public void BindToEncounter(CtbEncounterPrototype encounter, Action<string>? onBarkGenerated = null)`
- L62: `private static string ExpandTraceryBark(string tagId, string targetId)`

## .\systems\Combat\CtbEncounterPrototype.cs
- L15: `public partial class CtbEncounterPrototype : Node3D`
- L20: `private const string SampleEncounterJson = @"`
- L75: `private readonly HashSet<string> _worldFlags = new()`
- L81: `public class EncounterData`
- L87: `public class EnemyData`
- L91: `[JsonPropertyName("speed")] public int Speed { get; set; }`
- L92: `[JsonPropertyName("hp")] public int Hp { get; set; }`
- L97: `public class ZoneData`
- L105: `[JsonPropertyName("base_hit")] public int BaseHit { get; set; }`
- L106: `[JsonPropertyName("dmg_mult")] public float DmgMult { get; set; }`
- L116: `public class ActiveZone`
- L120: `public StandardMaterial3D? Material { get; set; }`
- L121: `public ShaderMaterial? RydiaMaterial { get; set; }`
- L122: `public Color BaseColor { get; set; }`
- L125: `public int CurrentZoneHp { get; set; }`
- L126: `public bool IsBroken { get; set; }`
- L127: `public MagicSignature PrimedMagic { get; set; }`
- L130: `public class Combatant`
- L132: `public string Id { get; }`
- L133: `public string Name { get; }`
- L134: `public string Team { get; } // "party" or "enemy"`
- L135: `public int Speed { get; }`
- L136: `public int Hp { get; set; }`
- L137: `public int MaxHp { get; }`
- L143: `public HashSet<string> Tags { get; }`
- L144: `public float Av { get; set; } // Action Value (lower acts sooner)`
- L145: `public Node3D? RootEntity { get; set; }`
- L148: `public Combatant(string id, string name, string team, int speed, int hp, IEnumerable<string>? tags = null)`
- L160: `public void ResetTurn(float delayMult = 1.0f)`
- L166: `private class SimEntry`
- L169: `public float Av { get; set; }`
- L172: `private static List<Combatant> PredictTurnOrder(IEnumerable<Combatant> combatants, int steps = 6)`
- L218: `private Vector3 _savedCamPos = new(0, 11, 18); // Godot +Z points toward viewer`
- L236: `public bool EmbeddedInOverworld { get; set; }`
- L238: `public override void _Ready()`
- L255: `private void SetupLightingAndCamera()`
- L283: `private void SetupOverworld()`
- L314: `public Action<bool>? SetPrimaryTerrainVisible { get; set; }`
- L316: `private void SetupBattleArena()`
- L417: `private static Material CreateTacticalOverlayMaterial(Color tint)`
- L437: `private static ArrayMesh BuildConeWedgeMesh(float angleDeg, int segments = 16)`
- L464: `private void SetOverlayTint(Material? mat, Color tint)`
- L472: `private Color ResolveProjectionColor(SkillData? skill, ActiveZone anchor)`
- L490: `private void HideRangeProjection()`
- L504: `private void UpdateRangeProjection(ActiveZone anchor)`
- L594: `public IReadOnlyList<ActiveZone> GetZonesInProjection(ActiveZone anchor)`
- L652: `public void StageArenaAt(Vector3 centerWorldPos)`
- L665: `private void PositionBattleArenaSafely(Vector3 centerWorldPos)`
- L700: `private void RestorePrimaryTerrain()`
- L709: `public override void _ExitTree()`
- L713: `private void SetupHud()`
- L768: `private static Panel CreatePanel(Vector2 pos, Vector2 size, Color bgColor)`
- L782: `private static Label CreateLabel(string text, Vector2 pos, int fontSize, Color color)`
- L792: `private void LoadFromJson(string jsonStr)`
- L852: `private List<ActiveZone> GetActiveZones()`
- L864: `private async void AdvanceCtb()`
- L923: `private void UpdateCtbUi()`
- L935: `private void RefreshTargetUi()`
- L959: `private async void ExecutePlayerAttack(bool useSelectedSkill = false)`
- L1055: `private async void BlinkZone(ActiveZone zone, float duration)`
- L1073: `private (StandardMaterial3D? StdMat, ShaderMaterial? RydiaMat) CreateZoneMaterialPair(string enemyId, Color baseColor)`
- L1105: `private static Color GetMagicAccentColor(MagicSignature sig) =>`
- L1122: `private void ApplyZoneVisualState(ActiveZone zone)`
- L1174: `private void TriggerCameraShake(float duration, float magnitude)`
- L1182: `private sealed class SkillCatalogDto`
- L1188: `private void LoadSkills()`
- L1229: `private readonly List<SkillData> _partySkills = new()`
- L1245: `public float RiskMeter { get; private set; }`
- L1249: `public bool RhythmWindowActive { get; private set; }`
- L1250: `public bool RhythmResolved { get; private set; }`
- L1251: `public float RhythmProgress { get; private set; }`
- L1263: `public SkillData? SelectedSkill => _partySkills.Count > 0`
- L1280: `public void SelectSkill(int index)`
- L1287: `public IReadOnlyList<TurnPreviewEntry> PredictTurnOrderPreview(`
- L1338: `public int ComputeHitChance(ActiveZone z)`
- L1346: `public int ComputePredictedDamage(ActiveZone z)`
- L1353: `public void ExecutePlayerGuard()`
- L1376: `private void StartRhythmWindow(ActiveZone targetZone, int baseDmg, Combatant? actor, bool isParry)`
- L1390: `private void CancelRhythmWindow()`
- L1400: `public void TryTriggerRhythmInput()`
- L1441: `private void ApplyRhythmBonus(`
- L1475: `public void UseItemStub()`
- L1482: `public void RotateBenchStub()`
- L1489: `public void SelectZone(int index)`
- L1503: `[Export] public bool HidePrimaryTerrainInBattle { get; set; } = false;`
- L1505: `public void StartEncounter(EncounterRequest request)`
- L1541: `private async void EnterBattleFromRequest(EncounterRequest request)`
- L1628: `private async void EnterBattle()`
- L1645: `private void ExitBattle()`
- L1714: `public override void _Process(double delta)`
- L1753: `public override void _Input(InputEvent @event)`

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
- L25: `public int BrokenLimbCount { get; set; }`
- L28: `public int ReactionTriggers { get; set; }`
- L31: `public int TurnCount { get; set; }`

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

## .\systems\Combat\HitVfxSystem.cs
- L6: `public enum HitPopupKind`
- L21: `public partial class HitVfxSystem : Node3D`
- L23: `private sealed class PopupEntry`
- L34: `private sealed class SparkEntry`
- L46: `private sealed class FlashEntry`
- L56: `public static HitVfxSystem Instance { get; private set; }`
- L58: `[Export] public int PopupPoolSize { get; set; } = 24;`
- L59: `[Export] public int SparkPoolSize { get; set; } = 48;`
- L60: `[Export] public int FlashPoolSize { get; set; } = 12;`
- L70: `public override void _Ready()`
- L133: `public override void _ExitTree()`
- L139: `public override void _Process(double delta)`
- L210: `public void SpawnNumber(Vector3 worldPos, string text, HitPopupKind kind = HitPopupKind.Normal)`
- L249: `public void SpawnHitSparks(Vector3 worldPos, Vector3 normal, Color color, int count = 6, bool heavy = false)`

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
- L27: `public ShaderMaterial GetOrCreateEvolutionMaterial(string archetypeId, ZoneVisualContext zoneCtx)`
- L39: `public override void _Ready()`
- L47: `public void Prewarm(int count)`
- L60: `public OverworldMonsterNpc Acquire(`
- L92: `public void Release(OverworldMonsterNpc npc)`
- L108: `public void ReleaseAll()`
- L115: `public void ReleaseAllForDungeon(string dungeonInstanceId)`
- L130: `private void ParkNode(OverworldMonsterNpc npc)`
- L141: `private OverworldMonsterNpc CreateNewInstance()`

## .\systems\Combat\OverworldMonsterNpc.cs
- L14: `public partial class OverworldMonsterNpc : CharacterBody3D, IBusterTarget, ITargetable`
- L18: `public GameEntity Identity`
- L34: `public enum AiBehaviorMode`
- L48: `[Export] public string ArchetypeId { get; set; } = "iron_sentinel";`
- L51: `[Export] public string EncounterGroupOverride { get; set; } = string.Empty;`
- L55: `[Export] public string DungeonInstanceId { get; set; } = string.Empty;`
- L58: `[Export] public string RoomId { get; set; } = string.Empty;`
- L61: `[Export] public bool PersistDefeat { get; set; } = true;`
- L64: `[Export] public string PersistentSpawnKey { get; set; } = string.Empty;`
- L67: `[Export] public AiBehaviorMode BehaviorMode { get; set; } = AiBehaviorMode.Wander;`
- L68: `[Export] public float PatrolSpeed { get; set; } = 2.4f;`
- L69: `[Export] public float ChaseSpeed { get; set; } = 4.6f;`
- L70: `[Export] public float AggroRadius { get; set; } = 8.5f;`
- L71: `[Export] public float LeashRadius { get; set; } = 18.0f;`
- L72: `[Export] public float WanderRadius { get; set; } = 5.0f;`
- L73: `[Export] public float ContactTriggerRadius { get; set; } = 1.85f;`
- L74: `[Export] public Vector3[] PatrolOffsets { get; set; } = Array.Empty<Vector3>();`
- L77: `[Export] public NodePath EncounterBridgePath { get; set; } = new();`
- L78: `[Export] public string PlayerGroupName { get; set; } = "player";`
- L100: `private bool _isRoomActive = true; // Toggled by dungeon room managers to sleep off-screen rooms`
- L106: `public override void _Ready()`
- L132: `public void GroundToY(float terrainY)`
- L140: `public void InitializeSpawn(`
- L159: `public void ApplyEvolutionVisuals(`
- L183: `public void OnBusterHit(BusterHitContext hit)`
- L227: `private static MeshInstance3D? FindFirstMesh(Node root)`
- L241: `public void SetRoomActive(bool active)`
- L255: `public override void _PhysicsProcess(double delta)`
- L325: `private Vector3 ComputeChaseVelocity(Vector3 playerPos)`
- L332: `private Vector3 ComputeIdleOrPatrolVelocity(float dt)`
- L365: `private void PickNextWanderPoint()`
- L380: `private void BeginEncounterWithPlayer(Node3D player)`
- L421: `public async void ResetAfterRetreat(float graceSeconds = 2.5f)`

## .\systems\Combat\SkillData.cs
- L6: `public class SkillData`
- L46: `public MagicSignature Signature`
- L58: `public SkillData() { }`
- L60: `public SkillData(`

## .\systems\Core\Commands\GmToolCommands.cs
- L7: `public interface IGmCommand`
- L16: `public sealed record SpawnEncounterCommand(`
- L29: `public sealed record AdjustEconomyCommand(`
- L42: `public sealed record ModifyMiningNodeCommand(`
- L55: `public sealed record SeedExplorationHookCommand(`
- L67: `public sealed record RegisterDiscoveryCommand(`
- L84: `public sealed record AnnounceBarkCommand(`
- L96: `public sealed record GrantTagCommand(`
- L106: `public sealed record ShiftMoodCommand(`
- L115: `public sealed record TriggerMoodCueCommand(`
- L126: `public interface IGmCommandSink`
- L134: `public static class GmCommandAllowlist`
- L140: `public static bool IsAllowed(IGmCommand? command, out string reason)`
- L178: `public static string TruncateBark(string line) =>`

## .\systems\Core\Commands\LispCommandParser.cs
- L12: `public static class LispCommandParser`
- L14: `public static List<IGmCommand> ParseProgram(string sexp, long tick = 0, string rationale = "lisp_bridge")`
- L30: `private static void CollectCommands(object node, List<IGmCommand> output, ref long tick, string rationale)`
- L91: `private static List<string> Tokenize(string s)`
- L116: `private static object ParseForm(List<string> tokens, ref int pos)`
- L134: `private static float AsFloat(object o, float fallback) =>`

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
- L86: `public void SayTopic(string topic, string fallbackLine)`
- L107: `public void Say(string line)`
- L125: `public void GrantTag(string tag)`
- L140: `private static StandardMaterial3D CreateGlowMaterial()`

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

## .\systems\Entitlements\IQrCodeDecoder.cs
- L11: `public interface IQrCodeDecoder`
- L20: `public sealed class StubQrCodeDecoder : IQrCodeDecoder`
- L22: `public QrDecodeResult DecodeImage(Image image)`

## .\systems\MarchingHex\CubeGridSpec.cs
- L10: `public sealed class CubeGridSpec`
- L16: `public float VoxelScaleMeters { get; }`
- L19: `public CubeGridSpec(float voxelScaleMeters = 1.0f)`
- L24: `public static bool InBounds(int x, int y, int z) =>`
- L29: `public byte Get(int x, int y, int z) =>`
- L32: `public void Set(int x, int y, int z, byte materialIndex)`
- L38: `public void FillBox(int x0, int y0, int z0, int x1, int y1, int z1, byte materialIndex)`
- L56: `public void RotateLayerY90(int y, bool clockwise = true)`

## .\systems\MarchingHex\HexCoord.cs
- L14: `public readonly struct HexCoord : IEquatable<HexCoord>`
- L19: `public static readonly HexCoord[] NeighborOffsets =`
- L29: `public int Q { get; }`
- L30: `public int R { get; }`
- L33: `public HexCoord(int q, int r)`
- L49: `public HexCoord GetNeighbor(int directionIndex)`
- L55: `public int DistanceTo(HexCoord other)`
- L66: `public Vector3 ToWorld(float radiusMeters = DefaultRadiusMeters, float y = 0f)`
- L76: `public static HexCoord FromWorld(Vector3 worldPosition, float radiusMeters = DefaultRadiusMeters)`
- L84: `private static HexCoord RoundAxial(float fq, float fr)`
- L111: `public IEnumerable<HexCoord> Ring(int radius)`
- L135: `public ulong HashWithSeed(ulong seed)`
- L141: `public static ulong SplitMix64(ulong state)`

## .\systems\MarchingHex\MarchingHexField.cs
- L18: `public partial class MarchingHexField : Node3D`
- L21: `[Export] public NodePath TargetPath { get; set; } = new();`
- L22: `[Export] public int ActiveRadiusHex { get; set; } = 4;`
- L23: `[Export] public int RecycleRadiusHex { get; set; } = 6;`
- L24: `[Export] public int MaxCellsBuiltPerFrame { get; set; } = 4;`
- L25: `[Export] public float HexRadiusMeters { get; set; } = HexCoord.DefaultRadiusMeters;`
- L28: `[Export] public ulong WorldSeed { get; set; } = 133742UL;`
- L29: `[Export] public float VerticalOffsetMeters { get; set; } = -69.0f; // Offset below existing non-hex terrain`
- L30: `[Export] public float ElevationScaleMeters { get; set; } = 0.65f;`
- L31: `[Export] public float SkirtDepthMeters { get; set; } = 1.6f;`
- L32: `[Export] public float WaveAmplitudeMeters { get; set; } = 0.22f;`
- L33: `[Export] public float WaveSpeed { get; set; } = 1.4f;`
- L34: `[Export] public bool AnimateMarchingWave { get; set; } = true;`
- L35: `[Export] public bool CreateCollisionShapes { get; set; } = true;`
- L38: `[Export] public Material? SurfaceMaterialOverride { get; set; }`
- L39: `[Export] public string SurfaceShaderPath { get; set; } = "res://shaders/rydia_surface.gdshader";`
- L41: `private sealed class HexCellSlot`
- L43: `public required MeshInstance3D MeshNode { get; init; }`
- L44: `public StaticBody3D? ColliderBody { get; init; }`
- L45: `public CollisionShape3D? ColliderShape { get; init; }`
- L46: `public HexCoord? AssignedHex { get; set; }`
- L62: `public override void _Ready()`
- L74: `public override void _Process(double delta)`
- L87: `private void RefreshStreamWindow(bool forceCenterUpdate)`
- L135: `private void ProcessBuildBudget()`
- L162: `public void ClampTuning()`
- L172: `public void RebuildVisibleHexes()`
- L185: `private void UpdateMarchingWaveOffsets()`
- L220: `public void SetArenaActive(bool active)`
- L230: `private static void ApplySlotActiveState(HexCellSlot slot, bool active)`
- L240: `private HexCellSlot AcquireSlot()`
- L277: `private void RecycleSlot(HexCoord coord)`
- L293: `private void PopulateHexSlot(HexCellSlot slot, HexCoord coord)`
- L312: `private ArrayMesh BuildMarchingTriangleHexMesh(HexCoord coord)`
- L396: `private static void AddSkirtVertex(SurfaceTool st, Vector3 pos, Vector3 normal, Color color, Vector2 uv)`
- L405: `public float SampleHexHeight(HexCoord coord)`
- L413: `public float SampleHexHeightAtWorld(Vector3 worldPos) =>`
- L416: `private float SampleDeterministicElevation(HexCoord coord)`
- L423: `private float SampleVertexJitter(HexCoord coord, int cornerIndex)`
- L430: `public void SetTargetNode(Node3D? target)`
- L436: `public void RefreshPaletteForCurrentZone()`
- L444: `private Material ResolveSurfaceMaterial()`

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

## .\systems\Ships\ShipAiAgentProfile.cs
- L11: `public sealed record ShipAiAgentProfile(`
- L22: `public static ShipAiAgentProfile FromDefinition(ShipAiDefinition def, int worldSeed = 1337)`
- L45: `public static ShipAiAgentProfile FromCodename(string codename, int worldSeed = 1337)`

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
- L6: `public static class ShipAssembler`
- L8: `public static Node3D BuildHull(ShipConfig config, ZoneVisualContext? zoneCtx = null)`

## .\systems\Ships\ShipYard.cs
- L10: `public enum ShipPartSlot { Core, Wings, Prow, Utility, Pylon }`
- L14: `public sealed record ShipConfig(`
- L26: `public static class ShipYard`
- L28: `private static readonly string[] KnownFlux =`
- L32: `public static CreativeSeedDescriptor ToDescriptor(this FrioFusionSeed seed, EntityKind kind = EntityKind.Player) =>`
- L51: `public static ShipConfig BuildFromDescriptor(CreativeSeedDescriptor desc, int? worldSeedOverride = null)`
- L81: `public static ShipConfig InstallPart(ShipConfig ship, ShipPartSlot slot, CharItem partItem, string meshStyle = "upgraded")`

## .\systems\Ships\ShipYardCubeBuilder.cs
- L14: `public readonly record struct CubeHullSeed(`
- L25: `public static class ShipYardCubeBuilder`
- L32: `public static CubeGridSpec BuildCubeGridSpec(CubeHullSeed seed, float voxelScaleMeters = 1.0f)`
- L63: `public static MeshInstance3D BuildStarterCubeHull(`
- L133: `private static void EmitQuad(SurfaceTool st, Vector3 origin, Vector3 uVec, Vector3 vVec, Vector3 normal, Color color)`
- L151: `private static void AddVertex(SurfaceTool st, Vector3 pos, Vector3 normal, Color color, Vector2 uv)`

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

## .\systems\SpitefulCartography\CartographyDebugOverlay.cs
- L10: `public partial class CartographyDebugOverlay : CanvasLayer`
- L15: `public override void _Ready()`
- L30: `public override void _UnhandledInput(InputEvent @event)`
- L41: `public override void _Process(double delta)`

## .\systems\SpitefulCartography\CartographySettings.cs
- L6: `public enum CartographyGuardrailMode`
- L18: `public sealed class CartographySettings`
- L24: `public static CartographySettings Instance`
- L51: `public int GetClampedMicroScatterCount(int baseCount = GroundMicroScatter.DefaultInstanceCount) =>`
- L54: `public void ClampAll()`
- L64: `public void ResetToDefaults()`
- L81: `public void Load()`
- L101: `public void Save()`

## .\systems\SpitefulCartography\CheckerboardPocketScheduler.cs
- L12: `public struct DirtyBounds3I`
- L18: `public void Clear()`
- L25: `public void Expand(int x, int y, int z, int dim)`
- L49: `public void ExpandAll(int dim)`
- L61: `public sealed class CheckerboardPocketScheduler`
- L64: `public const int SubSize = VoxelPocketVolume.SubVolumeSize; // 16`
- L65: `public const int MaxTravelPerTick = SubSize / 2;            // 8 voxels max displacement`
- L76: `private readonly int[] _wakeFlags; // Atomic 0/1 flags merged cleanly at each phase barrier`
- L79: `public CheckerboardPocketScheduler(int dim = VoxelPocketVolume.DefaultDim)`
- L90: `public int ActiveSubChunkCount`
- L102: `public void WakeAll(int dim)`
- L111: `public void WakeVoxel(int x, int y, int z, int dim)`
- L120: `public void ClearAll()`
- L133: `public int StepCheckerboardParallel(VoxelPocketVolume volume)`
- L197: `public int StepSingleThreaded(VoxelPocketVolume volume)`
- L219: `private int StepSubChunk(VoxelPocketVolume volume, int subId)`
- L294: `private void WakeNeighborsOnMove(int x, int y, int z, int dim)`
- L306: `private void MarkWake(int x, int y, int z, int dim)`

## .\systems\SpitefulCartography\ContourExtrusionForge.cs
- L11: `public static class ContourExtrusionForge`
- L20: `public static bool IsActiveForCell(int cellX, int cellZ, int centerX, int centerZ) =>`
- L27: `public static List<Vector2> SimplifyDouglasPeucker(IReadOnlyList<Vector2> points, float epsilon)`
- L48: `private static void RdpStep(IReadOnlyList<Vector2> pts, int first, int last, float epsSq, bool[] keep)`
- L93: `public sealed class FifoDebrisPoolTracker<T>`
- L102: `public FifoDebrisPoolTracker(int capacity = 16)`
- L107: `public IReadOnlyList<T> SetCapacity(int newCapacity)`
- L116: `public bool TryPush(T item, out T? evicted)`
- L132: `public List<T> ClearAll()`

## .\systems\SpitefulCartography\DestructibleScatterBody.cs
- L12: `public partial class DestructibleScatterBody : StaticBody3D, IBusterTarget`
- L14: `public int SlotIndex { get; set; }`
- L18: `public Action<int, BusterHitContext> OnHit { get; set; }`
- L20: `public override void _Ready()`
- L32: `public void OnBusterHit(BusterHitContext hit)`

## .\systems\SpitefulCartography\DualSpeedPocketMesher.cs
- L10: `public enum PocketMeshState`
- L21: `public sealed class PocketMeshBuildResult`
- L23: `public required long Version { get; init; }`
- L24: `public required bool IsGreedy { get; init; }`
- L25: `public required Vector3[] Vertices { get; init; }`
- L26: `public required Vector3[] Normals { get; init; }`
- L27: `public required int[] Indices { get; init; }`
- L28: `public required Vector3[] CollisionFaces { get; init; }`
- L36: `public sealed class VoxelPocketVolume`
- L40: `public const int SubVolumesPerAxis = DefaultDim / SubVolumeSize; // 3`
- L41: `public const int SubVolumeCount = SubVolumesPerAxis * SubVolumesPerAxis * SubVolumesPerAxis; // 27`
- L46: `public int Dim { get; }`
- L47: `public float VoxelSize { get; }`
- L48: `public byte[] Voxels { get; }`
- L49: `public long Version { get; private set; }`
- L51: `public float SettleTimer { get; private set; }`
- L52: `public bool CollisionDirty { get; private set; }`
- L53: `public int CollisionDeferredFrames { get; private set; }`
- L57: `public VoxelPocketVolume(int dim = DefaultDim, float voxelSize = 1.0f)`
- L69: `public byte Get(int x, int y, int z)`
- L76: `public bool Set(int x, int y, int z, byte voxelId)`
- L102: `public void Tick(float deltaSeconds, bool inPlayerProximity)`
- L121: `public bool ShouldFlushCollisionNow(bool inPlayerProximity) =>`
- L126: `public bool TryConsumeSubDirty(int sx, int sy, int sz)`
- L134: `public void ClearCollisionDirty()`
- L141: `public void MarkCleanIfVersion(long builtVersion)`
- L151: `public (byte[] Copy, long Version, int Dim, float VoxelSize) CreateSnapshot()`
- L158: `public bool TryApplyGreedyResult(PocketMeshBuildResult result) =>`
- L161: `private void MarkSubVolumeDirty(int x, int y, int z)`
- L177: `public static class DualSpeedPocketMesher`
- L183: `private static int[] EnsureMask(int size)`
- L193: `public static PocketMeshBuildResult BuildCulledMesh(VoxelPocketVolume volume) =>`
- L201: `public static Vector3[] BuildSubVolumeCollisionFaces(VoxelPocketVolume volume, int sx, int sy, int sz)`
- L214: `private static PocketMeshBuildResult BuildCulledRegion(`
- L294: `public static PocketMeshBuildResult BuildGreedyMesh(byte[] voxels, int dim, float voxelSize, long version)`

## .\systems\SpitefulCartography\ForgeTransitionAtlas.cs

## .\systems\SpitefulCartography\GroundMicroScatter.cs
- L11: `public static class GroundMicroScatter`
- L13: `public const int DefaultInstanceCount = 260; // Within 200–350 RX 6800 chunk budget`
- L19: `private static PrismMesh GetSharedMesh()`
- L45: `public static MultiMeshInstance3D PopulateOrCreate(`
- L197: `public static int UpdateDirtyRect(`
- L248: `public static void Park(MultiMeshInstance3D node)`
- L259: `private static Color SampleRow(Color[] palette, int row, int col)`

## .\systems\SpitefulCartography\HerringboneTileSelector.cs
- L5: `public enum HerringboneOrientation`
- L17: `public readonly record struct HerringboneTileInfo(`
- L35: `public static class HerringboneTileSelector`
- L43: `public static HerringboneTileInfo GetTileForCell(`
- L104: `private static int HashEdge(int worldSeed, string zoneId, char axis, int ex, int ey, int colorCount)`

## .\systems\SpitefulCartography\HerringboneWangBlueprint.cs
- L6: `public enum RuinTileRole : byte`
- L15: `public enum RuinOrientation : byte`
- L21: `public readonly record struct RuinBlueprintTile(`
- L38: `public readonly record struct RuinBlueprintAnchor(`
- L50: `public sealed class RuinBlueprint`
- L52: `public const int EdgeColorCount = 5; // OpenGround, ColonnadeWall, PlazaEdge, BreachPath, AnomalySocket`
- L55: `public int WorldSeed { get; }`
- L56: `public string ZoneId { get; }`
- L57: `public int CellX { get; }`
- L58: `public int CellZ { get; }`
- L59: `public float ChunkWorldSize { get; }`
- L60: `public float TileSize { get; }`
- L61: `public int TilesPerAxis { get; }`
- L63: `public IReadOnlyList<RuinBlueprintAnchor> ClusterAnchors { get; }`
- L64: `public IReadOnlyList<RuinBlueprintAnchor> AnomalyPoints { get; }`
- L68: `internal RuinBlueprint(`
- L92: `public RuinTileRole SampleTileRole(float localX, float localZ)`
- L99: `public bool IsWallOrEdge(float localX, float localZ)`
- L105: `public bool IsCourtyardOrBreach(float localX, float localZ)`
- L112: `public static class HerringboneWangBlueprint`
- L121: `public static bool ShouldUseRuinBlueprint(int worldSeed, string? zoneId, int cellX, int cellZ, float ratio = 0.75f)`
- L134: `public static bool ShouldUseRuinBlueprintForSite(int worldSeed, string? siteId)`
- L144: `public static RuinBlueprintTile GetTileForGlobalCell(int worldSeed, string? zoneId, int tx, int tz)`
- L192: `public static RuinBlueprint BuildForChunk(`
- L257: `private static RuinTileRole DeriveRole(`
- L287: `private static int HashEdge(int worldSeed, string? zoneId, char axis, int ex, int ey)`
- L293: `private static int PosMod(int x, int m)`
- L300: `private static ulong SplitMix64(ulong seed)`
- L311: `private static ulong Fnv1a64(string? value)`
- L330: `private static ulong CombineSeed64(ulong seed, string key) =>`

## .\systems\SpitefulCartography\LithoForgeBasalt.cs
- L11: `public enum CoarseNeighborFlags`
- L24: `public static class LithoForgeBasalt`
- L26: `public struct ChunkData`
- L40: `public static ChunkData Forge(int seed, int gridSize, float cellSize, float padRadius = 0f)`
- L45: `public static ChunkData Forge(`
- L200: `public static ConcavePolygonShape3D? ForgeLocalCollision(`
- L253: `public static ConcavePolygonShape3D? ForgeFullChunkCollision(`
- L259: `public static float SampleWorldHeight(int seed, float x, float z, float padRadius = 0f)`
- L276: `public static void AppendSkirts(`
- L309: `private static void StitchBorders(float[,] heights, int vertsPerSide, CoarseNeighborFlags coarseEdges)`
- L330: `public static bool IsInsideCaveEntrance(`
- L372: `public enum CoarseNeighborFlags`
- L385: `public static class LithoForgeBasalt`
- L387: `public struct ChunkData`
- L396: `public ArrayMesh? EntranceHoleMesh;  // Trimesh for cave/dungeon openings`
- L410: `public static ChunkData Forge(int seed, int gridSize, float cellSize, float padRadius = 0f)`
- L418: `public static ChunkData Forge(`
- L580: `public static ConcavePolygonShape3D? ForgeLocalCollision(`
- L633: `public static ConcavePolygonShape3D? ForgeFullChunkCollision(`
- L639: `public static float SampleWorldHeight(int seed, float x, float z, float padRadius = 0f)`
- L656: `public static void AppendSkirts(`
- L690: `private static void StitchBorders(float[,] heights, int vertsPerSide, CoarseNeighborFlags coarseEdges)`
- L721: `public static bool IsInsideCaveEntrance(`

## .\systems\SpitefulCartography\OvergrownVaultBuilder.cs
- L7: `public sealed class VaultLayout`
- L9: `public float ApproachYaw { get; init; }`
- L10: `public float DoorwayHalfWidth { get; init; }`
- L11: `public float DoorwayHeight { get; init; }`
- L12: `public float DomeRadius { get; init; }`
- L22: `public static class OvergrownVaultBuilder`
- L30: `public static bool ShouldUseOvergrownVault(int worldSeed, string? zoneId, int cellX, int cellZ, float ratio = 0.85f)`
- L44: `public static bool ShouldUseOvergrownVaultForSite(int worldSeed, string? siteId)`
- L53: `public static bool IsInsideDoorwayCorridor(float localX, float localZ, float doorwayHalfWidth, float throatRadius)`
- L64: `public static VaultLayout BuildVaultLayout(`
- L123: `public static RawSpherifiedMesh BuildVaultDomeRawMesh(`
- L181: `private static ulong SplitMix64(ulong seed)`
- L192: `private static ulong Fnv1a64(string? value)`
- L211: `private static ulong CombineSeed64(ulong seed, string key) =>`

## .\systems\SpitefulCartography\OvergrownVaultPool.cs
- L10: `public sealed class OvergrownVaultPool`
- L12: `public sealed class VaultSlot`
- L28: `public OvergrownVaultPool(`
- L99: `public VaultSlot Claim(int variantIndex, Vector3 worldPos, float yawRadians, List<Vector3> crystalLocalPoints, int seed, Color accentColor)`
- L135: `public static void Release(VaultSlot slot)`

## .\systems\SpitefulCartography\PainterAdeptRydia.cs
- L7: `public readonly record struct RydiaBiomePrompt(`
- L17: `public static class PainterAdeptRydia`
- L26: `private static string BuildSurfaceCacheKey(ZoneVisualContext ctx)`
- L39: `private static Shader GetBiomeShader()`
- L52: `public static ShaderMaterial CreateBiomeMaterial(int seed)`
- L61: `public static ShaderMaterial CreateBiomeMaterial(ZoneVisualContext ctx)`
- L69: `public static void UpdateBiomeMaterial(ShaderMaterial material, ZoneVisualContext ctx)`
- L107: `public static ShaderMaterial CreateBiomeMaterial(RydiaBiomePrompt prompt)`
- L180: `public static void ApplyBiomeColor(GeometryInstance3D geometry, int seed)`
- L191: `public static ShaderMaterial GetOrCreateSurfaceMaterial(`
- L226: `public static Vector3 ComputeTagWeights(ZoneVisualContext ctx, out int motifSeed)`
- L276: `public static void RefreshZoneSurfaceMaterial(ShaderMaterial material, ZoneVisualContext ctx)`
- L302: `public static float ResolveTagDrivenGridRes(IReadOnlyCollection<string> tags)`
- L324: `public static ShaderMaterial CreateVoxelSurfaceMaterial(`
- L409: `public static void PushBeacons(ShaderMaterial mat, IReadOnlyList<Vector4> beacons)`
- L426: `public static void ApplyVoxelSurface(GeometryInstance3D target, ShaderMaterial sharedMat, int seed)`
- L438: `public static void ApplySurfacePaletteShift(GeometryInstance3D geometry, int shift)`

## .\systems\SpitefulCartography\PaletteMaterialTable.cs
- L6: `public enum PhysicalMaterialType`
- L19: `public enum MaterialReactiveFlags`
- L30: `public enum DestructibilityTier`
- L42: `public readonly record struct MaterialEntry(`
- L58: `public static class PaletteMaterialTable`
- L63: `public static readonly MaterialEntry Fallback = new(`
- L74: `public static MaterialEntry[] BuildForTheme(string? themeTag)`
- L204: `public static MaterialEntry[] BuildForTheme8x8(string? themeTag)`
- L304: `public static MaterialEntry GetSafe(IReadOnlyList<MaterialEntry>? table, int index)`
- L317: `public static bool CanBreak(MaterialEntry entry, float toolPower, out float effectiveDamage)`

## .\systems\SpitefulCartography\PixelPaletteForge.cs
- L15: `public static class PixelPaletteForge`
- L17: `public enum StyleProfile { Zelda, SF2Anime }`
- L19: `public struct PaletteData`
- L23: `public string ThemeTag;              // e.g., "volcanic", "frost", "aether", "lush"`
- L24: `public int Width;                    // 4 for legacy 4x4 LUT, 8 for extended 8x8 LUT`
- L25: `public int Height;                   // 4 for legacy 4x4 LUT, 8 for extended 8x8 LUT`
- L26: `public Color[] Colors;               // 16 colors (4x4) or 64 colors (8x8)`
- L27: `public MaterialEntry[] Materials;    // 16 entries (4x4) or 64 entries (8x8) aligned 1:1 with Colors`
- L28: `public ImageTexture Texture;         // RGBA8 LUT ready to hand to a shader`
- L29: `public ImageTexture MaterialLutTexture; // Companion 4x4 or 8x8 RGBA8: R=rough, G=emissive, B=reflect, A=bump`
- L40: `public static PaletteData ForZone(`
- L58: `public static PaletteData ForContext(ZoneVisualContext ctx)`
- L95: `public static PaletteData ForZone8x8(`
- L113: `public static PaletteData ForContext8x8(ZoneVisualContext ctx)`
- L147: `public static Color Quantize(Color c, PaletteData data)`
- L168: `private static Color[] BuildColors(StyleProfile profile, int seed)`
- L181: `private static Color[] ApplyTheme(Color[] c, string themeTag, StyleProfile profile)`
- L204: `private static Color[] BuildColors(StyleProfile profile, int seed, string themeTag)`
- L221: `private static Color[] ApplyVolcanicTheme(Color[] c, StyleProfile profile)`
- L240: `private static Color[] ApplyFrostTheme(Color[] c, StyleProfile profile)`
- L259: `private static Color[] ApplyAridTheme(Color[] c, StyleProfile profile)`
- L274: `private static Color[] ApplyAetherTheme(Color[] c, StyleProfile profile)`
- L289: `private static Color[] ApplyRuinTheme(Color[] c, StyleProfile profile)`
- L299: `private static Color[] ApplyDefenderTheme(Color[] c, StyleProfile profile)`
- L314: `private static Color[] ApplyLunarTheme(Color[] c)`
- L323: `private static Color[] ApplySolarTheme(Color[] c)`
- L332: `private static Color[] ApplyFungalTheme(Color[] c)`
- L341: `private static Color[] ApplyCorruptedTheme(Color[] c)`
- L350: `private static Color[] ApplyOceanicTheme(Color[] c)`
- L359: `private static Color[] ApplyCopperTheme(Color[] c)`
- L368: `private static Color[] ApplyTerraTheme(Color[] c)`
- L378: `private static Color[] ApplyAstralTheme(Color[] c)`
- L388: `private static Color[] ApplyVoidTheme(Color[] c)`
- L398: `public static string ResolveThemeTag(ZoneVisualContext ctx)`
- L401: `private static string ResolveDominantTheme(`
- L466: `private static ImageTexture BuildTexture(Color[] colors)`
- L482: `private static Color[] BuildColors8x8(Color[] base16, StyleProfile profile, int seed, string themeTag)`
- L566: `private static ImageTexture BuildTexture8x8(Color[] colors64)`
- L581: `private static Color[] ZeldaPalette(RandomNumberGenerator rng)`
- L612: `private static Color[] SF2AnimePalette(RandomNumberGenerator rng)`
- L643: `private static float[] ToLab(Color c)`
- L658: `private static float SrgbToLinear(float v)`
- L663: `private static float LabF(float v)`

## .\systems\SpitefulCartography\PixelTileRecipeForge.cs
- L11: `public static class PixelTileRecipeForge`
- L19: `public static ImageTexture GetOrBakeNoiseTex(int worldSeed, string zoneId, int size = 32)`
- L49: `public static ImageTexture GetOrBakeTileIndexTex(int worldSeed, string zoneId, int size = 32)`
- L77: `public static void ClearCaches()`
- L87: `public static ImageTexture BuildMaterialLutTexture(IReadOnlyList<MaterialEntry> materials)`
- L96: `public static ImageTexture BuildMaterialLutTexture8x8(IReadOnlyList<MaterialEntry> materials)`
- L101: `private static ImageTexture BuildMaterialLutTextureGrid(IReadOnlyList<MaterialEntry> materials, int width, int height)`
- L123: `public static Image ForgeNormalMapFromIndices(`
- L170: `public static Image ForgeNormalMapFromIndices(int[,] indexGrid, int`
- L175: `static float IndexToHeight(int idx) => idx switch`

## .\systems\SpitefulCartography\SkylineClusterSpawner.cs
- L10: `public readonly record struct SkylineClusterRecipe(`
- L15: `public static SkylineClusterRecipe Default(int worldSeed, string zoneId) => new(`
- L24: `public static class SkylineClusterSpawner`
- L26: `public struct ClusterHandle`
- L33: `public static bool TrySpawnCluster(`
- L199: `public static void RecycleCluster(List<SkylineScatter.ScatterSlot> pool, in ClusterHandle handle)`
- L221: `public static float Halton(int index, int baseValue)`
- L234: `private static Color SamplePalette(Color[] palette, int index)`

## .\systems\SpitefulCartography\SkylineScatter.cs
- L10: `public partial class SkylineScatter : Node3D`
- L12: `public sealed class ScatterSlot`
- L33: `[Export] public int PoolSize { get; set; } = 64;`
- L34: `[Export] public float SpawnRadius { get; set; } = 192f;`
- L35: `[Export] public float RecycleRadius { get; set; } = 320f;`
- L36: `[Export] public float ScatterCellSize { get; set; } = 64f;`
- L38: `[Export] public float GrowInDurationSeconds { get; set; } = 0.65f;`
- L41: `public System.Func<float, float, float> SampleTerrainHeight { get; set; }`
- L44: `public Node3D Target { get; set; }`
- L46: `private sealed class FloatingSlot`
- L57: `[Export] public int FloatingPoolSize { get; set; } = 16;`
- L77: `public override void _Ready()`
- L139: `private void HandleSlotHit(int slotIndex, BusterHitContext hit)`
- L176: `private void ShatterSlot(ScatterSlot slot, Vector3 hitPoint, Vector3 hitNormal, Color color)`
- L215: `protected virtual void TrySpawnLootDrop(Vector3 worldPos, string persistKey, float maxHp) { }`
- L217: `private void SpawnDebrisBurst(Vector3 worldPos, Vector3 normal, Color color, int count, float forceScale)`
- L246: `public override void _PhysicsProcess(double delta)`
- L341: `private void EnsureScatter(Vector2I cell)`
- L519: `public void RebuildForZone(CelestialHearts2.Systems.Zones.Zone zone, IReadOnlyCollection<string> tags)`
- L575: `private void ReleaseScatter(Vector2I cell)`
- L612: `private void TrySpawnFloatingBody(Vector2I cell)`
- L680: `private bool HasFreeSlot()`
- L687: `private ScatterSlot ClaimFreeSlot()`
- L700: `private static StandardMaterial3D CreateBeaconMaterial(Color accent)`
- L727: `public partial class SkylineScatter : Node3D`
- L729: `private struct ScatterSlot`
- L736: `[Export] public int PoolSize { get; set; } = 24;`
- L737: `[Export] public float SpawnRadius { get; set; } = 128f;`
- L738: `[Export] public float RecycleRadius { get; set; } = 256f;`
- L739: `[Export] public float ScatterCellSize { get; set; } = 32f;`
- L742: `public Node3D Target { get; set; }`
- L749: `public override void _Ready()`
- L787: `public override void _PhysicsProcess(double delta)`
- L813: `private void EnsureScatter(Vector2I cell)`
- L854: `private void ReleaseScatter(Vector2I cell)`
- L863: `private int GetFreeSlot()`
- L878: `private static StandardMaterial3D CreateBeaconMaterial(Color accent)`

## .\systems\SpitefulCartography\SpherifiedCubeMath.cs
- L7: `public enum SpherifiedBodyKind : byte`
- L13: `public readonly record struct SpherifiedBodyProfile(`
- L24: `public static SpherifiedBodyProfile DefaultAsteroid(int subdivisions = 10) => new(`
- L34: `public static SpherifiedBodyProfile DefaultMonolith(int subdivisions = 10) => new(`
- L47: `public sealed class RawSpherifiedMesh`
- L61: `public static class SpherifiedCubeMath`
- L64: `private static readonly (Vector3 N, Vector3 U, Vector3 V)[] FaceFrames =`
- L77: `public static Vector3 CubeToUnitSphere(Vector3 c)`
- L91: `public static float SampleDisplacement(Vector3 unitDir, int seed, in SpherifiedBodyProfile profile)`
- L115: `public static RawSpherifiedMesh BuildRawMesh(int seed, in SpherifiedBodyProfile profile)`
- L221: `private static void EmitTriangleOutward(List<Vector3> verts, List<int> indices, int i0, int i1, int i2, Vector3 faceHint)`
- L244: `private static void EmitFlatTriangleOutward(`
- L269: `private static float Sample3DFbm01(float x, float y, float z, int seed, int octaves)`
- L286: `private static float ValueNoise3D(float x, float y, float z, int seed)`
- L316: `private static float Hash01(int x, int y, int z, int seed)`

## .\systems\SpitefulCartography\SpherifiedCubeMeshForge.cs
- L10: `public static class SpherifiedCubeMeshForge`
- L12: `public readonly record struct SpherifiedBank(`
- L17: `public static ArrayMesh BuildArrayMesh(int seed, in SpherifiedBodyProfile profile, out SurfaceAnchor[] surfaceSamples)`
- L52: `public static SpherifiedBank BakeZoneBank(`

## .\systems\SpitefulCartography\SpitefulCartographer.cs
- L17: `public partial class SpitefulCartographer : Node3D`
- L19: `[Export] public bool Enable3DPockets { get; set; } = true;`
- L20: `[Export] public float ChunkCellSize { get; set; } = 8.0f;`
- L21: `[Export] public float ChunkGridSize { get; set; } = 32.0f;`
- L24: `private const int MaxPocketsPerChunk = 8; // Allow multiple pockets/caves per chunk`
- L28: `public struct ChunkPair`
- L33: `public MeshInstance3D? PocketMeshInstance;  // Child mesh for pocket/cave sites (local space)`
- L34: `public CollisionShape3D? PocketColShape;  // Collision shape for pocket mesh`
- L35: `public MultiMeshInstance3D? CrystalMultiMesh;  // Crystal anomaly spire cluster`
- L36: `public Node? PocketMeshNode;  // Reference to spawned pocket mesh (for cleanup)`
- L37: `public MultiMeshInstance3D? AnomalySpireNode;  // Reference to crystal anomaly spire (for cleanup)`
- L38: `public MultiMeshInstance3D? MicroScatter;  // Pooled ground micro-scatter (no lights/shadows)`
- L39: `public LithoForgeBasalt.ChunkData? CachedChunkData; // Cached render-only ChunkData for lazy collision promotion`
- L41: `public ArrayMesh? HoleMesh;  // Mesh for pocket/cave sites`
- L42: `public Node3D Root;  // Parent node that positions both Mesh and Body together`
- L73: `public Node3D Target { get; set; }`
- L80: `public override void _Ready()`
- L118: `public override void _ExitTree()`
- L129: `private void OnCartographySettingsChanged()`
- L146: `private void OnBusterShotHit(BusterHitContext hit)`
- L189: `private void SpawnDebrisBurst(Vector3 worldPos, Vector3 normal, Color color, int count)`
- L218: `public override void _PhysicsProcess(double delta)`
- L344: `private void EnsureChunk(Vector2I cell)`
- L367: `private void PromoteChunkCollision(Vector2I cell, ref ChunkPair pair, float chunkWorldSize)`
- L388: `public void RebuildForZone(CelestialHearts2.Systems.Zones.Zone zone, Vector3 arrivalWorldPos)`
- L436: `private ZoneVisualContext BuildTerrainVisualContext(CelestialHearts2.Systems.Zones.Zone zone, out List<string> terrainTags)`
- L474: `public void SpawnChunk(Vector2I cell, LithoForgeBasalt.ChunkData data)`
- L670: `public void RefreshPocketsForActiveChunks()`
- L685: `private void TrySpawnPocketsForChunk(Vector2I cell, ref ChunkPair pair, CelestialHearts2.Systems.Zones.Zone? _zone)`
- L784: `private void TrackChunkSite(Vector2I cell, string siteId)`
- L798: `private void SpawnPocketMesh(WorldFeatureSite site, ArrayMesh holeMesh)`
- L818: `private void SpawnCrystalAnomalies(WorldFeatureSite site, ArrayMesh holeMesh)`
- L842: `private MultiMeshInstance3D? CreateAnomalySpireCluster(List<Vector3> anomalies, Vector3 origin)`
- L858: `public void RecycleChunk(Vector2I cell)`
- L939: `private ChunkPair GetOrCreatePair()`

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
- L613: `public static ArrayMesh? CommitPocketBuildMainThread(PocketMeshBuildResult result)`
- L643: `public static void ApplyCollisionFacesMainThread(ConcavePolygonShape3D shape, System.Numerics.Vector3[] faces)`
- L658: `private static void EmitSanitizedQuad(`
- L677: `private static void TryEmitTriangle(`

## .\systems\SpitefulCartography\TerrainDeltaRegistry.cs
- L8: `public enum EditOp { Carve, Fill, Flatten }`
- L10: `public sealed record TerrainEditStamp(`
- L17: `public sealed class TerrainDeltaRegistry`
- L26: `public long Version { get; private set; }`
- L32: `public bool TryConsumeDirtyRect(Vector2I cell, out Rect2I localRect)`
- L45: `public IEnumerable<Vector2I> ApplyStamp(TerrainEditStamp stamp, float chunkWorldSize)`
- L87: `public IReadOnlyList<TerrainEditStamp> GetStampsForChunk(Vector2I cell) =>`
- L94: `public bool TryApplyStampWithMaterial(`
- L121: `public TerrainEditOutcome TryApplyDelta(`
- L208: `public void ResetDeltasForCells(IEnumerable<Vector2I> cells)`
- L220: `public static MaterialEntry QueryMaterial(IReadOnlyList<MaterialEntry> materials, int paletteIndex) =>`

## .\systems\SpitefulCartography\TerrainGuardrails.cs
- L6: `public enum DeltaResult`
- L15: `public enum TerrainStatusFlags`
- L26: `public readonly record struct ProtectedAnchorVolume(`
- L35: `public readonly record struct TerrainEditOutcome(`
- L43: `public readonly record struct TerrainTelegraphEvent(`
- L53: `public enum SiteEncounterPhase`
- L66: `public sealed class TimedSiteEncounter`
- L68: `public string SiteId { get; }`
- L70: `public int TotalTargets { get; }`
- L71: `public int CollectedTargets { get; private set; }`
- L72: `public float RemainingSeconds { get; private set; }`
- L73: `public int PrepCarvesCount { get; private set; }`
- L74: `public bool NeedsDeltaFlush { get; private set; }`
- L76: `public TimedSiteEncounter(string siteId, int totalTargets)`
- L82: `public void RecordPrepCarve()`
- L88: `public void TriggerAlarm(float countdownSeconds)`
- L97: `public void CollectTarget()`
- L106: `public bool TryCompleteEscape()`
- L115: `public void Tick(float deltaSeconds)`
- L128: `public void Reset()`
- L144: `public sealed class TerrainGuardrailCore`
- L155: `public static Dictionary<string, string> BuildTelegraphActionContext(in TerrainTelegraphEvent evt) => new()`
- L167: `public Action<string, string, IReadOnlyDictionary<string, string>>? OnTelegraphAction { get; set; }`
- L169: `public void NotifyTelegraph(in TerrainTelegraphEvent evt)`
- L181: `public int ClearAnchorsForSite(string siteId) =>`
- L184: `public TerrainEditOutcome EvaluateEdit(`

## .\systems\SpitefulCartography\WorldFeatureManifest.cs
- L6: `public enum FeatureKind { Cave, CliffOverhang, Shrine, Dungeon, Ruins }`
- L14: `public sealed record WorldFeatureSite(`
- L25: `public sealed class WorldFeatureManifest`
- L35: `public void SayAboutFeature(WorldFeatureSite site, string fallbackLine)`
- L41: `public IEnumerable<WorldFeatureSite> GetSitesInBounds(Rect2 xzBounds)`

## .\systems\SpitefulCartography\WorldSiteDirector.cs
- L10: `public static class WorldSiteDirector`
- L12: `public static WorldFeatureManifest BuildZoneManifest(`

## .\systems\TerminalGui\GmAnnouncementOverlay.cs
- L12: `public partial class GmAnnouncementOverlay : CanvasLayer`
- L24: `public override void _Ready()`
- L72: `public override void _ExitTree()`
- L79: `public override void _Process(double delta)`
- L111: `private void OnAnnounced(string line)`
- L153: `private void OnActionEmitted(ActionEventPayload evt)`

## .\systems\TerminalGui\GmDebugDeck.cs
- L12: `public partial class GmDebugDeck : CanvasLayer`
- L21: `private int _gridResIdx = 2; // Default 16`
- L39: `public override void _Ready()`
- L307: `public override void _UnhandledInput(InputEvent @event)`
- L323: `public override void _Process(double delta)`
- L335: `private void Dispatch(IGmCommand cmd)`
- L351: `private void RefreshStatus()`
- L371: `private string NextId(string prefix)`
- L377: `private void ApplyRydiaShaderParam(string paramName, Variant value)`
- L388: `private static void ApplyParamRecursive(Node node, string paramName, Variant value, ref int updated)`
- L400: `private void ToggleSortieCard()`
- L419: `private void ToggleProgressionTree()`
- L425: `private void ApplyCrtParam(string paramName, Variant value)`
- L434: `private void UpdateCrtStatusLabel(bool visible)`
- L442: `private static void AddSliderRow(VBoxContainer parent, string labelText, double min, double max, double step, double initial, System.Action<double> onChanged)`
- L460: `private static void AddBtn(BoxContainer parent, string text, System.Action onPressed)`

## .\systems\TerminalGui\TerminalUi.cs
- L9: `public static class TerminalUi`
- L24: `public static Theme GetTheme()`
- L103: `public static void ApplyTheme(Control root)`
- L117: `public static CanvasLayer AddCrtOverlay(Node parent)`
- L138: `public static CanvasLayer EnsureCrtOverlay(Node sceneRoot)`
- L148: `public static ShaderMaterial GetCrtMaterial(Node sceneRoot)`
- L159: `public static ColorRect ApplyGlassFrame(PanelContainer panel, int borderState = 0, float chamferSize = 10f)`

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

## .\systems\Tracery\TraceryGmResponder.cs
- L14: `public static class TraceryGmResponder`
- L18: `public static IReadOnlyList<IGmCommand> Respond(`
- L67: `private static string ResolveLine(`
- L93: `private static Dictionary<string, StoryNode> BuildTrees()`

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

## .\systems\Visuals\RetroSprite8x8Forge.cs
- L13: `public static class RetroSprite8x8Forge`
- L19: `private static readonly Dictionary<string, Color[]> Palettes = new(StringComparer.OrdinalIgnoreCase)`
- L55: `private static readonly Dictionary<string, SpritePair> Sprites = new(StringComparer.OrdinalIgnoreCase)`
- L292: `public static ImageTexture BuildTexture(string codename, bool isShip, int frame, int cycleTick = 0)`
- L324: `public static string ResolveKey(string codename)`

## .\systems\Visuals\RetroSpriteAnimator3D.cs
- L11: `public partial class RetroSpriteAnimator3D : Node3D`
- L13: `public const float BaseHumanoidPixelSize = 0.225f; // 8px * 0.225m = 1.8m humanoid height`
- L15: `[Export] public string Codename { get; set; } = "KEEL-0";`
- L16: `[Export] public bool IsShipForm { get; set; }`
- L17: `[Export] public float VisualScaleFactor { get; set; } = 1.0f;`
- L18: `[Export] public float WalkAnimHz { get; set; } = 5.0f;`
- L19: `[Export] public float IdleAnimHz { get; set; } = 2.0f;`
- L20: `[Export] public float EnergyCycleHz { get; set; } = 6.0f;`
- L34: `public override void _Ready()`
- L53: `public void Configure(string codename, bool isShip, float visualScale = 1.0f)`
- L63: `public void TriggerHitFlash(float seconds = 0.10f)`
- L70: `public void TriggerSquash(Vector3 scale)`
- L76: `public void UpdateMotion(float delta, Vector3 worldVelocity, Camera3D activeCamera = null)`
- L136: `private float ComputePixelSize() =>`
- L139: `private void RefreshTexture(bool force)`

## .\systems\Visuals\StarShipEvolutionDriver.cs
- L14: `public sealed record EvolutionAssetSet(`
- L27: `public partial class StarShipEvolutionDriver : Node`
- L29: `[Export] public string ShaderPath { get; set; } = "res://shaders/starship_evolution.gdshader";`
- L30: `[Export] public TextureRect? TargetRect { get; set; }`
- L31: `[Export] public float StageDurationSeconds { get; set; } = 3.5f;`
- L44: `public float EvolutionT { get; private set; }`
- L45: `public int UnlockedTier { get; private set; } // 0=Primitive, 1=Nes8, 2=Snes16, 3=Bit32`
- L46: `public int DamagePenaltySteps { get; private set; }`
- L52: `public static float GridResForTier(int tier) => Math.Clamp(tier, 0, 3) switch`
- L60: `public void SetUnlockedTier(int tier, StarLight? starLight = null)`
- L83: `public void UpdateHealthRatio(float hpRatio, StarLight? starLight = null)`
- L126: `public static Color ResolveFluxAccent(string? fluxTag) => fluxTag switch`
- L140: `public void BindAssetSet(`
- L195: `public void TweenToStage(float targetStage, float? durationOverride = null, StarLight? starLight = null)`
- L225: `public async Task<ImageTexture?> BakeFinalImageAsync(Vector2I size, int stage)`
- L269: `public void SyncSpitefulCartographyMaterial(ShaderMaterial biomeMaterial)`

## .\systems\WorldBoot\LandingNarrative.cs
- L11: `public static class LandingNarrative`
- L16: `private static readonly string[][] SnippetPools = new[]`
- L24: `public static List<string> ResolveLandingLines(int storySeed)`

## .\systems\WorldBoot\StarfallIntro.cs
- L9: `public static class StarfallIntro`
- L11: `public static void Run(Node parent, MeshInstance3D ship, Vector3 start, Vector3 end, float duration, System.Action onLanded)`

## .\systems\Zones\Zone.cs
- L10: `public sealed record ZoneExitSpec(`
- L23: `public sealed class Zone`
- L38: `public int Seed { get; set; }`
- L41: `public string? ParentId { get; set; }`
- L44: `public float X { get; set; }`
- L45: `public float Y { get; set; }`
- L46: `public float Z { get; set; }`
- L49: `public NarrativeTag PrimaryTag { get; set; }`
- L52: `public float Radius { get; set; }`
- L64: `public int DerivedPaletteSeed { get; set; }`
- L67: `public int DerivedTerrainSeed { get; set; }`
- L78: `public Zone(string id, string name, int seed, float x = 0, float y = 0, float z = 0)`
- L99: `public bool ContainsWithHysteresis(Vector3 worldPos, bool wasActive)`

## .\systems\Zones\ZoneDefinition.cs
- L7: `public enum ZoneSpaceMode`
- L13: `public enum ZoneScaleTier`
- L20: `public sealed record ZoneDefinition(`
- L45: `public bool ContainsWithHysteresis(Vector3 point, bool isCurrentlyActive, float bufferMeters = 2.5f)`

## .\systems\Zones\ZoneMarker.cs
- L10: `public partial class ZoneMarker : Area3D`
- L12: `[Export] public string MarkerKind { get; set; } = "zone_exit";`
- L13: `[Export] public string ExitId { get; set; } = string.Empty;`
- L14: `[Export] public bool IsReturnPortal { get; set; } = false;`
- L15: `[Export] public string BiomeKind { get; set; } = string.Empty;`
- L18: `public ZoneExitSpec? ExitSpec { get; private set; }`
- L23: `public override void _Ready()`
- L58: `public void ConfigureExit(ZoneExitSpec spec)`
- L67: `public void ApplyPortalVisualTint()`
- L96: `private void OnBodyEntered(Node3D body)`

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

## .\tests\CartographyIntegrationTests.cs
- L10: `public sealed class CartographyIntegrationTests`
- L14: `public CartographyIntegrationTests(ITestOutputHelper output)`
- L20: `public void Split50_25_25_IsBalanced_And_100PercentDeterministicOnRevisit()`
- L51: `public void PoolSlotConservation_200StepWalk_ZeroLeaks()`
- L95: `public void DouglasPeucker_ReducesVertexCountOver50Percent()`
- L111: `private static int Classify(int seed, string zoneId, int x, int z)`

## .\tests\CubeGridSpecTests.cs
- L6: `public sealed class CubeGridSpecTests`
- L9: `public void FillBox_And_RotateLayerY90_WorkWithinBounds_WithoutExceptions()`

## .\tests\DirtyAndCheckerboardTests.cs
- L9: `public sealed class DirtyAndCheckerboardTests`
- L16: `public void DormantPocket_ConsumesZeroWork()`
- L26: `public void CheckerboardParallel_ConservesMatter_And_SleepsWhenSettled()`
- L103: `public void DirtyBounds_ClampsToPocketDimensions()`

## .\tests\DualSpeedPocketMesherTests.cs
- L10: `public sealed class DualSpeedPocketMesherTests`
- L16: `private static VoxelPocketVolume BuildTestPocket48()`
- L33: `public void TierA_And_TierB_MatchBounds_And_GreedyReducesTriangles()`
- L50: `static (Vector3 Min, Vector3 Max) Bounds(Vector3[] verts)`
- L76: `public void BoundsSafety_Full48Cube_NoOutOfBounds()`
- L93: `public void CollisionSyncBound_And_VersionSafety()`

## .\tests\HerringboneWangBlueprintTests.cs
- L9: `public sealed class HerringboneWangBlueprintTests`
- L13: `public HerringboneWangBlueprintTests(ITestOutputHelper output)`
- L19: `public void SplitGate_IsApproximately50_50_And_Deterministic()`
- L59: `public void HerringboneEdges_MatchAcrossChunkBoundaries_ZeroMismatches()`
- L105: `public void BuildForChunk_HonorsCaveEntranceExclusion_And_MeetsFrameBudget()`

## .\tests\OvergrownVaultTests.cs
- L10: `public sealed class OvergrownVaultTests`
- L14: `public OvergrownVaultTests(ITestOutputHelper output)`
- L20: `public void RemainingFeatureGate_IsApproximately50_50_And_Deterministic()`
- L48: `public void VaultLayout_And_Dome_KeepDoorwayCorridorClear()`

## .\tests\PaletteMaterialTableTests.cs
- L8: `public sealed class PaletteMaterialTableTests`
- L17: `public void BuildForTheme_AlwaysProduces16AlignedEntries(string theme)`
- L33: `public void ThemeOverrides_MatchExpectedPhysicsAndReactivity()`
- L49: `public void CanBreak_BlocksIndestructible_And_ScalesByHardness()`
- L70: `public void NormalFromBumpHeights_ProducesUnitLengthVectors()`
- L101: `public void BuildForTheme8x8_Produces64Entries_AlignedWith4x4Base(string theme)`

## .\tests\ShipAiFactoryTests.cs
- L8: `public sealed class ShipAiFactoryTests`
- L10: `private const string ValidKeel0Json = """`
- L43: `public void ParseAndValidate_AcceptsCanonicalKeel0()`
- L54: `public void ParseAndValidate_RejectsUnknownProperty()`
- L64: `public void ResolveOrFallback_ReturnsKeel0WhenAdditivePackMissing()`

## .\tests\SpherifiedCubeMeshTests.cs
- L11: `public sealed class SpherifiedCubeMeshTests`
- L15: `public SpherifiedCubeMeshTests(ITestOutputHelper output)`
- L21: `public void BothPresets_ProduceOutwardNormals_And_ValidIndices()`
- L36: `public void CubeEdges_HaveZeroSeamGaps_AcrossAll6Faces()`
- L67: `private static void AssertMeshValid(RawSpherifiedMesh mesh, string label)`

## .\tests\TerrainGuardrailsTests.cs
- L6: `public sealed class TerrainGuardrailsTests`
- L9: `public void Guardrails_BlockProtectedAnchor_Indestructible_And_UnderTier()`
- L37: `public void Guardrails_EmitHazardFlags_ForVolcanicAndAether()`
- L49: `public void TimedSiteEncounter_PreservesPrep_And_ResetsOnFailure()`

## .\ui\battle\BattleHudController.cs
- L9: `public enum BattleHudState`
- L23: `public partial class BattleHudController : CanvasLayer`
- L25: `[Export] public NodePath BattleSystemPath { get; set; } = new();`
- L60: `public override void _Ready()`
- L69: `public override void _ExitTree()`
- L74: `public void BindBattleSystem(CtbEncounterPrototype battle)`
- L87: `private void UnbindBattleSystem()`
- L96: `private void BuildUi()`
- L369: `private void OnRhythmPromptChanged(string state)`
- L420: `private void UpdateRhythmMarker()`
- L428: `public override void _UnhandledInput(InputEvent @event)`
- L458: `private void OnEncounterStarted()`
- L467: `private void OnEncounterFinished(EncounterResult _)`
- L476: `private void OnAttackPressed()`
- L496: `private void SyncFromBattle()`
- L551: `private void RefreshUnitFrames()`
- L586: `private void RefreshPartyStrip()`
- L607: `private void UpdateHelpBanner()`
- L637: `public override void _Process(double delta)`
- L646: `private void UpdateProjectedCallouts()`
- L707: `private void RebuildTurnOrderPreview()`

## .\ui\battle\LimbCalloutCard.cs
- L14: `public partial class LimbCalloutCard : AeroCyberPanel`
- L21: `public CtbEncounterPrototype.ActiveZone BoundZone { get; private set; }`
- L22: `public int ZoneIndex { get; private set; }`
- L31: `public static Color ConditionColor(CtbEncounterPrototype.ActiveZone zone)`
- L42: `public override void _Ready()`
- L82: `public override void _GuiInput(InputEvent @event)`
- L92: `public void Bind(`
- L134: `private static string BuildAffinityBadges(CtbEncounterPrototype.ActiveZone zone)`

## .\ui\hud\UnitFrame.cs
- L11: `public readonly record struct UnitFrameData(`
- L26: `public partial class UnitFrame : PanelContainer`
- L45: `public override void _Ready()`
- L54: `private void BuildUi()`
- L178: `public void Bind(UnitFrameData data)`
- L244: `public void SetPopVisible(bool show)`
- L272: `private void SyncBarWidths()`
- L281: `public static Texture2D ResolveCodenamePortrait(string codename, bool isShip, int cycleTick = 0)`

## .\ui\progression\JobDeckPanel.cs
- L11: `public sealed class JobJsonDef`
- L20: `public sealed class JobCatalogRoot`
- L25: `public partial class JobDeckPanel : Control`
- L30: `[Export] public AeroCyberPanel HeaderFrame { get; set; }`
- L31: `[Export] public Label ActiveJobTelemetryLabel { get; set; }`
- L32: `[Export] public VBoxContainer JobRosterContainer { get; set; }`
- L33: `[Export] public VBoxContainer CrossJobSlotsContainer { get; set; }`
- L34: `[Export] public VBoxContainer AvailablePassivesContainer { get; set; }`
- L35: `[Export] public AeroCyberPanel DetailPanel { get; set; }`
- L36: `[Export] public Label DetailTitleLabel { get; set; }`
- L37: `[Export] public Label DetailBodyLabel { get; set; }`
- L48: `public static bool ToggleOverlay(SceneTree tree)`
- L84: `public override void _Ready()`
- L109: `public override void _ExitTree()`
- L116: `private void OnVisibilityChanged()`
- L122: `public void BindJobMastery(JobMasterySource jobMastery)`
- L129: `private void LoadJobDefinitions(string resPath)`
- L147: `public void RefreshAll()`
- L166: `private void RebuildJobRoster()`
- L203: `private void RebuildCrossJobSlots()`
- L275: `private void RebuildAvailablePassivePool()`
- L313: `private void SwitchToJob(string jobId)`
- L329: `private void ShowJobPreview(JobJsonDef def, JobProgressRecord rec)`
- L340: `private void ShowPassivePreview(LearnedTalentEntry entry)`
- L350: `private static void ClearChildren(Node container)`

## .\ui\progression\ProgressionTreeController.cs
- L17: `public sealed class ProgressionPerkSource : IModifierSource`
- L28: `public void AddPerk(string unlockTag, IEnumerable<StatModifier> mods)`
- L36: `public void Clear()`
- L47: `public partial class ProgressionTreeController : AeroCyberPanel`
- L56: `public static bool ToggleOverlay(SceneTree tree)`
- L89: `private sealed class TreeData`
- L96: `private sealed class NodeDef`
- L101: `[JsonPropertyName("col")] public int Col { get; set; }`
- L102: `[JsonPropertyName("row")] public int Row { get; set; }`
- L108: `private sealed class ModDef`
- L112: `[JsonPropertyName("value")] public float Value { get; set; }`
- L127: `public override void _Ready()`
- L141: `public override void _ExitTree()`
- L151: `private void OnVisibilityChanged()`
- L157: `private void LoadTree(string path)`
- L172: `private void BuildUi()`
- L241: `private bool CanUnlock(NodeDef def)`
- L252: `private void BeginHold(string id)`
- L262: `private void EndHold()`
- L270: `public override void _Process(double delta)`
- L286: `private void UnlockNode(string id)`
- L335: `public void RefreshNodeVisuals()`
- L354: `private void OnDrawConnectors()`

## .\ui\sortie\SortieCardHud.cs
- L10: `public partial class SortieCardHud : PanelContainer`
- L25: `public override void _Ready()`
- L121: `public override void _Process(double delta)`
- L131: `private void RefreshUi()`
- L145: `private static Button MakeBtn(string text, System.Action onPressed)`

## .\ui\sortie\SortieManager.cs
- L15: `public partial class SortieManager : Node`
- L18: `private static readonly string[] LaunchLines =`
- L31: `public void LaunchSortie()`
- L65: `public void ResolveChoice(string action)`
- L109: `public void SubmitCustomComms(string text)`
- L134: `public void StampQuirk(string stickerId)`
- L156: `public void CompleteSyncResonance(bool hit)`
- L181: `public void BankRewardsOrPushRisk(bool push)`
- L204: `private void CheckEvolutionThreshold()`
- L213: `private string NextId(string prefix)`

## .\ui\sortie\SortieState.cs
- L6: `public sealed class SortieState`
- L10: `public bool IsActive { get; set; }`
- L11: `public int BeatIndex { get; set; }`
- L16: `public int SyncCount { get; set; }`
- L17: `public int RiskStacks { get; set; }`
- L18: `public int PendingXpReward { get; set; }`
- L19: `public float EvolutionProgress { get; set; }`

## .\ui\theme\AeroCyberPanel.cs
- L5: `public enum AeroPanelState`
- L19: `public partial class AeroCyberPanel : PanelContainer`
- L29: `[Export]`
- L30: `public AeroPanelState State`
- L40: `[Export]`
- L41: `public float ChamferSize`
- L51: `public float GlitchAmount`
- L61: `public override void _Ready()`
- L105: `public void SetState(AeroPanelState state)`
- L112: `public override void _Notification(int what)`
- L122: `private void OnPanelResized()`
- L130: `private void ApplyUniforms()`
