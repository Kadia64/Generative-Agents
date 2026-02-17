# System Overview: Generative Agents

A local simulation of AI agents with memory, goals, and emergent behavior.
Three components work together to run the world, power the cognition, and observe everything.

> Note: Sections marked **[PLANNED]** describe the intended design but are not yet implemented.

---

## The Big Picture

```
┌─────────────────────────────────────────────────────────────────────┐
│                        Generative Agents                            │
│                                                                     │
│  ┌──────────────────┐   TCP    ┌──────────────────────────────────┐ │
│  │  Open World      │◄────────►│           agent/                 │ │
│  │  Server (C#)     │  :5000   │  (Python LLM brain)              │ │
│  │                  │          │                                  │ │
│  │  - World grid    │          │  Cognitive Pipeline:             │ │
│  │  - Pathfinding   │          │  → Perceive (state from server)  │ │
│  │  - Buildings     │          │  → Memory (scored retrieval)     │ │
│  │  - Time          │          │  → Reflect (insight generation)  │ │
│  │  - Actions       │          │  → Plan (daily/hourly schedule)  │ │
│  └──────────────────┘          │  → Decide (LLM via Ollama)       │ │
│                                │  → Act (send action to server)   │ │
│                                └───────────────┬──────────────────┘ │
│                                                │ WebSocket [PLANNED] │
│                                                │ :8765               │
│                                ┌───────────────▼──────────────────┐ │
│                                │           monitor/               │ │
│                                │       (React web UI)             │ │
│                                │                                  │ │
│                                │  - World View    - Memory        │ │
│                                │  - LLM Debug     - Server Log    │ │
│                                │  - Network       - Config        │ │
│                                └──────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────────┘
```

---

## Component 1: Open World Server

**Language:** C# (.NET 8)
**Entry point:** `Open World Server/Program.cs`
**Port:** TCP 5000

### What it owns
The server is the source of truth for everything physical:
- The 100×15 world grid (walls, floors, doors, items)
- Agent position and movement
- Buildings and their interior objects
- World time (12-hour clock, 1 real second = 1 game minute)
- Pathfinding (A* algorithm)
- Action execution (what the agent can do)

### How it works
The main loop runs at ~60fps:
1. Handle any incoming TCP messages (action requests, state requests)
2. Step the active pathfind (move agent one tile along A* path if moving)
3. Push pathfind events to client when state changes (arrived, stopped at door, etc.)
4. Update and render the world to the console

The console terminal shows: the world grid, connection status, and current time.
All other debug output goes through `ServerLog.Log()` → state message `debug_log` field → monitor.

### Key systems

**Action Registry** (`Actions/`):
Plug-in pattern. Each action implements `IAction`. Currently registered:
`move`, `wait`, `go_to`, `pathfind`, `halt`, `interact`, `scan`, `chain`

**Go-To Action** (`Actions/GoToAction.cs`):
Resolves semantic targets like `"shop.computer"` to world coordinates, then starts A* pathfinding.
The agent sends one `go_to` action and then waits for a `pathfind_event: arrived`.

**Buildings** (`WorldObjects/`):
`BuildingFactory` creates named buildings with entrance coordinates and interior objects.
Current world: Home at (10,4) with bed/desk, Shop at (25,4) with computer/filing_cabinet.

**ServerLog** (`ServerLog.cs`):
Thread-safe static buffer. Any C# code calls `ServerLog.Log("msg")` instead of `Console.WriteLine()`.
On every state response, `ServerLog.Drain()` empties the buffer into the `debug_log` array.

### Future: MonoGame
The ASCII console rendering will eventually be replaced with MonoGame (2D game engine).
The action system, TCP protocol, pathfinding, and world logic will stay the same.
Only the rendering layer changes.

---

## Component 2: Agent

**Language:** Python 3
**Entry point:** `agent/main.py`
**Connects to:** C# server on TCP port 5000
**Hosts:** WebSocket server on port 8765 [PLANNED]

### What it owns
All AI cognition. The agent perceives the world through the server's eyes,
processes what it sees, and decides what to do.

### Cognitive Pipeline

```
State from server
       │
       ▼
  ┌─────────┐      ┌──────────┐      ┌──────────┐
  │ Perceive│ ───► │  Memory  │ ───► │ Reflect  │   Phase 1 ✅
  │         │      │ retrieve │      │ (insight)│   Phase 2 🔲
  └─────────┘      └──────────┘      └─────────┘
                                          │
                                          ▼
                                     ┌──────────┐
                                     │   Plan   │   Phase 4 🔲 (priority)
                                     │ (daily/  │
                                     │ hourly)  │
                                     └────┬─────┘
                                          │
                                          ▼
                              ┌───────────────────────┐
                              │   Decide (LLM call)   │   Phase 1 ✅
                              │   via Ollama          │
                              └───────────┬───────────┘
                                          │
                                          ▼
                                    ┌──────────┐
                                    │   Act    │
                                    │ (send to │
                                    │  server) │
                                    └──────────┘
```

### Phases of Cognition

