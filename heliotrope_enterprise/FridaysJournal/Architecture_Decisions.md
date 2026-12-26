# Architecture Decisions - CelestialHearts2

## Core Design Pillars
- **Platform:** C# on Godot 4.7.
- **Simulated FPS:** Game logic paints at 24fps; camera/input at native refresh.
- **Architecture:** Tracery-driven procedural generation.
- **Entity Model:** Zones are entities (have NarrativeTags, CreativeSeeds, etc.).
- **Networking:** Standalone (No online dependencies).

## Technical Specifications
- **Save Format:** JSON to `user://save.json`.
- **Input Map:** WASD, Space, E, Esc.
- **Bus System:** `StarLight` (Pub/Sub) and `Constellation` (Req/Res).
- **Rendering:** Priority on zero-allocation and RID-based offloading for distant objects.

## Aesthetics
- **UI:** DOS/Terminal phosphor theme (cyan/orange) with CRT shaders.
- **World:** SNES-era framing with PS1x vertex wobble/grit.

## Heliotrope Enterprise Architecture (The "System within a System")
**The "Why":**
As we move toward agentic AI, the primary friction is *trust* and *observability*. We aren't just building a game; we're building a container for autonomous systems. Heliotrope Enterprise serves as the industrial "OS" layer. It provides the structure for agents to "do" things without the risk of them melting the entire project. It's about creating a deterministic, auditable environment where an AI can act as a citizen of the world rather than just a ghost in the machine.

**The "How":**
1.  **Resonance Kernel**: The pulse-based heartbeat. Everything in the Enterprise must "pulse" to be alive. This ensures we have a 1:1 mapping of every state change to a log entry.
2.  **Action Request Pattern**: Agents never directly touch variables. They submit `ActionRequests`. This allows the `ContentEngine` to act as a gatekeeper, validating, sanitising, and executing actions.
3.  **Ledgering**: A dual-stream logging system (Structured JSON + Human Readable). This is for the forensic trail—knowing exactly what an agent did, when, and why.
4.  **StateStore & WorldState**: Separating the *logic* of the world from the *data* of the world. The `WorldState` manages entities, while the `StateStore` manages the meta-variables of the Enterprise itself.
5.  **Orchestration**: A centralized boot and lifecycle management system that ensures the Enterprise is fully nominal before any agents are allowed to take the wheel.

*Friday's Note: This is the infrastructure for the singularity. We're building the rules of the game so that the agents can play it perfectly.*