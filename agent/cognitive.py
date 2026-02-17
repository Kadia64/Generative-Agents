"""
Cognitive Loop - High-level goal-driven decision engine.

Replaces the flat "pick a direction every tick" AI loop with a
strategic decision loop where the LLM makes high-level goals
and the server handles the mechanics.
"""

import time
from typing import Optional, Dict, Any
from client import GameClient
from brain import AgentBrain
from memory import ScoredMemory
from hooks import hooks


class CognitiveLoop:
    """High-level decision engine. Every iteration is one strategic decision."""

    def __init__(self, client: GameClient, brain: AgentBrain, display_callback=None, max_thought_log=12):
        self.client = client
        self.brain = brain
        self.memory = ScoredMemory(llm=brain.llm, max_memories=50)
        self.running = False
        self.decision_count = 0
        self.last_scan_time = 0
        self.last_scan_data = None
        self.display_callback = display_callback
        self.thought_log = []
        self.max_thought_log = max_thought_log

    def run(self):
        """Main cognitive loop. Every iteration is one decision."""
        self.running = True
        self.decision_count = 0
        self.last_building = ""

        while self.running:
            try:
                # 1. PERCEIVE
                state = self.client.request_state()
                if not state:
                    self._log("SYSTEM", "Lost connection to server")
                    break

                agent_mode = state.get("agent_mode", "thinking")
                current_building = state.get("current_building") or ""

                # Log building transitions
                if current_building != self.last_building:
                    if current_building:
                        self._log("LOCATION", f"Entered {current_building.title()}")
                        self.memory.store(f"Entered {current_building.title()}")
                    elif self.last_building:
                        self._log("LOCATION", f"Left {self.last_building.title()}")
                        self.memory.store(f"Left {self.last_building.title()}")
                    self.last_building = current_building

                # Skip LLM call if agent is still moving
                if agent_mode == "moving":
                    if self.display_callback:
                        self.display_callback(state, self.thought_log, self.decision_count, self.memory)
                    time.sleep(0.2)
                    continue

                # Auto-scan when cooldown ready (20 seconds)
                if time.time() - self.last_scan_time >= 20:
                    scan_result = self.client.send_action("scan", {"filter": "all"})
                    if scan_result and scan_result.get("success"):
                        scan_data = scan_result.get("data", {})
                        self.last_scan_data = scan_data
                        self.last_scan_time = time.time()
                        scan_desc = self._describe_scan(scan_data)
                        self.memory.store(scan_desc)
                        self._log("SCAN", scan_desc)

                # Update display
                if self.display_callback:
                    self.display_callback(state, self.thought_log, self.decision_count, self.memory)

                # 2. REMEMBER
                memories = self.memory.retrieve(k=10)

                # 3. DECIDE
                goal = self.brain.decide_goal(state, self.last_scan_data, memories)

                if not goal:
                    self._log("ERROR", "LLM returned no valid goal")
                    self.memory.store("Failed to decide on a goal")
                    time.sleep(2)
                    continue

                self.decision_count += 1
                goal_name = goal.get("goal", "unknown")
                thought = goal.get("thought", "")

                # 4. EXECUTE
                if goal_name == "go_to":
                    self._execute_go_to(goal)
                elif goal_name == "pathfind":
                    self._execute_pathfind(goal)
                elif goal_name == "interact":
                    self._execute_interact(goal)
                elif goal_name == "scan":
                    self._execute_scan(goal)
                elif goal_name == "wait":
                    self._log("WAIT", thought)
                    self.memory.store(f"Decided to wait: {thought}")
                    time.sleep(1)
                else:
                    self._execute_move(goal)

                # 5. STORE the decision reasoning
                self.memory.store(f"Decision #{self.decision_count}: {thought}")

                # Update display after action
                new_state = self.client.request_state()
                if new_state and self.display_callback:
                    self.display_callback(new_state, self.thought_log, self.decision_count, self.memory)

                time.sleep(0.3)

            except KeyboardInterrupt:
                self.running = False
            except Exception as e:
                self._log("ERROR", str(e))
                import traceback
                traceback.print_exc()
                time.sleep(2)

    def _execute_go_to(self, goal: dict):
        """Execute a go_to goal — send request, wait for stop event."""
        params = goal.get("params", {})
        target = params.get("target", "")
        thought = goal.get("thought", "")

        self._log("GO_TO", f"-> {target}: {thought}")

        result = self.client.send_action("go_to", {"target": target})

        if not result or not result.get("success"):
            msg = result.get("message", "Unknown error") if result else "No response"
            self.memory.store(f"Go to {target} failed: {msg}")
            self._log("FAILED", msg)
            return

        data = result.get("data", {})
        path_length = data.get("path_length", "?")
        resolved = data.get("target", target)

        if path_length == 0:
            self.memory.store(f"Already at {resolved}")
            self._log("ARRIVED", f"Already at {resolved}")
            return

        self.memory.store(f"Navigating to {resolved}, {path_length} steps")

        # Block until we get a terminal pathfind_event
        event = self.client.receive_event(timeout=30.0)

        if event:
            event_type = event.get("event", "unknown")
            event_data = event.get("data", {})
            event_desc = self._describe_pathfind_event(event_type, event_data)
            self.memory.store(event_desc)
            self._log(event_type.upper(), event_desc)
        else:
            self.memory.store("Navigation timed out or no event received")
            self._log("TIMEOUT", "No pathfind event received")

    def _execute_pathfind(self, goal: dict):
        """Execute a pathfind goal — send request, wait for stop event."""
        params = goal.get("params", {})
        target_x = params.get("x", 0)
        target_y = params.get("y", 0)
        thought = goal.get("thought", "")

        self._log("PATHFIND", f"-> ({target_x}, {target_y}): {thought}")

        result = self.client.send_action("pathfind", {
            "target_x": str(target_x),
            "target_y": str(target_y)
        })

        if not result or not result.get("success"):
            msg = result.get("message", "Unknown error") if result else "No response"
            self.memory.store(f"Pathfind to ({target_x}, {target_y}) failed: {msg}")
            self._log("FAILED", msg)
            return

        path_length = result.get("data", {}).get("path_length", "?")

        # If already at target, no pathfinding started — don't wait for event
        if path_length == 0:
            self.memory.store(f"Already at ({target_x}, {target_y})")
            self._log("ARRIVED", f"Already at ({target_x}, {target_y})")
            return

        self.memory.store(f"Pathfinding to ({target_x}, {target_y}), {path_length} steps")

        # Block until we get a terminal pathfind_event
        event = self.client.receive_event(timeout=30.0)

        if event:
            event_type = event.get("event", "unknown")
            event_data = event.get("data", {})
            event_desc = self._describe_pathfind_event(event_type, event_data)
            self.memory.store(event_desc)
            self._log(event_type.upper(), event_desc)
        else:
            self.memory.store("Pathfinding timed out or no event received")
            self._log("TIMEOUT", "No pathfind event received")

    def _execute_interact(self, goal: dict):
        """Execute an interact goal."""
        thought = goal.get("thought", "")
        self._log("INTERACT", thought)

        result = self.client.send_action("interact", {})
        if result:
            msg = result.get("message", "")
            success = result.get("success", False)
            if success:
                self.memory.store(f"Interacted: {msg}")
            else:
                self.memory.store(f"Interact failed: {msg}")
            self._log("RESULT", msg)
        else:
            self.memory.store("Interact failed: no response")

    def _execute_scan(self, goal: dict):
        """Execute a scan goal."""
        thought = goal.get("thought", "")
        self._log("SCAN", thought)

        result = self.client.send_action("scan", {"filter": "all"})
        if result and result.get("success"):
            scan_data = result.get("data", {})
            self.last_scan_data = scan_data
            self.last_scan_time = time.time()
            scan_desc = self._describe_scan(scan_data)
            self.memory.store(scan_desc)
            self._log("SCAN", scan_desc)
        else:
            msg = result.get("message", "failed") if result else "no response"
            self.memory.store(f"Scan failed: {msg}")

    def _execute_move(self, goal: dict):
        """Execute a single move direction as fallback."""
        direction = goal.get("goal", "")
        thought = goal.get("thought", "")
        self._log("MOVE", f"{direction}: {thought}")

        result = self.client.send_action("move", {"direction": direction})
        if result and result.get("success"):
            self.memory.store(f"Moved {direction}")
        else:
            msg = result.get("message", "blocked") if result else "no response"
            self.memory.store(f"Move {direction} failed: {msg}")

    def _describe_scan(self, scan_data: dict) -> str:
        """Create a human-readable description of scan results."""
        objects = scan_data.get("objects", [])
        if not objects:
            return "Scanned area: nothing found nearby"

        stars = [o for o in objects if o.get("type") == "star"]
        doors_closed = [o for o in objects if o.get("type") == "door_closed"]
        doors_open = [o for o in objects if o.get("type") == "door_open"]

        parts = []
        if stars:
            locs = [f"({o['x']},{o['y']})" for o in stars]
            parts.append(f"{len(stars)} star(s) at {', '.join(locs)}")
        if doors_closed:
            locs = [f"({o['x']},{o['y']})" for o in doors_closed]
            parts.append(f"{len(doors_closed)} closed door(s) at {', '.join(locs)}")
        if doors_open:
            parts.append(f"{len(doors_open)} open door(s)")

        return f"Scanned area: found {', '.join(parts)}"

    def _describe_pathfind_event(self, event_type: str, data: dict) -> str:
        """Create a human-readable description of a pathfind event."""
        pos = data.get("position", {})
        pos_str = f"({pos.get('x', '?')}, {pos.get('y', '?')})"
        steps = data.get("steps_completed", 0)

        if event_type == "arrived":
            items = data.get("items_collected", [])
            score = data.get("score", 0)
            desc = f"Arrived at {pos_str} after {steps} steps"
            if items:
                desc += f", collected: {', '.join(items)}"
            if score:
                desc += f", score: {score}"
            return desc
        elif event_type == "stopped_door":
            door_pos = data.get("door_position", {})
            door_str = f"({door_pos.get('x', '?')}, {door_pos.get('y', '?')})"
            remaining = data.get("steps_remaining", 0)
            return f"Stopped at {pos_str}, closed door at {door_str}, {remaining} steps remaining to destination"
        elif event_type == "halted":
            reason = data.get("reason", "unknown")
            return f"Halted at {pos_str} after {steps} steps, reason: {reason}"
        else:
            return f"Pathfind event '{event_type}' at {pos_str}"

    def _log(self, action: str, text: str):
        """Add entry to thought log for display."""
        entry = {
            "decision": self.decision_count,
            "action": action,
            "thought": text,
            "time": time.time()
        }
        self.thought_log.append(entry)
        if len(self.thought_log) > self.max_thought_log:
            self.thought_log.pop(0)
        hooks.emit("decision", entry=entry)

    def stop(self):
        """Stop the cognitive loop."""
        self.running = False
