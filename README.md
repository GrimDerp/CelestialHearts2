# CelestialHearts2

🚀 **CelestialHearts2** — A modern generative take on a SNES-era JRPG where every playthrough is unique. 
Build starships, battle cosmic horrors, explore procedurally-generated worlds, and uncover the ancient secrets of the stars in order 
to save the last sentient AI and all of humanity from a terrible ancient threat.

[![Godot 4.7](https://img.shields.io/badge/Godot-4.7-blue.svg)](https://godotengine.org/)
[![C#/.NET](https://img.shields.io/badge/Language-C--PascalCase-blue)](https://docs.microsoft.com/dotnet/csharp)
[![Generative Systems](https://img.shields.io/badge/Features-Dynamic%20Content-green)](README.md#generative-systems)
[![Build Status](https://img.shields.io/badge/Status-M0%20-%20green)](#)

## 🎮 What Makes This Special

Most games have static content. **CelestialHearts2** generates it on the fly:

- **Infinite Characters** — Each NPC, enemy, and ally is a unique personality born from `CreativeSeed` DNA descriptors
- **Living Worlds** — `SpitefulCartography` hand-crafts zones, dungeons, and ruins that feel hand-designed but never repeat
- **Branching Narratives** — `Tracery` derived grammar engines weave quests and dialogue into living stories that react to your choices
- **Dynamic Quests** — Every mission is a fresh narrative arc, not a reused template

No two playthroughs are alike. Ever.

## 📦 Generative Systems

Our core architecture uses named systems with distinct personalities:

| System | Purpose | Why It's Cool |
|--------|---------|---------------|
| **CreativeSeed** | Entity DNA & character sheets | Describes, doesn't spawn — generates truly unique entities on demand |
| **SkeletonGreen** | Spawner/recycler manager | Efficient entity lifecycle management with automatic cleanup |
| **SpitefulCartography** | Zone map generation | Procedural worlds that feel hand-crafted, not random |
| **Tracery** | Branching narrative engine | Grammar-based story generation shared by quests and dialogue | 
| **PigeonPost** | In-game story delivery | Pub/sub narrative layer that feels like an actual messaging system |

## 🛠️ Quick Start
**Ready to play?** Open in Godot 4.7 and start your first procedurally-generated adventure! 🌟

###🎯 Build & Run

```bash
# Build (from this directory)
dotnet build

# Run headless smoke test (N frames)
python run_godot.py smoke --frames 180
```

Or open the project in **Godot 4.7** (.NET build) and press F5. Main scene: `scenes/LoadingScreen.tscn` → MainMenu → Game.

## 📁 Project Layout

| Path | Contents |
|------|----------|
| `autoloads/` | Singleton managers (Settings, Save, Scene transitions, Audio, Event buses) |
| `scenes/` | LoadingScreen, MainMenu, Game, SettingsMenu, CreditsScreen |
| `scripts/` | Per-scene C# scripts |
| `DesignPlan.md` | Full design documentation |

## 📚 Autoloads (Load Order Matters)

| Autoload | Role |
|----------|------|
| **SettingsManager** | Persistent settings (volume, preferences) |
| **SaveManager** | JSON save/load to `user://save.json`, versioned |
| **SceneManager** | Fade-based scene transitions + history stack |
| **AudioManager** | Music/SFX playback with bus control |
| **StarLight** | Fire-and-forget event bus. Typed channels via C# delegates: `Subscribe<T>(topic, handler)` / `Publish<T>(topic, payload)`. Topics: `scene.changed`, `game.state`, `save.loaded`, `entity.spawned` |
| **Constellation** | Request-response command bus (M2) |

