# CelestialHearts2

A modern take on a SNES-era JRPG in Godot 4.7 (C#/.NET) with dynamic character, zone, story, and quest generation. Build ships, battle monsters, explore the stars, and somehow save the last sentient AI and the human race.

**Status:** M0 — skeleton green. Menus, scene flow, and event buses are live; gameplay systems are stubbed in per the design plan.

## Quick Start

```bash
# build (from this directory)
dotnet build

# run headless smoke test (N frames)
python C:/Users/admin/.claude/skills/godot-core/scripts/run_godot.py smoke --frames 180
```

Or open the project in Godot 4.7 (.NET build) and press F5. Main scene: `scenes/LoadingScreen.tscn` → MainMenu → Game.

## Project Layout

| Path | What's there |
|------|--------------|
| `autoloads/` | Singleton managers (see below) |
| `scenes/` | LoadingScreen, MainMenu, Game, SettingsMenu, CreditsScreen |
| `scripts/` | Per-scene C# scripts |
| `DesignPlan.md` | The full design plan — read this first |

## Autoloads (load order matters)

| Autoload | Role |
|----------|------|
| `SettingsManager` | Persistent settings (volume, etc.) |
| `SaveManager` | JSON save/load to `user://save.json`, versioned |
| `SceneManager` | Fade-based scene transitions + history stack |
| `AudioManager` | Music/SFX playback |
| `StarLight` | Fire-and-forget event bus. Typed channels via C# delegates: `Subscribe<T>(topic, handler)` / `Publish<T>(topic, payload)`. Topics: `scene.changed`, `game.state`, `save.loaded`, `save.saved`, `music.changed`, `entity.spawned`, `entity.despawned` |
| `Constellation` | Request-response command bus (stub — M2) |

## Systems (named in DesignPlan.md §5)

- **CreativeSeed** — character sheet / DNA descriptor for any entity type. Describes, does not spawn.
- **SkeletonGreen** — spawner/recycler manager; spawns entities created from CreativeSeeds, recycles them off-screen or on death.
- **SpitefulCartography** — zone map generation + on-screen content spawner/recycler.
- **Tracery** — branching-storyline simulation shared by QuestEngine and DialogueMachine.
- **PigeonPost** — in-game story mechanic reusing the StarLight/Constellation pub/sub patterns at the narrative layer.

## Conventions

- Build must stay green: `dotnet build` → 0 errors before any commit.
- Smoke test must pass: game runs headless with no script errors.
- Stub-first: every planned system exists in code as a harmless stub with a clear TODO boundary before it gets implemented.
- Don't overthink it: industry-standard patterns; novelty goes into names and feel, not architecture.
