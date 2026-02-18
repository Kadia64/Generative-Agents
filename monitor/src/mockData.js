// ── Agent State ──────────────────────────────────────────────────
export const mockState = {
  position: { x: 26, y: 5 },
  score: 0,
  stars: 2,
  tick: 1847,
  building: "shop",
  agent_mode: "thinking",
  world_time: "09:32 AM",
  time_period: "Morning",
  world_day: 1,
}

// ── 5×5 Vision Grid ─────────────────────────────────────────────
export const mockGrid = [
  ["#", "#", "#", "#", "#"],
  ["#", ".", "C", ".", "#"],
  ["#", ".", "@", ".", "#"],
  ["#", ".", ".", "F", "#"],
  ["#", "#", "+", "#", "#"],
]

// ── Memories ────────────────────────────────────────────────────
export const mockMemories = [
  { id: 1, importance: 9, description: "I work at the Shop from 6:00 AM to 4:00 PM", created: "06:00:00", accessed: "09:30:12", type: "plan" },
  { id: 2, importance: 8, description: "After 4:00 PM I should go Home and rest at my bed", created: "06:00:00", accessed: "09:30:12", type: "plan" },
  { id: 3, importance: 7, description: "Arrived at Shop and started working at computer", created: "06:47:33", accessed: "09:32:01", type: "observation" },
  { id: 4, importance: 6, description: "The door to the Shop was open when I arrived", created: "06:45:10", accessed: "06:45:10", type: "observation" },
  { id: 5, importance: 5, description: "Walked from Home to Shop along the main path", created: "06:15:22", accessed: "06:47:33", type: "observation" },
  { id: 6, importance: 4, description: "Morning routine complete, left Home at 6:10 AM", created: "06:10:05", accessed: "06:15:22", type: "observation" },
  { id: 7, importance: 3, description: "Moved east toward Shop entrance", created: "06:30:41", accessed: "06:30:41", type: "observation" },
  { id: 8, importance: 3, description: "Passed through an open door", created: "06:44:18", accessed: "06:44:18", type: "observation" },
  { id: 9, importance: 2, description: "Moved north one tile", created: "06:31:55", accessed: "06:31:55", type: "observation" },
  { id: 10, importance: 2, description: "Waited at computer while working", created: "08:15:00", accessed: "09:32:01", type: "observation" },
]

// ── Decision Log ────────────────────────────────────────────────
export const mockDecisions = [
  { num: 40, action: "SYSTEM", timestamp: "06:00:02", thought: "Agent started! Model: llama3.2:latest" },
  { num: 41, action: "PATHFIND", timestamp: "06:10:05", thought: "It's 6:10 AM — time to head to the Shop for work. Using go_to to navigate to shop.computer." },
  { num: 42, action: "ARRIVED", timestamp: "06:47:33", thought: "Reached the Shop. I'm at the computer now. Time to start working." },
  { num: 43, action: "WAIT", timestamp: "07:00:00", thought: "Working at the computer. It's still morning, I'll continue until lunch." },
  { num: 44, action: "WAIT", timestamp: "08:00:00", thought: "Continuing work at the computer. Everything is going smoothly." },
  { num: 45, action: "WAIT", timestamp: "08:30:00", thought: "Still working. The morning is productive." },
  { num: 46, action: "SCAN", timestamp: "09:00:15", thought: "Scanning surroundings to check what's nearby. I see walls and the filing cabinet." },
  { num: 47, action: "RESULT", timestamp: "09:00:18", thought: "Scan complete. Nothing unusual in my vicinity." },
  { num: 48, action: "WAIT", timestamp: "09:15:00", thought: "Back to work at the computer. Will keep working until the afternoon." },
  { num: 49, action: "WAIT", timestamp: "09:32:00", thought: "I am at the computer working. Will continue here until 4:00 PM." },
]

