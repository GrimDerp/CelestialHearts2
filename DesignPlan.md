# CelestialHearts2 — Design Plan

Status: **Scaffold v0.2** — pillars locked, buses live (StarLight/Constellation), roster + aesthetics proposed for Boss's sign-off.

---

## 1. Vision

**A modern take on a SNES-era JRPG featuring dynamic character, zone, story and quest generation. Build ships, battle monsters, and explore the stars while attempting to somehow save the last sentient AI and the human race.**

## 2. Hard Constraints (locked)

These are non-negotiable development rules:

1. **Standalone** — single-player, no online dependency.
2. **C# on Godot 4.7** — existing project skeleton (`New Game Project.csproj`, autoloads, scene flow). Never invent `.csproj` files; build from the Godot-generated one.
3. **Build stays green** — every commit compiles: `dotnet build` must pass before moving on.
4. **Pocket Forge Integration** — SubterraneanPocketForge (room-graph mesher) + AetherCrystalSpawner wired into SpitefulCartographer for cave/dungeon pocket meshes with crystal anomaly clusters; Chebyshev distance gate limits spawns to 2 chunks per tick.
4. **Playable at all times** — the game runs and is playable throughout development, not just "works in editor." Verify with `run_godot.py smoke`.
5. **Stub-first systems** — planned systems are stubbed into code (or commented) until fully implemented. A stub means: exists in the scene graph / call chain, does nothing harmful, has a clear TODO boundary.
6. **One feature at a time** — each feature lands behind a green build + smoke test before the next starts.
7. **Don't overthink it** — industry-standard patterns everywhere; novelty is reserved for names and feel, not architecture.

## 3. CreativeSeed (locked name)

Central info generator: produces core data consumed by multiple other systems (maps, quests, dialogue, visuals). Also the bio+synthetic merged DNA simulator — **print viable DNA/RNA based on x86 LLM output**.

- User-approved name; use "CreativeSeed" consistently in all docs, code identifiers, and UI.
- Role: a *character sheet / DNA descriptor* for any entity — it describes, it does not spawn. The same seed pattern can later become a character, an NPC, a monster, or other stubbed type.
- Consumed by **SkeletonGreen** (spawner) and other systems that need entity data.

## 4. Existing Architecture (do not re-wade)

- **Autoloads (singletons):** `SettingsManager`, `SaveManager`, `SceneManager`, `AudioManager`, `StarLight`, `Constellation`.
- **Scene flow:** Loading → MainMenu → Game (pause) / Settings / Credits.
- **Loading screen:** typewriter intro text + progress bar, all skippable via any key press.
- **Save format:** JSON to `user://save.json` with a version field.
- **Input map (`project.godot`):** WASD move, Space jump, E interact, Esc pause.

## 5. System Architecture (Boss-approved names)

All generators feed off **Tracery** — the home-brewed branching-storyline simulation used by every narrative/zone system.

### Subterranean Pocket Forge (new)
- **SubterraneanPocketForge** — Room-graph procedural generation for cave/dungeon sites; outputs structured mesh data with crystal anomaly points
- **AetherCrystalSpawner** — Spawns MultiMesh clusters of glowing crystal shards at anomaly locations, using zone accent color
- **SpitefulCartographer** — Extended with pocket mesh spawning: Chebyshev distance gate (≤2 chunks/tick), site-bound queries, active stamp support for user edits, and explicit cleanup in RecycleChunk()

### Buses (live, M0+)

| Bus | Pattern | Status |
|-----|---------|--------|
| `StarLight` | Fire-and-forget event bus. Typed channels via C# delegates (`Subscribe<T>` / `Publish<T>`), no Godot signal marshaling. Predefined topics: `scene.changed`, `game.state`, `save.loaded`, `save.saved`, `music.changed`, `entity.spawned`, `entity.despawned`, `zone.generated`, `zone.landed`. | **Implemented** (autoload) |
| `Constellation` | Request-response command bus ("ask a system, wait for an answer"). Typed sync/async handlers with timeouts, Variant/GDScript interop, and capability registry. Wired to `ZoneManager` (`zone.*`), `WorldBlackboard` (`flag.*`), `CharacterSheetManager` (`sheet.*`), `SaveManager` (`save.exists`), `SettingsManager` (`settings.snapshot`), `SceneManager` (`scene.current`). | **Implemented** (autoload) |
| `PigeonPost` | In-game story mechanic that reuses the StarLight/Constellation pub/sub patterns at the narrative layer (in-world mail/communication). | Planned — rides on the two buses above |

### Generators & Managers

| System | Role | Notes |
|--------|------|-------|
| `CreativeSeed` | Character sheet / DNA descriptor for ANY entity type (character, NPC, monster, stubbed) | Describes only; does not spawn. Consumed by SkeletonGreen + others |
| `SkeletonGreen` | Spawner/recycler manager — spawns entities **created from CreativeSeeds**, recycles them when off-screen or dead | Does NOT replace CreativeSeed; different layer (DNA vs. lifecycle) |
| `SpitefulCartography` | Zone map generation; also a spawner/recycler manager for on-screen zone content | Feeds meshes to the normal-map system |
| `QuestEngine` | Quest generation | Uses Tracery for branching questlines |
| `DialogueMachine` | Dialogue generation | Uses Tracery for branching dialogue |
| `ZoneManager` | Zone generation manager — deterministic zone entities from a seed (Tracery storyGrowth pattern); fixed-seed starting planetZone, fresh seeds as the game progresses | Zones are entities; publishes `zone.generated` / `zone.landed` on StarLight. Autoload after Constellation |
| `NarrativeTags` | Descriptive tag system — tags grant special abilities and cause interesting interactions; applies to any entity, including zones | Pure C# registry (apply / query / resolve). Initial Flux set: LunarFlux, SolarFlux, VoidFlux, AstralFlux, TerraNova |
| `Tracery` | Home-brewed branching-storyline simulation library | Shared dependency of the above; build early, test in isolation |
| Asset painters (name TBD) | Managers that generate/paint assets — textures, normal maps, other generated art | One manager per asset class; industry-standard pipeline inside each |

### Player Systems

| System | Role | Notes |
|--------|------|-------|
| Inventory | Item storage, equip, use | Standard JRPG inventory; data-driven item defs from CreativeSeed |
| Paper-doll character sheet | UI view of the protagonist's stats/equipment (the "paper doll") | Read-only view over the same stat model XP/leveling mutates |
| XP / Leveling | Real progression system | XP thresholds, level-up stat gains |

**WorkBench1 reuse:** some singleton systems may be directly reusable; others are Python and need C# conversion. Action item: inventory WorkBench1 singletons vs. this list before M2.

## 6. Time & Rendering Architecture (Boss-approved)

- **Camera refreshes at monitor rate** — smooth input/camera feel.
- **Game paints to screen at 24fps, like film** — looks good to human eyes and gives the buses more time per frame to run.
- **Most systems tie to `deltaTime` / `gameTime`**, not raw frame counts. Systems are rate-independent: they get a time budget each paint tick, so a slow machine still plays correctly.
- Implementation path (industry standard): fixed-timestep game logic on the 24fps paint cadence + interpolated rendering; camera/input sampling at native refresh.

## 7. Aesthetics & Tone (proposed — Boss to confirm)

