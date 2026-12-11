# CelestialHearts2 — Design Plan

Status: **Scaffold v0.1** — pillars locked, awaiting Boss's feature & aesthetic pass (in progress).

---

## 1. Vision

**A modern take on a SNES-era JRPG featuring dynamic character, zone, story and quest generation. Build ships, battle monsters, and explore the stars while attempting to somehow save the last sentient AI and the human race.**

## 2. Hard Constraints (locked)

These are non-negotiable development rules:

1. **Standalone** — single-player, no online dependency.
2. **C# on Godot 4.7** — existing project skeleton (`New Game Project.csproj`, autoloads, scene flow). Never invent `.csproj` files; build from the Godot-generated one.
3. **Build stays green** — every commit compiles: `cs_build.py` / `dotnet build` must pass before moving on.
4. **Playable at all times** — the game runs and is playable throughout development, not just "works in editor." Verify with `run_godot.py smoke`.
5. **Stub-first systems** — planned systems are stubbed into code (or commented) until fully implemented. A stub means: exists in the scene graph / call chain, does nothing harmful, has a clear TODO boundary.
6. **One feature at a time** — each feature lands behind a green build + smoke test before the next starts.

## 3. CreativeSeed (locked name)

Central info generator: produces core data consumed by multiple other systems (maps, quests, dialogue, visuals). Also the bio+synthetic merged DNA simulator — **print viable DNA/RNA based on x86 LLM output**.

- User-approved name; use "CreativeSeed" consistently in all docs, code identifiers, and UI.
- Role: a *generator service* other systems query, not just flavor text.
- Open design questions (Boss to answer):
  - What does the player do with seeds? Grow / breed / ship?
  - How much of the "LLM output → DNA" pipeline is simulated vs. abstracted for gameplay?
  - Minigame, progression system, or both?

## 4. Existing Architecture (do not re-wade)

- **Autoloads (singletons):** `SceneManager.Instance`, `AudioManager.Instance`, `SaveManager.Instance`, `SettingsManager.Instance`.
- **Scene flow:** Loading → MainMenu → Game (pause) / Settings / Credits.
- **Save format:** JSON to `user://save.json` with a version field.
- **Input map (`project.godot`):** WASD move, Space jump, E interact, Esc pause.
- **Current state:** menus + transitions work; no gameplay yet. `Bootstrap.cs` is an empty stub; `MainMenu.OnContinuePressed()` and `AudioManager.PlayMenuMusic()` are placeholders.

## 5. System Architecture (Boss-approved names)

All generators feed off **Tracery** — the home-brewed branching-storyline simulation used by every narrative/zone system.

| System | Role | Notes |
|--------|------|-------|
| `CreativeSeed` | Core info generator; DNA/RNA simulator from x86 LLM output | Consumed by multiple systems (see §3) |
| `SpitefulCartography` | Zone map generation | Feeds meshes to the normal-map system |
| `QuestEngine` | Quest generation | Uses Tracery for branching questlines |
| `DialogueMachine` | Dialogue generation | Uses Tracery for branching dialogue |
| `Tracery` | Home-brewed branching-storyline simulation library | Shared dependency of the above; build early, test in isolation |
| Normal-map system (name TBD — Boss to name) | Generates normal maps onto SpitefulCartography meshes | Cool name wanted |
| Living-pixels system (name TBD) | Artist-reference generator for "moving, breathing, bouncing, jiggling" pixels | Candidate: particle shaders |

**WorkBench1 reuse:** some singleton systems may be directly reusable; others are Python and need C# conversion. Action item: inventory WorkBench1 singletons vs. this list before M2.

## 6. Feature List (TBD — Boss's pass)

> Fill in as: `[ ] feature name — one-line intent, priority (MVP / v1 / stretch)`

- [ ] TBD
- [ ] TBD

## 6. Aesthetics & Tone (TBD — Boss's pass)

> Art direction, palette, music/SFX vibe, UI language.

- TBD

## 7. Milestones

| Milestone | Definition of done |
|-----------|-------------------|
| M0 — Skeleton green | Build passes, smoke test passes, menus navigable (current state) |
| M1 — First playable loop | One core interaction works end-to-end in a running build |
| M2 — Tracery + CreativeSeed stubs | Both scaffolded, unit-testable in isolation, build green |
| M3 — MVP | Feature list section 6 items marked MVP all playable |

## 8. Dev Loop (per feature)

1. Stub the system into code/scene graph.
2. Implement incrementally.
3. `cs_build.py` → must pass.
4. `run_godot.py smoke` → game runs, no script errors.
5. Commit only when both are green.

---

*Last updated: 2026-12-10 — system architecture added (CreativeSeed / SpitefulCartography / QuestEngine / DialogueMachine / Tracery / normal-map + living-pixels TBD).*
