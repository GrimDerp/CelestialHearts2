# 🦊 WorkBench1 - Agent Guide

This document provides essential context for agents working in the WorkBench1, shell, and FridayCore codebases. Focus on non-obvious patterns, conventions, and gotchas that aren't self-evident from reading a few files.

## Codebase Navigation & Token Rules
1. **Map First:** Always read `REPO_MAP.md` before searching or opening `.cs` files. 
2. **No Full-File Reads:** Never read a `.cs` file over 150 lines in full. Use
`REPO_MAP.md` line numbers to read targeted 50–80 line slices around the target
method.
3. **Scene Inspection via MCP:** Do not read raw `.tscn` text files to understand node
trees; query the live/editor scene tree via your Godot MCP tool instead.
4. **One Subsystem Per Session:** Audit one vertical slice at a time (e.g.,
`PlayerStateMachine` -> `CameraRig`). Write findings to `AUDIT.md`, then clear session
context before starting the next slice.

## 🎮 Godot 4.7 Documentation Reference

- **Local Reference Path:** `F:/AiStuff/Projects/WorkBench1/Godot-Docs-4-7`

- **API & Class Lookups:** Before writing or modifying code using unfamiliar Godot 4.7 nodes, signals, enums, or C# methods, read `F:/AiStuff/Projects/WorkBench1/Godot-Docs-4-7/classes/class_<classname>.rst` (in lowercase, e.g., `class_characterbody3d.rst`). Do not guess Godot 4.x API signatures from older 3.x or 4.0–4.3 memory.
- **Conceptual & C# Guides:** For engine patterns, shaders, or C#-specific differences (such as PascalCase naming and `Signal` delegates), search `F:/AiStuff/Projects/WorkBench1/Godot-Docs-4-7/tutorials/` using grep/search tools rather than reading large tutorial trees indiscriminately.
- **Read-Only Constraint:** Never modify, create, or delete files inside `F:/AiStuff/Projects/WorkBench1/Godot-Docs-4-7`.
- **Translate `.rst` `snake_case` to C# `PascalCase`:** Godot's `.rst` class docs list GDScript method/property names (e.g., `set_cell_item`, `billboard`). In C#, convert methods to `PascalCase` (`SetCellItem`), use C# properties instead of `set_*` methods (`Billboard = BaseMaterial3D.BillboardModeEnum.FixedY`, `Shaded = true`), and check enum names carefully (`FixedY`, not `Y_Sorted`).
- **Never Invent `.csproj` Files:** Always run `dotnet build` from the root directory containing the existing Godot-generated `<ProjectName>.csproj` (which uses `<Project Sdk="Godot.NET.Sdk/...">`). Never generate standalone `.csproj` files.
- **Clean Up Smoke Tests:** Remove temporary test files like `Scripts/SmokeTestArena.cs` and any stray `Scripts.csproj` once verification passes.


## 📡 MCP Port Map (Friday RAG rig)

| Port | Service | Start command (run from `F:/AiStuff/Projects/WorkBench1`) |
|------|---------|-----------------------------------------------------------|
| 8000 | RAG read/search (`search_local_docs`, `sync_local_docs`) | `C:/Python311/python.exe rag_mcp_server.py --sse` |
| 8001 | Browser MCP (Playwright) — NOT a journal | `C:/Python311/python.exe friday-browser/server.py --transport sse --port 8001` |
| 8002 | Godot AI MCP (auto-starts with the editor) | — |
| 8003 | Journal write (`write_memory`, `list_memories`, `read_memory`) → `file_storage/journal/` | `C:/Python311/python.exe journal_mcp_server.py --sse` |
| 11434 | Ollama (embeddings: `nomic-embed-text:latest`) | — |

