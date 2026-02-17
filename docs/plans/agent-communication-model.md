# Plan: Agent Communication & Execution Model

## Overview

This document defines how Python AI agents communicate with the C# game server, and how they execute actions efficiently despite slow LLM thinking times (5-10 seconds).

The core insight: **LLMs think in intentions, not individual steps.** We separate planning (slow, LLM) from execution (fast, code).

---

## Communication Model: Request-Response

The AI controls the pace. C# server responds to requests.

```
Python Agent                       C# Server
    |                                  |
    |--- get_state ------------------->|
    |<-- state (pos, 5x5 grid) --------|
    |                                  |
    | [AI plans...]                    |
    |                                  |
    |--- action (move right) --------->|
    |<-- result (success, new pos) ----|
    |                                  |
    | [execute more, or think again]   |
    ...
```

**Why this model:**
- Simple protocol
- AI can take as long as needed
- Manual control in C# works alongside AI
- Easy to debug and benchmark
- Supports multiple agents (each on own connection)

---

## Execution Model: Plan-Based

To avoid 5-10 second pauses between every single tile movement:

### The Problem
```
Think → move → Think → move → Think → move
[5s]   [0.1s]  [5s]   [0.1s]  [5s]   [0.1s]
= 15+ seconds for 3 tiles
```

### The Solution

**LLM outputs intentions/plans, Python executor handles rapid movement:**

```
┌─────────────────────────────────────────────────┐
│  LLM Decision Layer (slow, 5-10 sec)            │
│                                                 │
│  Input: Current state, 5x5 vision, goal         │
│  Output: Intention + action sequence            │
│                                                 │
│  Example: "Explore east. Move right until wall  │
│            or 5 tiles traveled."                │
│  Actions: ["right", "right", "right", "right",  │
│            "right"]                             │
│  Stop conditions: ["wall", "max_steps"]         │
└─────────────────────────────────────────────────┘
                      ↓
┌─────────────────────────────────────────────────┐
│  Executor Layer (fast, no LLM)                  │
│                                                 │
│  - Execute actions rapidly (no thinking)        │
│  - Check stop conditions after each action      │
│  - Stop early if: blocked, item found, etc.     │
│  - Report what happened back to LLM layer       │
└─────────────────────────────────────────────────┘
                      ↓
┌─────────────────────────────────────────────────┐
│  LLM Decision Layer (next thought)              │
│                                                 │
│  Input: "Executed 3 moves, then hit wall"       │
│  Output: New intention based on result          │
└─────────────────────────────────────────────────┘
```

**Result:** 5-10 second think time yields multiple rapid actions.

---

## LLM Response Format

When the LLM decides what to do, it outputs structured JSON:

```json
{
  "thought": "I see empty space to my right and a wall ahead. I should explore east.",
  "plan": {
    "actions": ["right", "right", "right", "right", "right"],
    "stop_if": ["blocked", "item_visible", "max_steps"],
    "max_steps": 5
  }
}
```

Or for simple reactions:

```json
{
  "thought": "There's an item right next to me. I should pick it up.",
  "plan": {
    "actions": ["pickup"],
    "stop_if": []
  }
}
```

---

## State Message (5x5 Vision)

What the AI receives from C# server:

```json
{
  "type": "state",
  "tick": 142,
  "agent": {
    "x": 25,
    "y": 8
  },
  "view": {
    "grid": [
      [".", ".", ".", ".", "."],
      [".", ".", ".", "#", "."],
      [".", ".", "@", ".", "."],
      [".", ".", ".", ".", "*"],
      [".", ".", ".", ".", "."]
    ]
  },
  "available_actions": ["move", "wait", "pickup"]
}
```

**Legend:**
- `.` = empty (walkable)
- `#` = wall (blocked)
- `@` = agent position (center)
- `*` = item
- `~` = water (blocked)
- `T` = tree (blocked)
- `D` = door (interactable)

---

## Implementation Phases

### Phase A: Basic Movement Loop (Current Focus)

**Goal:** Manual control in C#, Python displays state updates.

1. Python connects and polls `get_state()` every 0.5s
2. Python prints position and 5x5 grid to console
3. User moves character with WASD in C#
4. Python sees updated position in real-time

**No LLM yet** - just verify the data pipeline works.

### Phase B: Single-Action AI

**Goal:** LLM makes one decision at a time.

1. Python receives state
2. Sends state to Ollama with system prompt
3. LLM returns single action
4. Python executes, repeats

**Slow but functional** - baseline for comparison.

### Phase C: Plan-Based Execution

**Goal:** LLM outputs action sequences.

1. Python receives state
2. LLM returns intention + action list + stop conditions
3. Executor runs actions rapidly
4. Reports result, LLM thinks again

**Much faster traversal.**

### Phase D: Multi-Agent (Future)

**Goal:** Multiple agents, can communicate when nearby.

- Each agent on own TCP connection
- Agents see each other in vision grid
- New action: `speak` - sends message
- Agents within range receive messages in state
- LLM can decide to communicate or cooperate

---

## Benchmarks to Capture

| Metric | Target | Notes |
|--------|--------|-------|
| Network round-trip | <50ms | get_state → response |
| Action execution | <50ms | send action → result |
| LLM thinking (single) | 5-10s | Baseline |
| Actions per plan | 3-10 | Reduces think pauses |
| Effective movement speed | ~1 tile/sec | With plan-based execution |

---

## Open Decisions

- **Pathfinding:** Should executor have simple pathfinding, or just follow LLM's explicit action list?
- **Interrupts:** What events should interrupt a plan mid-execution?
- **Memory:** How much history does LLM see? (Recent actions, past observations)
- **Multi-agent protocol:** How do agents discover and message each other?

---

## Files Involved

**C# Server:**
- `Protocol.cs` - State/action messages (mostly done)
- `TcpServer.cs` - Connection handling (done)
- `Program.cs` - Message routing (done)

**Python Agent:**
- `client.py` - TCP communication (done)
- `main.py` - Agent loop (needs executor logic)
- `brain.py` - LLM integration (to create)
- `executor.py` - Plan execution (to create)

---

*Created: Session planning discussion*
*Status: Approved for implementation*
