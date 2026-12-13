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

### Buses (live, M0+)

| Bus | Pattern | Status |
|-----|---------|--------|
| `StarLight` | Fire-and-forget event bus. Typed channels via C# delegates (`Subscribe<T>` / `Publish<T>`), no Godot signal marshaling. Predefined topics: `scene.changed`, `game.state`, `save.loaded`, `save.saved`, `music.changed`, `entity.spawned`, `entity.despawned`, `zone.generated`, `zone.landed`. | **Implemented** (autoload) |
| `Constellation` | Request-response command bus ("ask a system, wait for an answer"). Capability registry + timeouts. | Stub — M2 implementation |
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
| XP / Leveling | Real progression system | XP thresholds, level-up stat gains; the joke was canon |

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

---

*Last updated: 2026-12-10 — intro flight sequence + zone system plan (§12): zones-as-entities decision, ZoneManager deterministic seeds, NarrativeTags/Flux abilities, cyan/orange CRT terminal UI canonicalized in §7, feature list filled.*
