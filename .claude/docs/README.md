# Docs

Reference documentation for Claude to understand how this system works.
Written during sessions when something important about the system is discovered or designed.

## Convention

- Named by topic: `protocol.md`, `memory-system.md`, `websocket-api.md`
- Kept up to date as the system evolves
- Written to be quickly scannable — use tables, code blocks, examples

## What goes here

- **Protocol specs** — exact JSON message formats between components
- **System architecture notes** — how a complex subsystem works internally
- **Research summaries** — key takeaways from `project_research/` worth remembering
- **API/schema docs** — any standardized data format used across components
- **Behavioral notes** — observed agent behaviors, what causes them, how to fix

## What does NOT go here

- Implementation plans → use `.claude/plans/`
- Phase design documents → those live in `docs/plans/`
- One-off session context → that goes in CLAUDE.md session notes or MEMORY.md

## Current Docs

| File | Contents |
|------|----------|
| `system-overview.md` | Full 3-component architecture, data flows, cognitive pipeline, planned monitor |
| `protocol.md` | Full C# ↔ Python TCP message format |
| `monitor-status.md` | React monitor scaffold status, WebSocket plan, implementation order |