// ── Network Messages ────────────────────────────────────────────
export const mockNetworkMessages = [
  { direction: "out", timestamp: "09:31:58.012", message: { type: "get_state" } },
  { direction: "in", timestamp: "09:31:58.028", message: { type: "state", tick: 1845, agent: { x: 26, y: 5 }, agent_mode: "thinking", world_time: "09:31 AM", current_building: "shop" } },
  { direction: "out", timestamp: "09:31:58.892", message: { type: "action", action: "wait", params: {} } },
  { direction: "in", timestamp: "09:31:58.894", message: { type: "result", success: true, action: "wait", message: "Waited 1 tick" } },
  { direction: "out", timestamp: "09:32:00.105", message: { type: "get_state" } },
  { direction: "in", timestamp: "09:32:00.118", message: { type: "state", tick: 1847, agent: { x: 26, y: 5 }, agent_mode: "thinking", world_time: "09:32 AM", current_building: "shop", debug_log: ["[09:31:58.893] [Server] Action: wait"] } },
]

// ── Server Log ──────────────────────────────────────────────────
export const mockServerLog = [
  "[06:00:01.234] [TcpServer] Listening on 127.0.0.1:5000",
  "[06:00:01.250] [ActionRegistry] Registered action: move",
  "[06:00:01.251] [ActionRegistry] Registered action: wait",
  "[06:00:01.251] [ActionRegistry] Registered action: go_to",
  "[06:00:01.252] [ActionRegistry] Registered action: pathfind",
  "[06:00:01.252] [ActionRegistry] Registered action: halt",
  "[06:00:01.253] [ActionRegistry] Registered action: interact",
  "[06:00:01.253] [ActionRegistry] Registered action: scan",
  "[06:00:01.254] [ActionRegistry] Registered action: chain",
  "[06:00:02.100] [Server] Ping received, pong sent",
  "[06:10:05.441] [Server] Action: go_to",
  "[06:10:05.445] [Server] Pathfind: step",
  "[06:47:33.102] [Server] Pathfind: arrived",
  "[07:00:00.200] [Server] Action: wait",
  "[08:00:00.300] [Server] Action: wait",
  "[09:00:15.100] [Server] Action: scan",
  "[09:31:58.893] [Server] Action: wait",
]

// ── LLM Debug ───────────────────────────────────────────────────
export const mockLLMPrompt = {
  system: `You are an AI agent living in a small 2D world.

IDENTITY:
You are a worker who lives at Home and works at the Shop.

CURRENT STATE:
- Position: (26, 5)
- Location: Inside Shop (at computer)
- Time: 09:32 AM (Morning) — Day 1
- Mode: thinking

VISION (5x5 grid around you):
# # # # #
# . C . #
# . @ . #
# . . F #
# # + # #

Legend: @=You  #=Wall  .=Floor  C=Computer  F=Filing Cabinet  +=Door(closed)

AVAILABLE ACTIONS:
- go_to <target>: Navigate to a location (home, shop, home.bed, shop.computer)
- wait: Stay in place for one tick
- interact: Toggle a nearby door
- scan: Look around (5x5 vision)
- halt: Stop current movement

MEMORIES (top 10 by importance):
[9/10] I work at the Shop from 6:00 AM to 4:00 PM
[8/10] After 4:00 PM I should go Home and rest at my bed
[7/10] Arrived at Shop and started working at computer
[5/10] Walked from Home to Shop along the main path

YOUR TASK:
You live at Home. You work at the Shop.
From 6:00 to 16:00, go to the Shop and work at the computer.
After 16:00, go Home and rest at your bed.`,

  user: `It is 09:32 AM. You are at Shop (computer). Agent mode: thinking.

Decide your next action. Respond in this JSON format:
{"action": "<action_name>", "params": {...}, "thought": "<your reasoning>"}`,
}

export const mockLLMResponse = {
  raw: `{"action": "wait", "params": {}, "thought": "I am at the computer working. It's 9:32 AM, well within my work hours of 6:00 AM to 4:00 PM. I'll continue working here. No need to move anywhere."}`,
  parsed: {
    action: "wait",
    params: {},
    thought: "I am at the computer working. It's 9:32 AM, well within my work hours of 6:00 AM to 4:00 PM. I'll continue working here. No need to move anywhere.",
  },
}
