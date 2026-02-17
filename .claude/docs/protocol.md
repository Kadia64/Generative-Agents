# TCP Protocol: C# Server ↔ Python Agent

All messages are newline-delimited JSON over TCP port 5000.
Defined in `Open World Server/Protocol.cs`.

---

## Message Flow

```
Python Agent                    C# Server
    │                               │
    │──── ping ─────────────────────►│
    │◄─── pong ──────────────────────│
    │                               │
    │──── get_state ────────────────►│
    │◄─── state ─────────────────────│
    │                               │
    │──── action ───────────────────►│
    │◄─── result ────────────────────│
    │                               │
    │  (while pathfinding)          │
    │◄─── pathfind_event ────────────│  (server-pushed, no request)
    │◄─── pathfind_event ────────────│
    │◄─── pathfind_event ────────────│
```

---

## Messages: Python → Server

### ping
```json
{ "type": "ping" }
```

### get_state
```json
{ "type": "get_state" }
```

### action
```json
{
  "type": "action",
  "action": "go_to",
  "params": { "target": "shop.computer" }
}
```

**Available actions:** `move`, `wait`, `interact`, `scan`, `chain`, `pathfind`, `halt`, `go_to`

**go_to targets:** `"home"`, `"shop"`, `"home.bed"`, `"home.desk"`, `"shop.computer"`, `"shop.filing_cabinet"`

---

## Messages: Server → Python

### pong
```json
{ "type": "pong", "tick": 1042 }
```

### state
Full world state. Returned in response to `get_state`.
```json
{
  "type": "state",
  "tick": 1042,
  "agent": { "x": 13, "y": 7 },
  "view": {
    "grid": [
      ["#", "#", "#", "#", "#"],
      ["#", ".", ".", ".", "#"],
      ["#", ".", "@", ".", "#"],
      ["#", ".", ".", ".", "#"],
      ["#", "#", "#", "#", "#"]
    ]
  },
  "available_actions": ["move", "wait", "go_to", "interact", "scan", "halt"],
  "score": 0,
  "stars_collected": 0,
  "agent_mode": "thinking",
  "current_building": "home",
  "world_time": "06:00 AM",
  "world_day": 1,
  "time_period": "Morning",
  "debug_log": ["[08:30:12.045] [Server] Action: go_to"],
  "buildings": [
    {
      "id": "home",
      "name": "Home",
      "entrance": { "x": 10, "y": 9 },
      "objects": [
        { "name": "bed", "x": 11, "y": 5 },
        { "name": "desk", "x": 14, "y": 5 }
      ]
    },
    {
      "id": "shop",
      "name": "Shop",
      "entrance": { "x": 25, "y": 9 },
      "objects": [
        { "name": "computer", "x": 26, "y": 5 },
        { "name": "filing_cabinet", "x": 29, "y": 5 }
      ]
    }
  ]
}
```

**Grid symbols:**
| Symbol | Meaning |
|--------|---------|
| `@` | Agent position |
| `.` | Empty floor |
| `#` | Wall / out of bounds |
| `+` | Closed door |
| `-` | Open door |
| `*` | Item (collectible star) |
| `B` | Bed |
| `D` | Desk |
| `C` | Computer |
| `F` | Filing Cabinet |

**agent_mode values:** `"thinking"` \| `"moving"` \| `"arrived"`

**time_period values:** `"Morning"` \| `"Afternoon"` \| `"Evening"` \| `"Night"`

**debug_log:** Array of timestamped C# server log messages buffered since last state request.
Drained on every state send. Python emits `server_debug` hook with these messages.

### result
Response to an `action` request.
```json
{
  "type": "result",
  "success": true,
  "action": "go_to",
  "message": "Pathfinding started to shop.computer",
  "data": { "target_x": "26", "target_y": "5" }
}
```

### pathfind_event
Server-pushed (not in response to a request). Sent during A* pathfinding execution.
```json
{
  "type": "pathfind_event",
  "event": "arrived",
  "data": { "x": "26", "y": "5" }
}
```

**event values:**
| Value | Meaning |
|-------|---------|
| `"step"` | Agent moved one tile (non-terminal, Python keeps waiting) |
| `"arrived"` | Agent reached destination (terminal) |
| `"stopped_door"` | Agent stopped at a door (terminal, interact to open) |
| `"halted"` | Pathfinding cancelled by `halt` action (terminal) |

---

## Key Implementation Notes

- `agent_mode` transitions: `thinking` → (action sent) → `moving` → (arrived event) → `arrived` → (get_state) → `thinking`
- `debug_log` is always present in state responses (empty array `[]` if nothing to report)
- Python client fires `server_debug` hook when `debug_log` is non-empty (see `agent/client.py`)
- Buildings list is sent in every state response (not just on change)