**The look:** DOS and C/PM had a threeway with Lisp on a bed of SNES, in PS1x's basement.
- **FULL DOC ON UI AESTHECI** read DesignAestheticNotes.md in the assests folder.
- **UI language:** retro-computing nostalgia — terminal cyan/orange phosphor text over near-black backgrounds, box-drawn borders (DOS), modal menus with cursor blocks (C/PM), monospace type, occasional sly Lisp-style `>` prompts. CRT overlay on every surface: scanlines + chromatic aberration + subtle flicker; flickering typography on titles. Menus are CanvasLayer UI scenes floating over the 3D world.
- **World:** SNES-era JRPG framing — chunky, readable, saturated; PS1x basement grit underneath (slight vertex wobble / dithering where it sells the vibe).

- **Music/SFX:** chiptune-adjacent, SNES-era chipped synthpop, funk, synthwave, and rock.
- All of this is *flavor on top* — the underlying UI is standard Godot Control/Theme work.

## 8. Character Roster (proposed — Boss to confirm)

Heliotrope-ish names (Celia lineage). All proposals until Boss signs off.

| Name | Role | Notes |
|------|------|-------|
| **Wheels** (protagonist) | Player character | Nickname, canon from session 1. Real name TBD — propose at M1. |
| **Celia** | Companion / last-sentient-AI thread | Homage to WorkBench1's Heliotrope Enterprise; ties into the "save the last sentient AI" pillar |
| **Aster** | NPC (early zone) | Sky/flower name; quest-giver candidate for M1 loop |
| **Marigold** | Merchant / hub NPC | Warm, practical flavor |

Monster naming convention: same heliotrope-ish register but darker (e.g., "Briar," "Thornling") — to be filled by CreativeSeed generation at M2.

## 9. Feature List (Boss to pass)

> Format: `[ ] feature name — one-line intent, priority (MVP / v1 / stretch)`

