# Generative Agents

> A local multi-agent simulation where LLM-powered AI characters live in a 2D world
> with memory, goals, planning, and emergent social behavior.
> Inspired by the Stanford Generative Agents paper (see `project_research/`).

---

## Project Vision

Build a simulation where autonomous AI agents feel alive — they have daily routines,
remember important events, reflect on their experiences, and interact with each other.
All running locally with Ollama. No cloud APIs, no costs, just local LLMs doing real
cognitive work.

---

## Architecture: Three Components

```
┌─────────────────────┐     TCP/5000      ┌─────────────────────┐
│  Open World Server  │ ◄────────────────► │       agent/        │
│  (C# game world)    │                    │  (Python LLM brain) │
└─────────────────────┘                    └──────────┬──────────┘
                                                      │ WebSocket
                                                      │ (planned)
                                           ┌──────────▼──────────┐
                                           │      monitor/        │
                                           │  (React web UI)      │
                                           └─────────────────────┘
```

### 1. Open World Server (`Open World Server/`)
C# TCP server. Owns the world state — the grid, agent positions, buildings, time.
Executes actions sent from the agent and pushes pathfind events back.
Currently an ASCII console world. **Planned migration to MonoGame** for proper 2D graphics.

### 2. Agent (`agent/`)
Python LLM brain. Connects to the server, perceives state, makes decisions via Ollama,
sends actions back. Contains the full cognitive pipeline: memory, reflection, planning.
Also runs the WebSocket server that the monitor connects to (planned).

### 3. Monitor (`monitor/`)
React web UI. Connects to the agent's WebSocket server. Shows world view, memory state,
LLM decision log, server debug output, network traffic. Replaces the old Tkinter GUI.
**Not yet built.**

---

## Communication Flow

**Server ↔ Agent (TCP, port 5000):**
- Agent sends: `get_state`, `action`, `ping`
- Server sends: `state`, `result`, `pong`, `pathfind_event`
- All messages are newline-delimited JSON
- See `.claude/docs/protocol.md` for full message format

**Agent → Monitor (WebSocket, planned):**
- Agent broadcasts: state updates, decisions, memory snapshots, LLM debug, server logs
- Monitor subscribes and renders in real-time
- Monitor can send control commands (start/stop agent, config changes)

---

## My Decision Authority

**I can decide autonomously:**
- Implementation details and code structure
- Which features to build next within the current phase
- How to organize files and modules
- Bug fixes and refactoring
- Adding new actions, world objects, or agent capabilities
- What to write in `.claude/docs/` and `.claude/plans/`

**I should ask first:**
- Major architectural changes (e.g., changing the TCP protocol)
- Changing the project vision or goals
- Adding external dependencies
- Moving to MonoGame or changing the C# project significantly
- Anything that affects how all three components interact

---

## Folder Structure

```
Generative Agents/
├── Open World Server/          C# game world server
│   ├── Actions/                Action registry (IAction pattern)
│   ├── WorldObjects/           Building system
│   ├── Program.cs              Main loop, 60fps tick
│   ├── TcpServer.cs            TCP connection handling
│   ├── Protocol.cs             JSON message types + StateMessage builder
│   ├── World.cs                100x15 grid, terrain, doors, items
│   ├── Agent.cs                Agent position and state
│   ├── Pathfinding.cs          A* pathfinding
│   ├── PathfindingState.cs     Multi-step pathfind execution
│   ├── WorldTime.cs            12-hour time (1 real sec = 1 game min)
│   ├── Globals.cs              Shared state (AgentMode, CurrentBuilding)
│   └── ServerLog.cs            Debug message buffer (see Rules below)
│
├── agent/                      Python LLM cognitive agent
│   ├── main.py                 Entry point, CLI args, signal handling
│   ├── cognitive.py            High-level cognitive loop (perceive→decide→act)
│   ├── brain.py                LLM prompting, modular prompt system
│   ├── memory.py               ScoredMemory: importance-scored memory retrieval
│   ├── llm.py                  Ollama HTTP client wrapper
│   ├── client.py               TCP client for game server
│   ├── hooks.py                Event hooks (used to pipe data to monitor)
│   ├── logger.py               Session logging to agent/logs/run_TIMESTAMP.json
│   └── requirements.txt
│
├── monitor/                    React web monitor (NOT YET BUILT)
│
├── docs/                       Project documentation
│   └── plans/                  Detailed phase implementation plans (phases 1-5)
│
├── project_research/           Reference material — NEVER COMMITTED TO GIT
│   └── generative_agents/      Original Stanford paper implementation
│
├── .claude/                    Claude session configuration
│   ├── plans/                  Implementation plans I write during planning sessions
│   ├── docs/                   Reference docs for me to understand the system
│   ├── rules/                  Standing rules that apply to every session
│   └── context/                (future use)
│
└── CLAUDE.md                   This file
```