| Phase | Name | Status | What it adds |
|-------|------|--------|-------------|
| 1 | Memory + Importance Scoring | ✅ Done | LLM scores memories 1-10, retrieval by recency×importance |
| 2 | Reflection | 🔲 Planned | Generates insights from memories when importance sum > 150 |
| 3 | Embeddings + Relevance | 🔲 Planned | sentence-transformers, semantic retrieval |
| 4 | Hierarchical Planning | 🔲 Priority | Daily plan → hourly schedule → task decomp, ~90% fewer LLM calls |
| 5 | Multi-Agent Social | 🔲 Future | Multiple agents, conversations, relationships |

### Key files

| File | Role |
|------|------|
| `cognitive.py` | Main loop: perceive → decide → act, state machine |
| `brain.py` | LLM prompting, modular prompt system (IDENTITY, GRID, ACTIONS, STRATEGY, TASK, FORMAT) |
| `memory.py` | `ScoredMemory` class: stores observations with importance scores |
| `llm.py` | Ollama HTTP client wrapper |
| `client.py` | TCP socket client, emits hooks on network events |
| `hooks.py` | Event system: `hooks.emit("decision", ...)`, `hooks.emit("server_debug", ...)` etc. |
| `logger.py` | Writes `agent/logs/run_TIMESTAMP.json` with full session data |

### Hooks system
The `hooks` object is the internal event bus. Components fire events, and listeners
(the monitor) pick them up. Current events:

| Event | When fired | Data |
|-------|-----------|------|
| `decision` | After each LLM decision | action, thought, world_time, memory |
| `llm_request` | Before LLM call | system_prompt, user_message |
| `llm_response` | After LLM response | raw_response, parsed_result |
| `network_send` | Before TCP send | direction, message |
| `network_receive` | After TCP receive | direction, message |
| `server_debug` | When state has debug_log entries | messages[] |

### WebSocket server [PLANNED]
The agent will run a WebSocket server alongside the cognitive loop.
Hook listeners will broadcast events to connected monitor clients instead of
pushing to Tkinter queues (current approach with gui.py).

Rough idea:
```python
# agent runs both:
asyncio.run(websocket_server(port=8765))   # broadcasts hook events to browser
cognitive_loop.run()                        # existing loop, unchanged
```

---

## Component 3: Monitor [PLANNED]

**Technology:** React (web frontend)
**Connects to:** Python agent WebSocket on port 8765
**Viewable in:** Any browser, controllable via Playwright MCP for automated testing

### What it shows
A real-time dashboard with tabs:

| Tab | Contents |
|-----|---------|
| **World View** | Agent position, current building, 5×5 vision grid, status |
| **Memory** | All memories with importance scores, retrieval rank |
| **LLM Debug** | Prompt sent to LLM, raw response, parsed action |
| **Server Log** | C# debug output (from `debug_log` in state messages) |
| **Network** | Raw TCP messages between Python and C# (in/out) |
| **Config** | Model selection, memory size, connection settings, start/stop agent |

### Why React instead of Tkinter
- Browser-based = works on any OS, no display setup needed on Linux
- Playwright MCP can drive it for automated testing
- Much easier to build rich UIs (charts, collapsible trees, color coding)
- Can be viewed remotely if needed

### Data flow [PLANNED]
```
C# server
  └─ debug_log in state ──► Python client.py
                                └─ hooks.emit("server_debug")
                                        └─ WebSocket broadcast
                                                └─ Monitor "Server Log" tab

LLM call in brain.py
  └─ hooks.emit("llm_request")
  └─ hooks.emit("llm_response")
        └─ WebSocket broadcast
                └─ Monitor "LLM Debug" tab

Cognitive decision in cognitive.py
  └─ hooks.emit("decision")
        └─ WebSocket broadcast
                └─ Monitor "World View" + decision log
```

---

## Data Persistence

| What | Where | Committed? |
|------|-------|-----------|
| Agent session logs | `agent/logs/run_TIMESTAMP.json` | No (gitignored) |
| Research reference | `project_research/` | No (gitignored) |
| Phase implementation plans | `docs/plans/phase-*.md` | Yes |
| Claude reference docs | `.claude/docs/` | Yes |
| Claude implementation plans | `.claude/plans/` | Yes |

---

## World Layout (current)

```
+-------------------------------------- 100 tiles wide --------------------------------------+
|                                                                                           |
| [Home (10,4)]                [Shop (25,4)]                                                |
|  ┌──────────────┐             ┌──────────────────┐                                        |
|  │ B    D       │             │ C    F           │                                        |
|  │              │             │                  │                                        |
|  │              │             │                  │                                        |
|  └──────┬───────┘             └──────┬───────────┘                                        |
|         │ entrance                   │ entrance                                           |
|         ▼ (10,9)                     ▼ (25,9)                                             |
|                                                                                           |
|                         Agent spawns at (13,7)                                            |
|                                                                                           |
+-------------------------------------------------------------------------------------------+

B=Bed  D=Desk  C=Computer  F=Filing Cabinet
```

---

## Running the Full System

```bash
# Terminal 1: C# game server
cd "Open World Server" && dotnet run

# Terminal 2: Python agent (AI mode)
cd agent && python main.py --ai

# Terminal 3: React monitor [PLANNED — not built yet]
cd monitor && npm run dev
# then open http://localhost:5173 in browser
```