- [x] Launch flow fix — loading screen + menus instantiate on launch (blank grey screen fixed); Loading → MainMenu → Game/Settings/Credits all reachable — MVP (done)
- [ ] Intro flight sequence — New Game flies ~15s through nebulae/starfields past planets with 3–5 skippable splash cards, then a 10–15s free-fall landing on the starting planetZone surface — MVP
- [ ] Zone system — zones are entities; ZoneManager autoload generates deterministic zone entities from seeds (fixed-seed starting planetZone, fresh seeds later); SpaceZones (explorable) vs planetZones (landed-on) — MVP
- [ ] NarrativeTags — descriptive tags grant abilities / cause interactions on any entity including zones; initial Flux set: LunarFlux, SolarFlux, VoidFlux, AstralFlux, TerraNova — MVP
- [ ] QuestEngine + DialogueMachine stubs — Tracery-wired generation stubs (pure C#, unit-testable) — MVP
- [ ] DOS/terminal UI pass — cyan/orange theme, CRT shader overlay (scanlines + chromatic aberration), flickering typography on all visible surfaces — MVP

## 10. Milestones

| Milestone | Definition of done |
|-----------|-------------------|
| M0 — Skeleton green | Build passes, smoke test passes, menus navigable. **Met** (StarLight/Constellation autoloads live, typewriter loading screen in) |
| M1 — First playable loop | One core interaction works end-to-end in a running build (likely the "warming up the stars" mechanic — decision pending) |
| M2 — Tracery + CreativeSeed + Constellation stubs | All three scaffolded, unit-testable in isolation, build green. SkeletonGreen spawns one entity from a CreativeSeed; XP/leveling grants first level-up; QuestEngine / DialogueMachine / ZoneManager / NarrativeTags stubs wired to Tracery |
| M3 — MVP | Feature list section 9 items marked MVP all playable |

## 11. Dev Loop (per feature)

1. Stub the system into code/scene graph.
2. Implement incrementally.
3. `dotnet build` → must pass.
4. `run_godot.py smoke` → game runs, no script errors.
5. Commit only when both are green.

---

## 12. Intro Flight & Zone System (planned — Boss to confirm)

### New Game flow

`MainMenu → IntroFlight scene → landed planetZone surface (Game)`.

- `MainMenu.OnNewGamePressed()` routes to the new `IntroFlight.tscn` instead of straight to Game.
- Everything is time-driven: progress 0→1 over N seconds via `delta` (rate-independent per §6), so it runs identically at any frame rate and can be skipped by jumping progress.
- Skippable like LoadingScreen: any key press fast-forwards the whole flight to landing.

### Sequence (~25–30s total)

| Phase | Duration | Content |
|-------|----------|---------|
| Space transit | ~15s | Camera flies through outerspace — nebulae + starfields, passing several planets. 3–5 skippable splash cards overlay (typewriter text, LoadingScreen pattern). |
| Free-fall | 10–15s | Simulated free-fall toward the planet: camera descends and decelerates as the surface approaches. |
| Landing | — | Camera settles on the planetZone surface; hand off to Game with the zone instantiated from ZoneManager (fade via SceneManager transition). |

### Zones are entities (decision: yes)

Zones are a type of entity so that NarrativeTags, CreativeSeed descriptors, and Tracery growth attach to them exactly like other entities — no parallel tag/seed system for zones.

- `Zone` model (pure C#, implements the taggable-entity interface): id, seed, kind (`SpaceZone` = explorable / `planetZone` = landed-on), name, features, resident entity seeds, narrative beats — all resolved deterministically from the seed via Tracery (storyGrowth pattern, mirroring `BuiltInScripts.BuildGrid`).
- **Starting planetZone:** fixed constant seed → always identical across sessions and new games. Later zones get fresh seeds as the game progresses.
- Zone id + generation seed persist in SaveManager so a mid-game zone is reproducible after reload.

### ZoneManager (autoload, after Constellation)

- `GetStartingPlanetZone()` — fixed-seed planetZone, generated once per save and cached.
- `GenerateZone(seed, kind)` — deterministic zone entity via Tracery; publishes `zone.generated`.
- Landing on a zone publishes `zone.landed` on StarLight.

### NarrativeTags + Flux abilities (pure C#)

- `systems/NarrativeTags/`: `NarrativeTag` (id, name, description, effects list) + `NarrativeTagRegistry` (apply-to-entity, query-tags-by-entity, resolve-abilities-by-tag).
- Applies to any entity — including zones. Stub-level semantics for now: data descriptors + query API until concrete gameplay lands.
- Initial Flux ability set: **LunarFlux, SolarFlux, VoidFlux, AstralFlux, TerraNova** (ability/system identifiers; exact effect semantics defined as implemented).
## 13. Pocket Forge Integration (new)

### SubterraneanPocketForge
- **Room-graph generation**: `BuildRoomGraph()` creates connected chambers with parent-child links for caves/dungeons
- **Density sampling**: `SampleDensity()` considers room clearance + active stamps; fallback to mask-based for compatibility
- **Mesh data output**: `BuildPocketMeshData()` returns vertices, crystal anomalies, and world origin (local space)
- **Main-thread commits**: `CommitPocketMeshMainThread()` and `BuildCollisionShapeMainThread()` for safe mesh/shape creation

### AetherCrystalSpawner
- **Static class** with `CreateAnomalySpireCluster(anomalies, seed, accentColor)` returning `MultiMeshInstance3D`
- Uses prism shard mesh with emission glow; random rotations/scales per instance
- Pulls accent color from `PixelPaletteForge.ForSeed(seed).Colors[2]`

### SpitefulCartographer Integration
- **ChunkPair extension**: Added `PocketMeshInstance`, `PocketColShape`, `CrystalMultiMesh` fields for pooling
- **Chebyshev gate**: Limits spawns to 2 chunks per tick via `_lastCenterCell` tracking
- **Site queries**: Builds world XZ Rect2, calls `Manifest.GetSitesInBounds()`, filters by chunk overlap
- **Active stamps**: Passes `TerrainDeltaRegistry.GetActiveStampsForCell(cell)` to affect pocket generation
- **Cleanup**: Explicitly clears all pocket/crystal fields in `RecycleChunk()` (no memory leaks)

### Key Design Decisions
1. **Chebyshev Distance Gate**: At most 2 chunks per tick → smooth frame times
2. **Active Stamps Support**: User terrain edits modify pocket generation in real-time
3. **Main Thread Safety**: All mesh/shape commits happen on main thread via dedicated helpers
4. **Explicit Cleanup**: Clears all new fields when recycling chunks

---

## 14. Performance Audit & Refactors (SpitefulCartography)

### 1. Zero-Allocation Buffer Pooling
**Priority: High** — Pre-allocate scratch buffers to eliminate megabytes of heap churn per second.

| File | Lines | Issue | Fix |
|------|-------|-------|-----|
| `LithoForgeBasalt.cs` | ~50-120 | `new List<Vector3>()`, `new float[,]` in `Forge()` | Add static scratch buffers: `DensityScratch[65*65]`, `VertsScratch[8192]`, `NormalsScratch[8192]`, `IndicesScratch[16384]`. Use `.Clear()` per chunk. |
| `SubterraneanPocketForge.cs` | ~248-390 | `new float[,,] grid[dim+1, dim+1, dim+1]`, `new List<Vector3>()` in `BuildPocketMeshData()` | Add static scratch: `DensityScratch[65*65*65]`, `CellVertScratch[64*64*64]`, `VertScratch[8192]`, `AnomalyScratch[128]`. Use flat indexing helper. |
| `SpitefulCartographer.cs` | ~170-235 | No chunk spawn cap — could spawn unlimited chunks per tick if Manifest query returns many sites | Add `_chunksSpawnedThisTick` counter, cap at 2-4 per `_PhysicsProcess` call. |

### 2. Early-Out / Fast-Reject Guards
**Priority: Medium** — Bounding-box + coarse probe before full voxel grid allocation.

| File | Lines | Issue | Fix |
|------|-------|-------|-----|
| `SubterraneanPocketForge.cs` | ~248-263 | No bounding-box check before allocating 64³ grid | Add: if `site.Radius < 4f` or `activeStamps == null && rooms == null`, return early with empty data. |
| `SpitefulCartographer.cs` | ~170-235 | Spawns pocket mesh for every matching site without limit | Add `_chunksSpawnedThisTick` counter, break outer loop when ≥4 chunks spawned. |

### 3. Node, Mesh & Material Recycling
**Priority: Medium-High** — Reuse pooled nodes instead of `QueueFree()` + new allocations.

| File | Lines | Issue | Fix |
|------|-------|-------|-----|
| `SpitefulCartographer.cs` | ~35-310 | Creates new `MeshInstance3D`, `CollisionShape3D`, `MultiMeshInstance3D` per spawn; only clears fields in `RecycleChunk()` | Extend `_pool` to include pocket/crystal nodes. In `GetOrCreatePair()`, also grab pooled pocket mesh instance and collision shape. In `SpawnChunk()`, reuse existing instances instead of `new`. |
| `SkylineScatter.cs` | ~30-65 | Already has `_pool` for boxes/beacons — good pattern, but no LOD culling | Add `_lodStep` check: hide/enable pooled slots based on chunk distance (`lodStep >= 2`). |
| `PainterAdeptRydia.cs` | ~14-30 | `CreateBiomeMaterial()` allocates new `ShaderMaterial` per mesh | Cache materials in `static readonly Dictionary<int, ShaderMaterial> _materialsBySeed`. Return cached or create new. |

### 4. RenderingServer & PhysicsServer3D Offload
**Priority: Low-Medium** — Direct RIDs eliminate scene-tree overhead for distant LOD chunks.

| File | Lines | Issue | Fix |
|------|-------|-------|-----|
| `SpitefulCartographer.cs` | ~170-235 | Uses Godot nodes (`MeshInstance3D`, `MultiMeshInstance3D`) for all pocket meshes/crystals | For distant chunks (`lodStep >= 2`), replace node children with `RenderingServer.InstanceCreate()` + `InstanceSetVisible(false)` and `PhysicsServer3D.BodySetShapeDisabled()`. Track RIDs in `_activeChunks[cell].PocketMeshRid`, etc. Clean up via `FreeRid()` in `_ExitTree()`. |
| `SkylineScatter.cs` | ~80-140 | Uses pooled `MeshInstance3D` nodes for all skyline boxes | Same as above: switch to RIDs for distant slots (`dist > 200f`). Only use nodes for LOD=0/1. |

### Summary
**Top 5 wins** (quick wins, high impact):
1. Pre-allocate `DensityScratch[65*65*65]` + `VertScratch[8192]` in `SubterraneanPocketForge.cs` → ~2MB heap churn eliminated per chunk spawn.
2. Cache `ShaderMaterial` by seed in `PainterAdeptRystdia.cs` → 3-5 allocations per frame eliminated.
3. Add `_chunksSpawnedThisTick` cap in `SpitefulCartographer.cs` → prevents frame spikes when many sites match.
4. Pool pocket mesh/collision nodes alongside main chunk pair in `SpitefulCartographer.cs` → explicit cleanup, no leaks.
5. Add early-out for small sites (`Radius < 4f`) in `SubterraneanPocketForge.cs` → skips full grid allocation for trivial features.

---

## 15. Build & Terrain Geometry Fixes (2026-12-25)

### Compile Fixes (`heliotrope_enterprise`)
Cleared blocking `dotnet build` errors so the project builds green (`0 Error(s)`):
- **`ActionRequest.cs`** — Removed duplicated header and tail left by a bad edit (was causing `CS1022`).
- **`ContentEngine.cs`** — Added `using HeliotropeEnterprise.Resonance;` so `ResonanceKernel` resolves (`CS0246`).
- **`EnterpriseOrchestrator.cs`** — Qualified `HeliotropeEnterprise.ContentEngine.ContentEngine` (`CS0118`), passed `null` for `WorldState` into `ResonanceKernel` (`CS7036`), dropped invalid `await` on `void RegisterSystem` (`CS4008`), and added the missing empty `MutationPayload` dictionary argument to `ActionRequest` (`CS1503`).
- **`Journal.cs`** — Added `using System;` and `using System.Threading.Tasks;` (`CS0246`).
- **`Program.cs`** — Added `using HeliotropeEnterprise.Resonance;` (`CS0246`).

### Terrain Geometry Fixes (`SpitefulCartography` & `Game`)
Five root causes behind broken/overlapping/torn terrain geometry (all commented inline with `WHAT / WHY / HOW`):

| File | Change | Why |
|------|--------|-----|
| `SpitefulCartographer.cs` (`SpawnChunk`) | Set `pair.Body.Scale` and `pair.Mesh.Scale` to `Vector3.One` | `LithoForgeBasalt.Forge` already outputs vertices and heights in world units. Scaling by `ChunkCellSize` (16×) blew every chunk up 16× on X/Y/Z, creating overlapping chunks and towering cliffs. |
| `SpitefulCartographer.cs` (`EnsureChunk`), `Game.cs` (`SpawnInitialChunks`) | Pass world-space offset (`cell * chunkWorldSize`) and shared `_terrainBaseSeed` | `EnsureChunk` passed raw cell indices `(cell.X, cell.Y)` instead of world coords, and both paths derived a unique seed per cell — sampling discontinuous noise fields and creating vertical cliff seams along chunk borders. |
| `SpitefulCartographer.cs` (`SpawnChunk`) | Always assign `pair.Mesh.Mesh = data.Mesh` | Previously replaced `data.Mesh` with `data.EntranceHoleMesh` whenever a cave entrance existed, discarding all surrounding terrain geometry. |
| `SpitefulCartographer.cs` (`SpawnChunk`) | Change pocket Z offset from `-chunkWorldOrigin.Y` to `-chunkWorldOrigin.Z` | `chunkWorldOrigin.Y` is always `0f`, misaligning pocket meshes in Z on any chunk with `cell.Y != 0`. |
| `SpitefulCartographer.cs` (`SpawnChunk`) | Compare `cell.Y` to `_lastCenterCell.Y` in Chebyshev gate | Previously compared `cell.Y` to `_lastCenterCell.X`, gating pocket spawns on the wrong row whenever `X != Z`. |

---

## 16. Constellation Bus Implementation & Warnings Gist (2026-12-25)

### Constellation Bus (`autoloads/Constellation.cs`)
Implemented and wired across all core autoloads; `dotnet build` green (`0 Error(s)`):
- **Sync routing:** `RegisterHandler` / `UnregisterHandler` / `TryRequest` / `Request` (with fallback).
- **Async routing + timeouts:** `RegisterAsyncHandler` / `RequestAsync` returning `ConstellationResult<T>` (`Ok`, `Value`, `TimedOut`, `Error`); transparent fallback to sync handlers.
- **GDScript / `Variant` interop:** `RegisterVariantHandler` / `RequestVariant`.
- **Capability registry:** `ConstellationCapability` records via `HasCapability`, `GetCapability`, `ListCapabilities`.
- **Wired topics:**
  - `ZoneManager` (`_Ready`): `zone.current`, `zone.find`, `zone.list`
  - `WorldBlackboard` (`_Ready`): `flag.get`, `flag.has`, `flag.set`, `flag.context`
  - `CharacterSheetManager` (`_Ready`): `sheet.stat`, `sheet.tags`, `sheet.abilities`
  - `SaveManager` (`CallDeferred`): `save.exists`
  - `SettingsManager` (`CallDeferred`): `settings.snapshot`
  - `SceneManager` (`CallDeferred`): `scene.current`

> `CallDeferred` is used for `SaveManager`, `SettingsManager`, and `SceneManager` because they precede `Constellation` in `project.godot`'s autoload order.

### Build Warnings Gist (282 total, 0 errors — all non-blocking)
Mostly analyzer/style noise rather than logic bugs:
- **`CA1051` (~118)** — Visible instance fields (common in Godot `[Export]` scripts/structs).
- **`CS8632` (~54)** — Nullable `?` annotations used outside a `#nullable enable` context.
- **`CA1805` (~22)** — Redundant default field initializers (`= false`, `= 0`).
- **`CA1822` (~20)** — Methods that don't access instance data and could be `static`.
- **`CA1050` (~19)** — Types declared outside a namespace (autoloads/scripts at global scope).
- **`CA1861` (~16)** — Inline constant array args that could be `static readonly`.
- **Long tail (~33):** `CA1305` (7), `CA1852`/`CA1000`/`CA1869`/`CS4014` (3 each), plus a handful of minor naming/async/culture hints (`CS1998`, `CA1859`, `CA1720`, `CS0067`, etc.).

---

## 17. Buster / `PlayerShoot` System MVP (2026-12-25)

Reusable MegaMan-style shooting foundation designed for the upcoming mining system MVP; `dotnet build` green (`0 Error(s)`):
- **`systems/Combat/BusterShot.cs`**
  - `ShotKind`: `Buster`, `ChargedBuster`, `MiningBeam`, `Custom`.
  - `ShotConfig`: data-driven speed, damage, `MiningPower`, lifetime, cooldown, radius, color, `MaxActiveShots`, `Pierce`. Preset: `ShotConfig.BasicBuster` (yellow-gold orb, 28u/s, 0.16s cooldown, 3-shot active cap, 1.5s lifetime).
  - `IBusterTarget` (`OnBusterHit(BusterHitContext hit)`) — hook for ore veins, crystals, destructibles, and enemies.
  - `BusterProjectile` (`Area3D`) — glowing unshaded/emissive sphere; calls `IBusterTarget.OnBusterHit`, publishes `StarLight.TopicShotHit`, respects `Pierce`, tracks active shot count.
- **`systems/Combat/BusterEmitter.cs`** — shared component attached to player bodies; handles cooldown, active shot cap, muzzle offset, camera/facing aim resolution, `SetConfig(...)`, `TryShoot(configOverride, directionOverride)`, and publishes `StarLight.TopicShotFired`.
- **StarLight topics added:** `combat.shot.fired` (`TopicShotFired`), `combat.shot.hit` (`TopicShotHit`).
- **Controller wiring:** `PlayerAvatar.cs` and `MmoPlayerController.cs` both attach `BusterEmitter`, expose `Buster`, `ShotFired`, and `PlayerShoot(directionOverride, configOverride)`, and trigger on `shoot` (respecting `InputLocked` on `PlayerAvatar`).
- **Input map (`project.godot`):** `shoot` bound to `F` and `J` (avoids mouse camera steering conflicts).

**Next hook (Mining MVP):** implement `IBusterTarget` on ore/crystal nodes or subscribe to `StarLight.TopicShotHit` and consume `hit.Config.MiningPower` / `hit.Point`.

---

## 18. Controls, Interfaces, Evolution, Stability & Deterministic Hashing (2026-12-26)

All changes compile cleanly with `dotnet build` (`0 Error(s)`):

### Controls & Mobility Stats
- **Input split (`project.godot`, `Game.cs`, `MmoPlayerCameraRig.cs`):** `shoot` → **LMB** + `J`, `alt_fire` → `F`, `grenade` → `G`; **RMB** remains MMO mouselook/orbit (MMB = look-only in `Game.cs`). Shooting/alt-fire/grenade moved into `_UnhandledInput` so UI clicks don't fire.
- **Doubled mobility + stat pipeline (`CharacterSheetManager.cs`, `PlayerAvatar.cs`, `MmoPlayerController.cs`):** added `"Move Speed"` (`13.8f`) and `"Jump Velocity"` (`17.0f`) base stats, synced via `Constellation.TopicSheetStat` and `CharacterSheetManager.Changed` (unsubscribed in `_ExitTree()`). Added `PlayerAltFire()` / `PlayerGrenade()` stub hooks.

### Interface Stubs
- **`systems/CreativeSeed/ICreativeSeed.cs`** — `VisualFidelityTier`, `CreativeSeedDescriptor`, `ICreativeSeedGenerator`.
- **`systems/Bridge/IResonanceBridge.cs`** — `ResonanceDispatch`, `IResonanceBridge` (`IConstellationBus` skipped in favor of live `Constellation.cs`).

### StarShipAI 3-Stage Evolution & Dual-Evolution
- **`shaders/starship_evolution.gdshader`** — verified complete (`evolution_t` `0→1→2`, `tex_primitive`, `tex_pixel16`, `tex_hd`, `palette_lut`, `dissolve_noise`, `flux_accent`, `dither_seed`, fading scanlines).
- **`systems/Visuals/StarShipEvolutionDriver.cs`** — fixed missing `using`s, removed stray `|---|` corruption line, wired `StarLight.TopicEntityEvolved` (`"entity.evolved"`).
- **`shaders/biome_triplanar.gdshader`** — added optional `evolution_t`, `flux_accent`, and `rim_emission_strength` Fresnel pulse (inactive when `evolution_t == 0`).
- **`MonsterNpcPool.cs` / `OverworldMonsterNpc.cs`** — added `GetOrCreateEvolutionMaterial(archetypeId, zoneCtx)` cache and `ApplyEvolutionVisuals(zoneCtx, dangerTier, ...)` defaulting enemies to `VoidFlux` (`#D13438`).

### Pause, Menu, Chunk Recycling & Skyline Fixes
- **`scripts/Game.cs` & `scripts/PauseInputRelay.cs`** — `SetPause(bool)` syncs `_pausePanel.Visible`, clears look flags / `_avatar.MouseWish`, and releases cursor; `PauseInputRelay` under `PauseLayer` (`ProcessMode = Always`) handles `Esc`-to-unpause while `Game` stays `Pausable`.
- **`autoloads/SceneManager.cs`** — `ProcessMode = Always` so fade tweens run while paused; `GoTo()` resets `GetTree().Paused = false` and `Input.MouseMode = Visible`.
- **`systems/SpitefulCartography/SpitefulCartographer.cs`** — deduplicated pocket cleanup in `RecycleChunk()`, disabled `Shape` and hid `Root` on recycle (restored in `GetOrCreatePair()`), parented `spireCluster` under `pair.Root`, and attached `pair.PocketColShape` onto `pair.Body`.
- **`scripts/Game.cs` & `systems/SpitefulCartography/SkylineScatter.cs`** — wired `_scatter.Target` and `_scatter.SampleTerrainHeight` in `SpawnInitialChunks()`; applied `slot.Box.Scale = (width, height, depth)` and fixed beacon local Y offset.

### Deterministic 64-bit Hashing (`SplitMix64`)
- **`systems/SpitefulCartography/CartographerMath.cs`** — added `SplitMix64(ulong)`, `Fnv1a64(string)`, `CombineSeed64(ulong, string)`, and `CombineSeedInt(int, string)`.
- **`scripts/Game.cs`** — replaced the repo's only `GetHashCode()` call (`ZoneManager.AetherWeave.GetHashCode()`) with `CartographerMath.CombineSeed64(...)`.
- Confirmed **0 `HashCode.Combine` calls** exist in the repo (`ZoneRecipeProfile.cs` and `SkylineMeshForge.cs` are not present in this checkout).

---

## 19. Saves, ShipAI, Full SpitefulCartography, GmBrain, Procedural Audio & Phases 1–3 (2026-12-30)

All changes compile cleanly with `dotnet build` (`0 Error(s)`), **41/41** headless unit tests pass (`tests/CelestialHearts2.Tests.csproj`), and Godot 4.7.2 headless smoke exits `0` with zero shader compilation errors.

### Saves, Load Game UI, ShipAI & BootKeys
- **Slot-based atomic saves (`autoloads/SaveManager.cs`):** run saves moved to `user://saves/<slot_id>.json` (`.tmp` → `.bak` rotation + recovery fallback); account-level `unlocked_boot_keys` split into `user://profile.json` so `NewGame()` never erases entitlements.
- **Load Game Panel (`scripts/LoadGamePanel.cs`, `scenes/ui/LoadGamePanel.tscn`, `systems/Saves/`):** wired to `MainMenu.cs` and added `LoadGameButton` to `scenes/MainMenu.tscn`.
- **ShipAI & BootKey scaffolding:** `data/ships/{core_v1,packs}`, `systems/Entitlements/BootKeyValidator.cs`, `systems/Ships/ShipAiDefinition.cs`, `ShipAiFactory.cs`, `tools/mint_boot_key.py`, and isolated `tests/` (`tests/.gdignore` + `<Compile Remove="tests\**" />`).

### SpitefulCartography Full Integration
- **8×8 Material-Aware Palette Table (`PaletteMaterialTable.cs`, `PixelPaletteForge.cs`, `PixelTileRecipeForge.cs`):**
  - Preserved 4×4 terrain contract (`0..15`), added `BuildForTheme8x8` (64 entries covering terrain variants, architecture rows 4–5, StarShipAI hull bands row 6, and cycling ramp row 7) plus `BuildMaterialLutTexture8x8`. Fixed `GetSafe(...)` clamp to `table.Count - 1`.
- **Proximity Collision, Dirty Rects & Dual-Speed 48³ Meshing:**
  - `SpitefulCartographer.cs`: `PhysicsHullRadius` (lazy promotion/demotion + emergency zero-fall-through), dirty-rect skipping, `GroundMicroScatter.UpdateDirtyRect`, and `BusterShot` → `TerrainDeltaRegistry.TryApplyDelta(...)` with pooled `FifoDebrisPoolTracker<RigidBody3D>` debris bursts (zero player damage; `AddChild` before `GlobalPosition` fix).
  - `DualSpeedPocketMesher.cs` (Tier A culled + Tier B 3-axis greedy) and `CheckerboardPocketScheduler.cs` (8-phase single-buffer).
- **50 / 25 / 25 World-Gen Split & Additive Floating Layer:**
  - `HerringboneWangBlueprint.cs` (50%, ratio-adjustable via `CartographySettings.RuinBlueprintRatio`) + activated `SkylineClusterSpawner.cs`.
  - `OvergrownVaultBuilder.cs` / `OvergrownVaultPool.cs` (25% of remaining, ratio-adjustable via `VaultOvergrowthRatio`), pre-baked domed arches with carved `-Z` doorway + threshold crystals.
  - `SpherifiedCubeMath.cs` / `SpherifiedCubeMeshForge.cs`: 6-face analytic spherified-cube monoliths & asteroids pre-baked once per zone, dedicated 16-slot `_floatingPool`.
- **Guardrails, Settings & Debug (`TerrainGuardrails.cs`, `ContourExtrusionForge.cs`, `CartographySettings.cs`, `CartographyDebugOverlay.cs`):**
  - Protected anchors, tool-tier gating, `TimedSiteEncounter` (`Prep` → `ActiveTimer` → `Resolved`), Ramer–Douglas–Peucker contour simplifier, persistent `user://cartography_settings.cfg` wired into `SettingsMenu.cs`, and `F3` debug overlay mounted in `Game.cs`.

### Standardized Action Bus, GmBrain & Bounded GM Commands
- **`autoloads/StarLight.cs`:** added `TopicActionEmitted` (`"action.emitted"`), `ActionEventPayload(ActionId, Source, Context)`, `event ActionEmitted`, and `EmitAction(...)`. Proof-of-life emitters wired in `CombatNarrativeBridge.cs` and `TerrainDeltaRegistry.cs` / `TerrainGuardrails.cs`.
- **`autoloads/GmBrain.cs` & `autoloads/WorldBlackboard.cs`:** registered non-spatial `GmBrain` autoload (`project.godot`), added `WorldBlackboard.Announce(...)` + `GetCounter`/`IncrementCounter`, mood/patience tracking, per-tag cooldowns (`8s`) + global quiet window (`2.5s`), and kept `YouEntity` (Friday) purely diegetic.
- **`systems/Core/Commands/GmToolCommands.cs`, `systems/Tracery/TraceryGmResponder.cs`, `systems/Bridge/IResonanceBridge.cs`:** bounded runtime allowlist (`AnnounceBarkCommand`, `GrantTagCommand`, `ShiftMoodCommand`, `TriggerMoodCueCommand`, `SeedExplorationHookCommand`), offline Tracery command responder, and `DispatchGmCommand` seam on `IResonanceBridge`.
- **`systems/TerminalGui/GmAnnouncementOverlay.cs` & `autoloads/AudioManager.cs` & `MmoPlayerCameraRig.cs`:** mood-reactive toast styling (`ElectricCyan` / `FlareOrange` / coral), `AudioManager` chime/SFX hooks (`MoodJuiceMuted`), and subtle trauma-based spike shake.

### Procedural Audio Pipeline (`CelestialHearts2.Systems.Audio`)
- Mounted `CelestialMusicConductor`, `CelestialFoleyEngine`, `StarLightAudioBridge`, and `F8` `ProceduralAudioDebugDock` in `Game.cs` (zero new autoloads, null-safe `/root/StarLight` publishing everywhere).
- Wired `PlayerLandedEvent` (velocity-scaled), `PlayerGroundMotionEvent` (footsteps/slides), `ElementalReactionEvent`, `CombatTensionEvent` (`IsBoss`), `TerrainCarveEvent`, `ZoneNarrativeEvent`, `"player.jumped"`, `"buster.fired"`, `"gm.spoke"`, `"combat.hit"`, and `"combat.zone_broken"`.
- Fixed `StarLightAudioBridge` missing `using`s / signal signature / `zone.Description` and `CelestialFoleyEngine` `PhysicalMaterialType` mapping & `SynthesizeVoice`.

### Shader Fixes & Visual Polish
- **`shaders/retro_thruster.gdshader`:** removed stray `glsl` line 1 token.
- **`shaders/rydia_surface.gdshader`:** added `: source_color` on `palette_tex`, removed dead `flipbook_fps * 0.0`, added **8% voxel inner bevel** (`cell_bevel_width = 0.08`, `cell_bevel_dark = 0.84`), **hard quantized specular glint** (`specular_threshold = 0.88`, `specular_strength = 0.55`), and shadow-proof **Row-7 rune emission** (`row7_emissive_boost = 1.45`).
- **`scripts/Game.cs`:** added diorama contrast pass (`WorldEnvironment` `#081120` Midnight Indigo fog + lowered ambient + orbiting `DioramaOrbitLight` shifting `#F5B971` ↔ `#4FD1E8`).

### Phases 1–3 Dev Shortcuts, Quest Loop & Easter Eggs
- **Quick-start (`scripts/Game.cs`):** `--quick` CLI arg / `QuickStartInDebug` bypasses Starfall intro directly into `StarfallState.Gameplay`.
- **`F9` GM Debug Deck (`systems/TerminalGui/GmDebugDeck.cs`):** live command buttons, mood/patience readout, live Rydia shader dials (`use_object_space`, `layout_mode`, `grid_res`), **Swap Ship**, **Swap Identity**, and **Warp to Hook**.
- **Unified swaps & quest loop:** `SwapActiveShip`, `SwapActiveIdentity`, `WarpToActiveHook`, two-key `WorldBlackboard` quest tracking (`quest:hook_anomaly:state` / `progress`), shootable `HookBeaconTarget : IBusterTarget`, ship-swap Tracery roast, and `indecisive_admiral` gag.

---

## 20. Post-§19 Updates (2026-12-30)

### Multi-Controller Rig, ShipBay & Buster Seams
- **Live controller switching (`Game.cs`, `MmoPlayerCameraRig.cs`, `ShipController.cs`, `CubeController.cs`):**
  - `ActiveControlMode { Humanoid, ShipCapsule, Cube }` with exclusive physics/unhandled-input ownership and dynamic `"player"` group transfer so `OverworldMonsterNpc`, `EncounterTriggerBridge`, and `ZoneMarker` always track the active body.
  - Preserved `ship.control_mode`, `ship.hull`, and `ship.flux` across `ApplyActiveSave()` when returning from `ShipBay`.
  - Fixed `CubeController` turning with camera-relative `wishDir` and smooth yaw alignment toward movement direction.
  - Added `BusterEmitter` + `_UnhandledInput` (`shoot`, `alt_fire`, `grenade`) to `ShipController`, `CubeController`, and every assembled hull in `ShipAssembler.BuildHull(...)`, and converted `BusterEmitter` + `BusterProjectile` to reuse pooled projectiles instead of allocating per shot.
  - Muted all overworld controllers during combat (`OnBattleEncounterStarted`) and restored `SetActiveController(ControlMode)` on `OnBattleEncounterFinished`.

### Tactical Aero-Cyber & FFX Frosted-Glass UI
- **`ui/theme/ffx_cyber_glass.gdshader` + `ui/theme/AeroCyberPanel.cs` + `TerminalUi.ApplyGlassFrame(...)`:**
  - Frosted `hint_screen_texture` (`textureLod`) + `#0A1A30` tint, puffy chamfered cyan/amber/crimson wire border, subtle scanlines, `glitch_amount` tear/RGB split, and always-visible translucent azure `StyleBoxFlat` fallback base.
  - Fixed `PanelContainer` edge-to-edge backdrop sizing (`FitChildInRect` on `NotificationSortChildren` / `SortChildren` + `Resized`) and added `BackBufferCopy` (`CopyMode = Viewport`) on `BattleHudController`, `CharacterSheetPanel`, and `GmDebugDeck`.
- **`ui/battle/BattleHudController.cs` + `ui/battle/LimbCalloutCard.cs`:**
  - Wrapped `CtbEncounterPrototype` directly (no duplicate DTOs) in a `CommandSelect -> LimbSelect -> Executing` state machine, wired inside `SetupHud()`, with 3D-projected limb callout cards and CTB turn-order preview.
- **`data/progression_trees.json` + `ui/progression/ProgressionTreeController.cs`:**
  - Contained FFX glass perk tree with 45° elbow circuit connectors, **0.55s hold-to-unlock**, and `ProgressionPerkSource : IModifierSource` registered directly into `CharacterSheetManager.Instance` (`SheetMath.Evaluate`). Toggleable from F9 `GmDebugDeck`.

### Combat Arena Stability, GM Spawning & Progression Loop
- **`systems/Combat/CtbEncounterPrototype.cs` + `systems/MarchingHex/MarchingHexField.cs`:**
  - Disabled battle arena colliders while idle (`SetArenaActive(false)`) and during height raycasts so arenas never create invisible platforms at spawn or stack taller each fight.
  - Reduced battle hex `SkirtDepthMeters` (`2.4f` → `0.45f`), `ElevationScaleMeters` (`0.18f` → `0.08f`), and gave `BattleHexArena` a calm matte dark slate-glass material (`#121A26`).
  - Guarded `AdvanceCtb()` against empty `alive` lists and cancelled stale `_turnSequenceId` tweens/timers across consecutive battles.
  - Enemies now bounce-drop from `y = 3.2f` down to `y = 1.05f` clearance on battle start (ready for future limbed animation rigs).
- **Periodic GM spawning (`autoloads/GmBrain.cs`, `MonsterNpcPool.cs`, `Game.cs`):**
  - Cooldown-gated `SpawnIntervalSeconds = 25f` timer (`MaxActiveRoamingEnemies = 8`), paused during combat/menus/ShipBay, spawning packs in an `18f..32f` ring around the active body; F9 **Force Tag Spawn** button.
- **XP / Level / Perk Points (`CharacterSheetManager.cs`):**
  - `Xp`, `Level` (`1`), `PerkPoints` (`1`), `AwardXp(int)` (`level * 100` threshold, `player_leveled_up` event, `WorldBlackboard` mirrors), `+60 XP` on battle victory, and F9 **+100 XP** button.

### World Sites, Rydia Palettes & Zone Transitions
- **Doubled site/structure scales:** `WorldSiteDirector` (`siteCount = 12`, 3-tier Medium/Large/Gargantuan radius), `HerringboneWangBlueprint` (`DefaultMaxClusterAnchors = 12`, `DefaultMaxAnomalyPoints = 16`, `0.75f` ratio), `OvergrownVaultBuilder` (`0.85f` ratio), `CartographySettings` defaults, and `ContourExtrusionForge.MaxDebrisCap = 48`.
- **Rydia tag flow & new recipes (`PixelPaletteForge.cs`, `SpitefulCartographer.cs`, `Game.cs`):**
  - Fixed missing `PrimaryTag` / `FluxAbilityName` / `Description` propagation from `ZoneManager.CurrentZone` into `PainterAdeptRydia.CreateBiomeMaterial(...)` and monster evolution materials.
  - Added `defender` (muted phosphor / obsidian-glass), `lunar`, `solar`, `fungal`, `corrupted`, `oceanic`, and `copper` palette recipes.
- **Zone-exit monoliths & fade transition (`ZoneMarker.cs`, `GmBrain.cs`, `Game.cs`):**
  - Moved `EastRidgeExit` and `NorthCragExit` ~100–120m out and scaled `zone_exit` beacons 5× taller / 2× wider.
  - Wired `TransitionToZone(...)` with `#081120` fade out/in (`0.35s` / `0.45s`), `GmBrain.DeriveNextZoneTags()`, `MonsterNpcPool.ReleaseAll()`, `SpitefulCartographer.RebuildForZone(...)`, safe grounding, and Friday announcements.

### Procedural Main Theme ("Heliotrope Strut") & Final Fixes
- **`systems/Audio/CelestialMusicConductor.cs` + `MainMenu.cs` + `Game.cs`:**
  - Added original 8–16-bit space-bebop leitmotif (`MainThemeLead`, `MainThemeBass`) with swing timing (`SwingAmount = 0.22f`), deterministic seed/zone remixing (`_motifShift`, `_motifInvert`), overworld/combat/boss tempo & octave variations, Friday speech leitmotif quotes, and `TriggerMainThemeQuote()`.
  - Added `RestartThemeWithFade(...)` and `FadeOut(...)`: fades in on `LoadingScreen` → `MainMenu`, fades out on `NewGame` / `Continue` / `Load`, and restarts cleanly with fade-in when entering `Game`.
- **Godot 4 runtime hygiene & battle hex centering:**
  - `TerminalUi.ApplyGlassFrame(...)`: switched `GlassBackdrop` to `LayoutPreset.TopLeft` to eliminate the opposite-anchor size override warning.
  - `BusterShot.cs`: switched `Monitoring` changes in `Finish()` / `Reactivate(...)` to `SetDeferred(Area3D.PropertyName.Monitoring, ...)` to fix the physics signal-lock error.
  - `MarchingHexField.RebuildVisibleHexes()`: calls `RefreshStreamWindow(forceCenterUpdate: true)` and `ProcessBuildBudget()` so `BattleHexArena` always spawns centered on the active battle location.

### Rydia Wake Polish, Agentic StarShipAIs, Sortie Loop & ControlProfiles
- **Terrain pixel patterns & ship-keyed obsidian wake (`shaders/rydia_surface.gdshader`, `SpitefulCartographer.cs`, `Game.cs`):**
  - Replaced collapsed `height_max = 1000.0` `layout_mode == 1` shading with repeating contour waves, 4×4 Bayer dithering, steep cliff strata, and sparse Row-2 accents.
  - Enabled adaptive `4×4` ↔ `8×8` `grid_res` (`PainterAdeptRydia.ResolveTagDrivenGridRes`), always binding the 8×8 LUT.
  - Reversed wake aesthetics: calm zone/tag Zelda16 palette across the horizon, pulsing ship-colored obsidian wake near the active controller (`RydiaCycleFps = 5.75f`, PascalCase `FluxTag` mapping, live `player_world_pos` tracking).
  - Guaranteed **2+ exit monoliths** per post-Cradle zone (`PriorZoneExit` + forward exits) with auto-seeded `quest:find_exit:<zoneId>` (+40 XP on completion).
- **Agentic StarShipAIs (`ShipAiAgentProfile.cs`, `GmBrain.cs`, `GmAnnouncementOverlay.cs`, `LispCommandParser.cs`):**
  - Deterministic persona record with `FromDefinition(ShipAiDefinition, worldSeed)` trait weighting.
  - Round-robin scheduler inside `GmBrain` (capped at 4 active agents, `5.5s` tick), `[CODENAME]` accent tinting on `GmAnnouncementOverlay`, and pure C# McCarthy Lisp S-expression parser (`SubmitLispProgram`).
- **10-minute Sortie Loop (`ui/sortie/{SortieState,SortieManager,SortieCardHud}.cs`):**
  - Zero-token local quick-play loop with goal tags, `Scan`/`Build`/`Bond`/`Jump`, quirk badges, 5s Sync Resonance bar, Evolution Progress, `Push Risk`/`Bank XP`, and custom comms/Lisp input. Mounted in both `ShipBayScene` and overworld (`SORTIE` toggle + F9 deck).
- **ControlProfile consolidation (`scripts/ControlProfile.cs`, `MmoPlayerController.cs`, `MmoPlayerCameraRig.cs`, `Game.cs`):**
  - Added `HumanoidPreset()`, `ShipCapsulePreset(float)`, and `CubePreset()` with bottom-anchored colliders, hover/boost/spin-pulse flags, `CameraRig.ApplyProfileLimits(...)` preserving `CameraOffsetX`, and visible ship hull reparenting onto `_shipController`.
  - Added F9 `LastObstacleHit` slide-collision readout across all controllers.

### Visual Fidelity Evolution, Combat Tempo, Overworld Combat, VFX & Horizon Polish

- **Pass 2 — Visual fidelity evolution & HP-based damage reversion (`StarShipEvolutionDriver.cs`, `MmoPlayerController.cs`, `SaveManager.cs`, `Game.cs`, `GmDebugDeck.cs`):**
  - *What:* Added persisted `UnlockedTier` (`0=Primitive`, `1=Nes8`, `2=Snes16`, `3=Bit32`), damage-driven `DamagePenaltySteps`, `EffectiveTier`, `SetUnlockedTier(...)`, `UpdateHealthRatio(...)` (`>=0.50` → `0`, `>=0.20` → `1`, `<0.20` → `2`), `ApplyFidelityTier(...)` toggling optional `Tier0..Tier3` sub-nodes and Rydia `grid_res` (`4/6/12/24`), `unlocked_fidelity_tier` save key, and F9 buttons (`Tier +1`, `Tier -1`, `Test 40% HP`, `Test 10% HP`, `Repair 100%`).
  - *Why:* Gives player hulls readable retro-era visual progression and visceral damage feedback without resizing colliders or swapping controllers.
- **Combat music tempo calibration (`systems/Audio/CelestialMusicConductor.cs`):**
  - *What:* Softened combat `baseStepTime` (`Lerp(0.165f, 0.140f, _combatTension)`, ~91–107 BPM), boss `baseStepTime` (`Lerp(0.150f, 0.125f, _combatTension)`, ~100–120 BPM), raised swung `stepTime` floor (`0.055f` → `0.095f`), and relaxed `arpInterval` (`Lerp(0.20f, 0.14f, _combatTension)`).
  - *Why:* Combat and boss fights were running at ~135–200 BPM (up to 2.3× faster than the ~86 BPM overworld groove) and felt frantic; the new curve preserves combat urgency while keeping the bebop swing readable.
- **Wave 1 — Core overworld stubs (`BusterShot.cs`, `MmoPlayerController.cs`, `OverworldMonsterNpc.cs`, `MonsterNpcPool.cs`, `Game.cs`, `AudioManager.cs`, `WorldSiteDirector.cs`):**
  - *What:* Added `Gravity` / `BlastRadius` to `ShotConfig` plus `AltFireBolt` (`F`, piercing cyan bolt) and `GrenadeLob` (`G`, arcing timed AoE blast + flash sphere) emitting `alt_fire_fired` / `grenade_fired`; implemented `ITargetable` on `OverworldMonsterNpc` and exposed `MonsterNpcPool.ActiveNpcs` for nearest-first Tab-targeting in `Game.GetTargetsInRange(...)`; removed stale `[Audio] Menu music requested (placeholder - no asset)` print; wired deterministic 0-token Tracery landmark hooks for caves/dungeons/shrines into `WorldBlackboard` (null-safe in headless runs).
  - *Why:* Closes the remaining overworld input, targeting, audio-log, and site-hook stubs while reusing existing buses, pools, and DTOs.
- **Wave 2 — Starfall re-entry VFX & Rydia-styled enemy battle zones (`retro_thruster.gdshader`, `ShipLandingController.cs`, `CtbEncounterPrototype.cs`):**
  - *What:* Added `entry_heat` uniform to `retro_thruster.gdshader` and safe uniform scanning/ramping/cooling in `ShipLandingController.cs` alongside free-fall → retro-burn `ThrusterParticles` intensity, `ShockwaveQuad` touchdown pulse, and `LandingDustRing` burst. Replaced flat enemy zone `StandardMaterial3D` meshes with `PainterAdeptRydia.CreateVoxelSurfaceMaterial(...)` keyed by enemy ID + zone `PrimaryTag.TagId`, mapping Healthy / Primed Magic / Damaged (`<50%`) / Broken states through `emissive_boost`, `row7_emissive_boost`, `wake_accent_color`, `grid_res`, and `palette_shift`.
  - *Why:* Brings the opening drop and CTB enemy silhouettes in line with the rest of the indexed-voxel aesthetic without altering hitboxes or `BattleHudController` / `LimbCalloutCard` projection.
- **Skyline grow-in, tag-driven palettes & dynamic zone-exit regeneration (`SkylineClusterSpawner.cs`, `SkylineScatter.cs`, `PainterAdeptRydia.cs`, `Game.cs`):**
  - *What:* Hero/satellite and simple scatter slots now spawn buried/squashed at ground level and ease-out smoothly to target height over `0.65s`; bumped active `SpawnRadius` (`128` → `192m`) and `RecycleRadius` (`256` → `320m`). Fixed `PainterAdeptRydia.CreateBiomeMaterial(RydiaBiomePrompt)` to call `PixelPaletteForge.ForContext(...)`, keyed `_surfaceMaterialCache` by seed + zoneId + sorted tags/descriptors, and added `RefreshZoneSurfaceMaterial(...)`. Updated `Game.TransitionToZone(...)` to rebuild `SkylineScatter` alongside `SpitefulCartographer`, reposition forward exit monoliths at seed/tag-derived bearings (`104–138m`), and log `[ZoneTransition]` ids, seeds, and tags.
  - *Why:* Eliminates jarring horizon pop-in, prevents stale same-seed palettes when AetherWeave/Tracery tags change, and ensures every zone jump visibly reshapes terrain, pixel resolution, skyline colors, and exit locations.

### Dual-Track Progression, Hotkeys, Aero-Cyber UI & Scene-Reload Stability

- **F5 Starfall skip & `P` Progression hotkey (`Game.cs`, `ProgressionTreeController.cs`, `CharacterSheetPanel.cs`, `GmDebugDeck.cs`):**
  - *What:* Switched `F5` (reserved for future beta QuickSave) and `Enter` during Starfall to call `RunQuickStartBypass()` directly (matching `--quick`). Added shared `ProgressionTreeController.ToggleOverlay(SceneTree)` bound to `P`, a `PATH [P]` button on `CharacterSheetPanel`, and the F9 debug deck.
  - *Why:* Speeds up manual testing and gives players a single unified entry point to allocate perk points without duplicating overlay instances.
- **Dual-track Level 100 / Job Rank 20 pipeline (`data/jobs_and_talents.json`, `ProgressionCalculator.cs`, `JobMasterySource.cs`, `CharacterSheetManager.cs`, `EncounterResult.cs`, `CtbEncounterPrototype.cs`):**
  - *What:* Added 5 starter jobs (`aether_blade`, `solar_bastion`, `void_stalker`, `lunar_weaver`, `astral_machinist`) capped at Rank 20 with cross-job talent slots at Ranks 5, 10, 15, and 20; quadratic XP/JP curves and tactical combat reward scaling (`BrokenLimbCount`, `ReactionTriggers`, `TurnCount`); `JobMasterySource : IModifierSource` with cross-job catalog/slot management (`LearnedCatalog`, `EquippedCrossJobTalentIds`, `GetUnlockedCrossJobSlotCount`, `RecordCatalogTalent`, `TryEquipCrossJobTalent`, `ClearCrossJobSlot`, `GetAvailableCrossJobPassives`, `RebuildCache`); wired `ProgressionTreeController` to read/spend `UnspentPerkPoints`.
  - *Why:* Connects tactical limb-break/reaction play directly to long-term character/job progression while flowing every bonus through the existing `IModifierSource` / `SheetMath` pipeline.
- **Aero-Cyber `JobDeckPanel` & `.tscn` hygiene (`JobDeckPanel.cs`, `CharacterSheetPanel.cs`, `BattleHud.tscn`):**
  - *What:* Aligned `JobDeckPanel.cs` with `CelestialHearts2.Ui.Theme` (`AeroPanelState`, `ChamferSize`) and `data/jobs_and_talents.json`, added shared `JobDeckPanel.ToggleOverlay(SceneTree)` wired to a `JOBS` button on `CharacterSheetPanel` (`BindJobMastery` + `OnLoadoutRebuilt += () => CharacterSheetManager.Instance.Rebuild()`), verified zero hardcoded `uid://` headers and `texture_filter = 1` across `LimbCalloutCard.tscn`, `BattleHud.tscn`, `ProgressionView.tscn`, and `JobDeckPanel.tscn`, and removed the broken script ref to missing `CtbTimelineStackController.cs`.
  - *Why:* Eliminates compile/scene-load mismatches and makes job switching and cross-job slotting live-update the sheet.
- **Post-ShipBay disposed-node & audio-bridge stability (`Game.cs`, `GmBrain.cs`, `StarLightAudioBridge.cs`, `CelestialMusicConductor.cs`):**
  - *What:* Guarded `GmBrain` provider lambdas with `IsInstanceValid` and `try/catch (ObjectDisposedException)`; cleared providers and unsubscribed `Game` handlers in `Game._ExitTree()`; reset `Input.MouseMode`, `_avatar.InputLocked`, and `CameraRig.IsGameplayActive` on ShipBay return; stored and unsubscribed all 11 `StarLight` handlers in `StarLightAudioBridge._ExitTree()`; added `CelestialMusicConductor._ExitTree()` and full timer/tension/`PitchScale = 1.0f` reset on `SetCombatState(false)`.
  - *Why:* Prevents `ObjectDisposedException` crashes when `Game` unloads to `ShipBay` and stops duplicate `StarLight` listeners from stacking and accelerating combat audio after scene reloads.

---

*Last updated: 2026-12-30 — Added F5 Starfall skip, `P` / `PATH [P]` / `JOBS` progression wiring, dual-track Level 100 / Job Rank 20 + cross-job catalog, Aero-Cyber scene hygiene, and ShipBay/audio-bridge lifecycle fixes.*
