# AI Decision Making Roadmap

## Overview

A phased approach to getting the AI agent from basic interaction to intelligent autonomous behavior. Each phase tests one capability before building the next.

---

## Phase 1: Basic Interaction & Points

**Goal:** Prove the AI can use non-movement actions and track results.

- Give the AI the ability to open/close doors (interact action)
- Implement a point/reward system for star collection
- Objective: collect as many stars as possible
- Update the brain prompt with new legend (wood walls, doors, stars)

## Phase 2: Known-Coordinate Navigation

**Goal:** Test if the AI can navigate to a specific location through obstacles.

- Provide the AI with exact XY coordinates of each star
- Also provide its own position so it can reason about relative direction
- Challenge: navigate around walls, through doors, to reach stars
- This bypasses the need for the EMP scan - same data, less infrastructure
- If it can't pathfind to a known location, there's no point building fancier perception

## Phase 3: Chained Moves

**Goal:** Move from single-step LLM calls to multi-step planned movement.

- Instead of one LLM call per move, the AI plans a path and executes multiple steps
- Reduces Ollama calls and improves speed significantly
- Enables actual pathfinding behavior rather than reactive stumbling
- Brain produces a sequence of moves (e.g., "right,right,down,down,interact,down") executed in order

## Phase 4: EMP Scan (Extended Vision)

**Goal:** Give the AI intermittent wide-area perception.

- AI can trigger an "EMP scan" action on a cooldown
- Server responds with a 30x30 grid area around the agent
- Includes positional data of objects (doors, stars, walls)
- Forces the agent to plan ahead and remember what it saw
- Combines with chained moves: scan area, plan path, execute chain

## Phase 5: Routines & Instructions

**Goal:** Move beyond simple objectives to structured behavior.

- AI follows routines (patrol routes, search patterns)
- Can receive and follow instructions
- Memory systems to remember explored areas
- Decision-making about priorities (which star to go for, when to scan)

---

## Key Design Decisions

- **Test incrementally** - each phase proves a capability before building the next
- **Known coordinates before perception** - isolate navigation logic from vision systems
- **Chained moves before EMP** - the AI needs to be able to execute plans before we give it planning data
- **Points as feedback** - gives a measurable signal for whether the AI is actually succeeding

## Current Legend

| Symbol | Meaning |
|--------|---------|
| `@` | Agent |
| `≡` | Wood wall (blocked) |
| `#` | Stone wall (blocked) |
| `*` | Star (collectible) |
| `║` | Door closed (blocked) |
| `[` | Door open (passable) |

---

Last updated: 2025-02-07
