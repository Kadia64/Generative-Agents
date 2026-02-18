# Monitor: Current Status & Next Steps

## What's Built (2026-02-17)

The React monitor scaffold is complete with all 6 tabs running on mock data.

```
monitor/
├── src/
│   ├── App.jsx              # Layout: TopBar + Tabs(70%) + DecisionLog(30%) + StatusBar
│   ├── main.jsx             # Vite entry point
│   ├── index.css            # Tailwind v4 import + dark scrollbars + monospace font
│   ├── mockData.js          # All mock data (state, grid, memories, decisions, network, LLM, server log)
│   └── components/
│       ├── TopBar.jsx       # "Generative Agents" title + Start/Stop buttons
│       ├── StatusBar.jsx    # Connect button + connection/agent/model/decision status
│       ├── DecisionLog.jsx  # Right sidebar — color-coded action log
│       ├── WorldView.jsx    # Agent status + 5×5 colored grid + legend
│       ├── MemoryTab.jsx    # Memory list with importance scoring colors
│       ├── LLMDebugTab.jsx  # Prompt sent + raw response panels
│       ├── NetworkTab.jsx   # TCP message log (in/out with arrows)
│       ├── ServerLogTab.jsx # C# debug output with auto-coloring
│       └── ConfigTab.jsx    # Connection + agent settings form
├── vite.config.js           # Vite + React + Tailwind v4 plugin
└── package.json             # Dependencies: react, tailwindcss, @tailwindcss/vite
```

**Stack:** Vite + React + Tailwind CSS v4
**Dev server:** `cd monitor && npm run dev` → http://localhost:5173
**All tabs working with static mock data. Dark mode. Monospace throughout.**

---

## What Needs to Be Built Next

### 1. Python WebSocket Server (agent side)

The agent needs to run a WebSocket server alongside its cognitive loop so the
monitor can connect and receive live data.

**Where:** `agent/` — new file, likely `websocket_server.py` or added to `main.py`
**Library:** `websockets` or FastAPI with WebSocket support
**Port:** 8765 (planned)

**What it broadcasts** (maps directly to existing hooks):

| Hook Event | WebSocket Message | Monitor Tab |
|------------|------------------|-------------|
| `decision` | `{type: "decision", ...entry}` | DecisionLog |
| `llm_request` | `{type: "llm_request", system_prompt, user_message}` | LLM Debug |
| `llm_response` | `{type: "llm_response", raw_response, parsed_result}` | LLM Debug |
| `network_send` | `{type: "network", direction: "out", message}` | Network |
| `network_receive` | `{type: "network", direction: "in", message}` | Network |
| `server_debug` | `{type: "server_debug", messages: [...]}` | Server Log |
| (state update) | `{type: "state", ...full_state}` | World View |
| (memory snapshot) | `{type: "memory", memories: [...]}` | Memory |

**Key challenge:** The cognitive loop runs in a thread, WebSocket server uses asyncio.
Bridge with a queue or `asyncio.run_coroutine_threadsafe()`.

### 2. Monitor WebSocket Client (React side)

Replace mock data imports with a live WebSocket connection.

**Where:** `monitor/src/` — new hook like `useWebSocket.js`
**Approach:**
- Connect to `ws://localhost:8765` on mount
- Parse incoming messages by `type` field
- Update React state per message type
- Reconnect on disconnect

**Changes to each component:**
- Remove `import { mockXxx } from '../mockData'`
- Accept data as props from App.jsx (which holds the WebSocket state)
- Or use a React context/provider pattern

### 3. Control Commands (Monitor → Agent)

The monitor needs to send commands back to the agent:

| Action | WebSocket Message |
|--------|------------------|
| Start agent | `{type: "command", command: "start"}` |
| Stop agent | `{type: "command", command: "stop"}` |
| Connect to server | `{type: "command", command: "connect", host, port}` |
| Disconnect | `{type: "command", command: "disconnect"}` |
| Update config | `{type: "command", command: "config", settings: {...}}` |

Agent receives these and acts on them (start/stop cognitive loop, etc.)

### 4. Make TopBar/StatusBar Live

- Connect/Disconnect button actually sends command
- Start/Stop buttons send command
- Status indicators update from WebSocket state
- Config tab values sent as config command

---

## Implementation Order

1. **Python WebSocket server** — get it broadcasting hook events
2. **React useWebSocket hook** — connect and receive
3. **Wire World View + Decision Log** — most visual payoff first
4. **Wire remaining tabs** — Memory, LLM Debug, Network, Server Log
5. **Control commands** — Start/Stop/Connect buttons
6. **Config** — settings sent to agent

---

## How to Start Next Session

```bash
# Terminal 1: C# server
cd "Open World Server" && dotnet run

# Terminal 2: Python agent (will also run WebSocket server once built)
cd agent && python main.py --ai

# Terminal 3: React monitor
cd monitor && npm run dev
```

Then open http://localhost:5173 to see the monitor.

The mockData.js file stays as a reference for expected data shapes even after
the WebSocket is connected.