- `file_storage/` is the source of truth; `rag_data/` (ChromaDB) is a rebuildable cache. Recovery: move corrupt sqlite aside, wipe `rag_data/`, run `C:/Python311/python.exe rag_pipeline.py`.
- The 8000 read server self-syncs `file_storage/` on every search, so journal writes to 8003 become searchable with no manual step.
- Health check: `curl -s -o NUL -w "%{http_code}" --max-time 5 http://localhost:8000/sse` → `200` (exit code 28 is just curl's max-time on a streaming SSE endpoint, not an error).

## 📋 Essential Commands & Background Jobs

### Background Jobs & `job_output` Rules
- **Never poll persistent servers with blocking `job_output`.** Dev servers, game engines, and file watchers do not exit on their own.
- **Redirect logs to a file.** When starting a background process, redirect output to a log file (e.g., `command > .crush-job.log 2>&1 &`) and inspect it with `tail -n 30 .crush-job.log` instead of calling `job_output`.
- **Use short timeouts and one-shot checks.** Prefer commands that exit immediately (builds, headless test runs, `curl` health checks) over background jobs.
- **Clean up immediately.** Always run `job_kill` as soon as a verification step finishes. Never leave background jobs running across user turns.

### Quick Reference Commands

| Task | Command / Code |
|------|----------------|
| Install dependencies | `pip install -e .` |
| Run tests | `pytest` or `pytest tests/` |
| Start Friday Core | `python friday-core/src/main.py` |
| Start Browser Server | `python friday-browser/server.py --transport sse --port 8001` |
| Start Webhook Sandbox | `cd webhook_sandbox && python run_sandbox.py` |
| Run Chaos Tests | `python webhook_sandbox/chaos_client.py` |
| List MCP servers | `registry.list_servers()` |
| Get agent stats | `agent.get_stats()` |
| Submit task | `orchestrator.submit_task(...)` |

### Common Paths & Configs
- **Package management**: `pip install -e .` for editable installs from `pyproject.toml`
- **Configuration**: All MCP server configs live in `friday-core/config/settings.yaml`
- **Scratchpad**: Default location is `C:/Users/admin/.lmstudio/scratchpads/g` (configurable)

---

## 🧬 Agent Manifest & Registry

**Full Agent Inventory**: [`agent_manifests/all_agents_manifest.json`](../agent_manifests/all_agents_manifest.json)

A comprehensive registry of all agents, synths, and AI entities across the WorkBench1 ecosystem:
- Core agents (Friday, Multi-Agents Framework, Battle Agents)
- Heliotrope Enterprise characters (Celia, Lipsync)
- Game agents (Thread-of-Blue, Unleashed-Harness, Azur Lane MVP)
- Language-specific agents (7 Dragon-Slaying Devs)
- Infrastructure services (StarshipAI microservices)

**Quick Reference**: See [`agent_manifests/README.md`](../agent_manifests/README.md) for tags, personalities, and visual profiles.

---

## 🏗️ Architecture Overview

### Core Components

 new for shell

### Data Flow
1. **User Input** → `friday-core/src/main.py` (CLI) or `friday-browser/server.py` (browser automation)
2. **MCP Client Registry** (`common/mcp_client.py`) loads server configs from YAML
3. **Tools Execution** via `multi-agents/tool_registry.py` for custom tools
4. **RAG Engine** (`multi-agents/rag_engine.py`) handles document retrieval and vector search
5. **Cache Manager** (`multi-agents/cache_manager.py`) stores query results to avoid redundancy

---

## 🎯 Key Components & Patterns

### MCP Client Registry Pattern
The `MCPClientRegistry` in `common/mcp_client.py` is the central hub for connecting to external MCP servers:

```python
from common.mcp_client import get_mcp_registry

registry = get_mcp_registry()
servers = registry.list_servers()  # ['local-rag', 'friday-browser']
tools = await registry.list_tools("local-rag")
result = await registry.call_tool("local-rag", "query_documents", {"query": "..."})
```

### Multi-Agent Orchestrator & Task Flow
`MultiAgentOrchestrator` manages task queues (`Task` with priority `1-10`) and agent lifecycle states (`IDLE`, `BUSY`, `ERROR`, `COMPLETED`). Always check agent state before assigning tasks.

```python
from multi_agents.orchestrator import MultiAgentOrchestrator

orchestrator = MultiAgentOrchestrator()
orchestrator.add_agent(agent)  # Injects shared components

task = await orchestrator.submit_task(
    description="Analyze ML concepts",
    query="What are the main types of machine learning?",
    priority=8
)
```

### Instance Sharing Best Practices ✅
All core components should be **singleton instances shared across the system** via `MultiAgentOrchestrator`:
- `rag_engine`: Single RAG engine (prevents duplicate document indexing)
- `cache_manager`: Central cache with 4 LRU layers (`QueryCache` 600s TTL, `EmbeddingCache` 1800s TTL, `DocumentCache` LRU without TTL, `ResultCache` 900s TTL)
- `tool_registry`: Unified tool registry (`CalculatorTool`, `WebSearchTool`, `FileTool`, `TimeTool`)

```python
# ✅ GOOD: Inject shared components via orchestrator
orchestrator = MultiAgentOrchestrator()
agent = SimpleAgent(name="Researcher")
orchestrator.add_agent(agent)

# ❌ BAD: Instantiate separate engines/caches per agent
agent1 = SimpleAgent(name="A", rag_engine=RagEngine(), cache_manager=CacheManager())
```

Use `orchestrator.clear_all_components()` to reset shared components during testing.

---

## 🔑 Important Gotchas & Conventions

### Port Number Conventions
**Always use ports `8010–8099`** for microservices and webhook sandboxes. Standard ports are reserved:
- Port `8000`: RAG Read MCP endpoint (`http://localhost:8000/sse`)
- Port `8001`: RAG write MCP endpoint (`http://localhost:8001/sse`)
- Port `8002`: Godot AI MCP endpoint (`http://localhost:8001/sse`)
- Port `11434`: Ollama LLM server

### MCP Server URLs
Always include the `/sse` suffix in YAML configs:
```yaml
local-rag:
  url: "http://localhost:8000/sse"  # Correct
```

### Path Separators
- Use forward slashes `/` or `pathlib.Path` for cross-platform compatibility (e.g., `"F:/AiStuff/Projects/WorkBench1"`). Watch out for spaces in older folder paths.

### Configuration Loading (`TODO`)
`_load_config()` in `friday-core/src/agent.py` currently returns a hardcoded dictionary (`mcp_servers` and `file_ops`) and still needs proper YAML parsing implemented for production use.

### File Operations & Timeouts
- Use `Agent.read_file()` / `write_file()` for standard files, and prefer MCP filesystem tools for large files.
- Default timeouts (`settings.yaml`): Python `30,000ms`, Shell `10,000ms`, Browser `60,000ms`. Max concurrent operations: `4`.

---

## 📝 Code & Testing Conventions

### Naming & Style
- **Variables / Functions**: `snake_case`
- **Classes**: `PascalCase`
- **Constants**: `UPPERCASE_WITH_UNDERSCORES`
- **Docstrings**: Google-style format; inline comments should explain **why**, not **what**.

### Testing (`tests/`)
- Run with `pytest tests/`.
- Keep tests standalone without external dependencies; use single functions per scenario with clear docstrings.

### Webhook Sandbox & Chaos Testing
Three microservices run on ports `8010–8012` (`cd webhook_sandbox && python run_sandbox.py`):
- **Producer (`8010`)**: `http://localhost:8010/checkout`
- **Interceptor (`8011`)**: `http://localhost:8011/webhook`
- **Consumer (`8012`)**: Processes incoming payloads

Run `python webhook_sandbox/chaos_client.py` to test 5 resilience scenarios: valid payment (`200 OK`), tampered payload (`401`), stale timestamp (`401`), duplicate `order_id` (idempotency), and missing signature (`401`).

---

## 📦 Package Dependencies

- **Core (`pyproject.toml`)**: `pyyaml>=6.0`, `fastmcp>=2.0`, `httpx>=0.27`
- **Dev (`pyproject.toml`)**: `pytest>=8.0`
- **Browser (`friday-browser/requirements.txt`)**: `playwright`, `pyyaml`

---

## 📚 Additional Resources