---

## Current Implementation Status

### Done
- ✅ **Phase 1: Memory + Importance Scoring** — `ScoredMemory` class, LLM-scored memories,
  retrieval by `recency × importance`
- ✅ Time system (6 AM – 4 PM, 1 real sec = 1 game min)
- ✅ Buildings: Home (10,4) and Shop (25,4) with interior objects
- ✅ Semantic navigation: `go_to "shop.computer"`, `go_to "home.bed"`
- ✅ Agent state machine: thinking → moving → arrived → thinking
- ✅ Modular prompt system (PROMPT_IDENTITY, PROMPT_GRID, PROMPT_ACTIONS, etc.)
- ✅ Session logging to JSON
- ✅ ServerLog debug pipeline (C# → state message → Python → monitor)

### In Progress / Next
- 🔲 **Monitor** — React web UI replacing Tkinter (Python WebSocket server needed first)
- 🔲 **Phase 4: Planning** — Daily plan → hourly schedule → task decomposition
  (highest priority, fixes ping-ponging and location blindness)
- 🔲 **Phase 2: Reflection** — Insight generation from accumulated memories
- 🔲 **Phase 3: Embeddings** — Semantic memory retrieval with sentence-transformers
- 🔲 **Phase 5: Multi-Agent** — Multiple agents, conversation, social dynamics

### Known Behavioral Issues (before Phase 4)
- Ping-ponging between Home and Shop
- Location blindness (doesn't know where it currently is)
- Time paradox (at computer, says "time to start work")
- Root cause: missing Phase 4 planning layer

---

## Rules

### C# Debug Output
**Never use `Console.WriteLine()` for debug output in C# server.**
Use `ServerLog.Log("message")` instead.
- Messages buffer in `ServerLog` (thread-safe queue)
- Drained into `debug_log` field of every `StateMessage`
- Python client emits `server_debug` hook → monitor displays in Server Log tab
- C# terminal shows only: world grid + connection status + time

### Commit Rules
- `project_research/` is in `.gitignore` — never commit it
- `agent/logs/` is in `.gitignore` — never commit session logs

---

## Run Commands

```bash
# 1. Start C# server (from repo root, or open in Visual Studio 2022)
cd "Open World Server" && dotnet run

# 2. Start Python agent (AI mode)
cd agent && python main.py --ai

# 3. Start Python agent (observe mode, no LLM)
cd agent && python main.py
```

---

## .claude Folder Guide

| Folder | Purpose | Who writes here |
|--------|---------|-----------------|
| `.claude/plans/` | Implementation plans created during planning sessions | Me (Claude) via EnterPlanMode |
| `.claude/docs/` | Reference docs: protocol specs, system notes, research summaries | Me or you |
| `.claude/rules/` | Standing rules that apply to every session (subagent usage, etc.) | You or me |
| `.claude/context/` | Future use | TBD |

When starting a new feature, I write the plan to `.claude/plans/[feature-name].md`.
When I learn something important about how the system works, I document it in `.claude/docs/`.

---

## Session Notes

### 2026-02-17
- Project migrated from `C:\Users\Owner\Desktop\AI\` to this folder
- New 3-component architecture decided: Server + Agent + React Monitor
- Tkinter GUI (`gui.py`) intentionally left behind — will be replaced by React monitor
- GitHub repo: https://github.com/Kadia64/Generative-Agents
- C# project "Open World Server" will eventually migrate to MonoGame (2D graphics)
- ServerLog debug pipeline implemented (C# debug → Python GUI via state message)
- **React monitor scaffold built** — Vite + React + Tailwind v4, all 6 tabs + decision log sidebar
  with mock data, dark mode. Ready to connect via WebSocket.
  See `.claude/docs/monitor-status.md` for next steps (WebSocket server, live data wiring).
