"""
Agent Brain - Decision making using LLM.

Takes game state, decides on an action using Ollama.
Includes short-term memory to avoid getting stuck.
"""

import json
import re
from typing import Optional, Dict, Any, List
from llm import OllamaClient
from hooks import hooks


SYSTEM_PROMPT = """You are an AI agent exploring a 2D grid world. Your GOAL is to find and collect stars (*) to earn points.

TO COLLECT A STAR: You MUST move ONTO the star's exact tile. Move to its exact (X, Y) position. Walking next to it does NOT collect it — you must step on it.

COORDINATE SYSTEM:
  Your position is (X, Y). X increases going RIGHT, Y increases going DOWN.
  - "right" = X increases (e.g., from X=10 to X=15, move right 5 times)
  - "left"  = X decreases
  - "down"  = Y increases (e.g., from Y=10 to Y=15, move down 5 times)
  - "up"    = Y decreases

  To reach a target at (20, 8) from position (10, 12):
    X: 20-10 = +10, so move RIGHT 10 times
    Y: 8-12 = -4, so move UP 4 times
    Chain: "right,right,right,right,right,right,right,right,right,right,up,up,up,up"

GRID LEGEND:
  @ = You (always in center of 5x5 view)
  . = Empty space (walkable)
  # = Stone wall (blocked)
  ≡ = Wood wall (blocked)
  * = Star/Item (walk here to collect)
  ║ = Closed door (blocked — use interact when adjacent)
  [ = Open door (walkable)

AVAILABLE ACTIONS:
  up, down, left, right - Move one tile
  interact - Open/close an adjacent door
  scan - Scan 40x40 area for objects (20 second cooldown)

CHAINED MOVES:
  Use the "moves" field to execute multiple steps in one turn.
  Doors along the path are auto-opened. Stars are auto-collected.
  The chain stops if it hits a wall.

  IMPORTANT: When you have scan results showing an object's position, calculate the path:
    dx = target_x - your_x (positive = right, negative = left)
    dy = target_y - your_y (positive = down, negative = up)
  Then chain the moves accordingly.

STRATEGY:
- When scan results are available, pick the nearest star and chain-move toward it.
- If you see a closed door in your 5x5 view, use interact to open it.
- Avoid repeating the same moves. If stuck, try a completely different direction.
- Use chained moves for long distances. Use single moves only when near obstacles.

RESPONSE FORMAT (JSON only):

Single action: {"thought": "reasoning", "action": "interact"}
Chained moves: {"thought": "reasoning", "moves": "right,right,right,down,down"}"""

# --- System Prompt Sections ---
# Edit individual sections without touching the rest.
# To change the agent's task, just edit PROMPT_TASK.

PROMPT_IDENTITY = """You are an autonomous AI agent living in a 2D world with buildings and objects.
You make STRATEGIC decisions about where to go and what to do. The server handles all movement automatically."""

PROMPT_GRID = """GRID LEGEND:
  @ = You    . = Empty    # = Stone wall    ≡ = Wood wall
  ║ = Closed door    [ = Open door
  B = Bed    D = Desk    C = Computer    F = Filing Cabinet"""

PROMPT_ACTIONS = """AVAILABLE GOALS:
  go_to <target>  — Navigate to a building or object. The server handles pathfinding.
                    Targets: "shop", "home", "shop.computer", "home.bed", etc.
                    Stops at closed doors along the way.
  interact        — Open/close an adjacent door. Use when stopped at a door.
  wait            — Do nothing for a moment."""

PROMPT_STRATEGY = """STRATEGY:
1. Use go_to with building or object names — don't calculate coordinates yourself.
2. If stopped at a door, use interact to open it, then go_to your destination again.
3. Think about what you want to accomplish, then go to the right place."""

PROMPT_TASK = """YOUR TASK:
You live at Home. You work at the Shop.
From 6:00 AM to 4:00 PM, go to the Shop and work at the computer.
After 4:00 PM, go Home and rest at your bed.
Use the current time to decide what you should be doing."""

PROMPT_FORMAT = """RESPONSE FORMAT (JSON only):
{"thought": "your reasoning", "goal": "go_to", "params": {"target": "shop.computer"}}
{"thought": "your reasoning", "goal": "go_to", "params": {"target": "home"}}
{"thought": "your reasoning", "goal": "interact"}
{"thought": "your reasoning", "goal": "wait"}"""

def build_system_prompt():
    """Assemble the system prompt from sections."""
    return "\n\n".join([
        PROMPT_IDENTITY,
        PROMPT_GRID,
        PROMPT_ACTIONS,
        PROMPT_STRATEGY,
        PROMPT_TASK,
        PROMPT_FORMAT,
    ])

GOAL_SYSTEM_PROMPT = build_system_prompt()


class AgentBrain:
    """Makes decisions based on game state using an LLM."""

    def __init__(self, model: str = "llama3.2:latest"):
        self.llm = OllamaClient(model=model)
        self.last_thought = ""
        self.last_action = ""

        # Memory
        self.move_history: List[str] = []  # Last N moves
        self.position_history: List[tuple] = []  # Last N positions
        self.stuck_count = 0
        self.max_history = 10

        # Scan results
        self.scan_results = None
        self.scan_cooldown = 0

    def store_scan_results(self, data: Dict[str, Any]):
        """Store scan results for use in next decision."""
        self.scan_results = data
        self.scan_cooldown = 20

    def format_state(self, state: Dict[str, Any]) -> str:
        """Format game state into a message for the LLM."""
        agent = state.get("agent", {})
        x = agent.get("x", 0)
        y = agent.get("y", 0)
        score = state.get("score", 0)
        stars_collected = state.get("stars_collected", 0)

        view = state.get("view", {})
        grid = view.get("grid", [])

        # Build grid display
        grid_str = "Current view (5x5 grid, you are @):\n"
        for row in grid:
            grid_str += "  " + " ".join(cell for cell in row) + "\n"

        # Analyze surroundings
        analysis = self._analyze_surroundings(grid)

        # Check for items in view
        items_info = self._find_items_in_view(grid)

        # Build move history string
        history_str = ""
        if self.move_history:
            recent = self.move_history[-5:]  # Last 5 moves
            history_str = f"\nYour last {len(recent)} moves: {' -> '.join(recent)}"

            # Detect patterns
            if len(recent) >= 4:
                # Check for back-and-forth pattern
                if self._is_oscillating(recent):
                    history_str += "\n!! WARNING: You are going back and forth! Try a DIFFERENT direction!"

        # Check if stuck
        stuck_warning = ""
        if self.stuck_count >= 2:
            stuck_warning = f"\n!! WARNING: You've been stuck for {self.stuck_count} turns! The direction you're trying is BLOCKED. Try something else!"

        # Scan results section
        scan_str = ""
        if self.scan_results:
            objects = self.scan_results.get("objects", [])
            if objects:
                scan_str = "\n\nSCAN RESULTS (40x40 area):"
                for obj in objects:
                    obj_x = obj.get("x", 0)
                    obj_y = obj.get("y", 0)
                    obj_type = obj.get("type", "unknown")
                    distance = abs(obj_x - x) + abs(obj_y - y)
                    display_type = obj_type.replace("_", " ").title()

                    # Calculate direction hint
                    dx = obj_x - x
                    dy = obj_y - y
                    h_dir = f"right {dx}" if dx > 0 else f"left {abs(dx)}" if dx < 0 else ""
                    v_dir = f"down {dy}" if dy > 0 else f"up {abs(dy)}" if dy < 0 else ""
                    dir_hint = ", ".join(filter(None, [h_dir, v_dir]))

                    scan_str += f"\n- {display_type} at ({obj_x}, {obj_y}) [distance: {distance}] → move {dir_hint}"
            else:
                scan_str = "\n\nSCAN RESULTS: No objects found in range."

        message = f"""Position: ({x}, {y}) | Score: {score} | Stars collected: {stars_collected}

{grid_str}
Surroundings:
{analysis}
{items_info}{history_str}{stuck_warning}{scan_str}

Remember: to collect a star, move ONTO its exact position. Respond with JSON only."""

        return message

    def _analyze_surroundings(self, grid: list) -> str:
        """Analyze what's in each direction from center."""
        if len(grid) < 5 or len(grid[0]) < 5:
            return "  Unable to analyze grid"

        center_y, center_x = 2, 2

        directions = {
            "up": grid[center_y - 1][center_x] if center_y > 0 else "#",
            "down": grid[center_y + 1][center_x] if center_y < 4 else "#",
            "left": grid[center_y][center_x - 1] if center_x > 0 else "#",
            "right": grid[center_y][center_x + 1] if center_x < 4 else "#",
        }

        analysis = []
        for direction, tile in directions.items():
            if tile == ".":
                analysis.append(f"  {direction}: empty (can move)")
            elif tile == "#":
                analysis.append(f"  {direction}: WALL (blocked!)")
            elif tile == "\u2551":
                analysis.append(f"  {direction}: CLOSED DOOR (use interact!)")
            elif tile == "[":
                analysis.append(f"  {direction}: open door (can walk through)")
            elif tile == "*":
                analysis.append(f"  {direction}: ITEM! (move here to collect)")
            else:
                analysis.append(f"  {direction}: {tile}")

        return "\n".join(analysis)

    def _find_items_in_view(self, grid: list) -> str:
        """Find any items or doors visible in the grid."""
        items = []
        doors = []
        center_y, center_x = 2, 2

        for y, row in enumerate(grid):
            for x, cell in enumerate(row):
                # Calculate relative direction
                dy = y - center_y
                dx = x - center_x

                direction_parts = []
                if dy < 0: direction_parts.append("up")
                elif dy > 0: direction_parts.append("down")
                if dx < 0: direction_parts.append("left")
                elif dx > 0: direction_parts.append("right")

                label = "-".join(direction_parts) if direction_parts else "here!"

                if cell == "*":
                    items.append(label)
                elif cell == "\u2551":
                    doors.append(f"CLOSED {label}")
                elif cell == "[":
                    doors.append(f"open {label}")

        result = ""
        if items:
            result += f"\n** ITEMS VISIBLE: {', '.join(items)} **"
        if doors:
            result += f"\n** DOORS VISIBLE: {', '.join(doors)} **"
        return result

    def _is_oscillating(self, moves: List[str]) -> bool:
        """Detect if agent is going back and forth."""
        if len(moves) < 4:
            return False

        opposites = {
            "up": "down", "down": "up",
            "left": "right", "right": "left"
        }

        # Check for patterns like: right, left, right, left
        oscillating = True
        for i in range(len(moves) - 1):
            if moves[i] != opposites.get(moves[i + 1], ""):
                if i > 0:  # Allow first pair to not match
                    oscillating = False
                    break

        return oscillating

    def decide(self, state: Dict[str, Any]) -> Optional[Dict[str, str]]:
        """
        Decide on an action based on the current state.

        Returns a dict with either:
          {"action": "up"} for single actions
          {"moves": "right,right,down"} for chained moves
          {"action": "scan"} for scan
          None if no valid action
        """
        # Track position
        agent = state.get("agent", {})
        current_pos = (agent.get("x", 0), agent.get("y", 0))

        # Check if stuck (position didn't change)
        if self.position_history and self.position_history[-1] == current_pos:
            self.stuck_count += 1
        else:
            self.stuck_count = 0

        self.position_history.append(current_pos)
        if len(self.position_history) > self.max_history:
            self.position_history.pop(0)

        user_message = self.format_state(state)

        response = self.llm.chat(SYSTEM_PROMPT, user_message)

        if not response:
            return None

        # Parse the response
        result = self._parse_response(response)

        if result:
            # Track move
            action_name = result.get("action") or result.get("moves", "chain")
            self.move_history.append(action_name)
            if len(self.move_history) > self.max_history:
                self.move_history.pop(0)

            # Scan cooldown is time-based, no decrement needed

        return result

    def _parse_response(self, response: str) -> Optional[Dict[str, str]]:
        """Parse LLM response to extract action or moves chain.

        Returns:
            {"action": "up"} for single actions
            {"moves": "right,right,down"} for chained moves
            None if parsing fails
        """
        valid_actions = ["up", "down", "left", "right", "interact", "scan"]
        valid_directions = ["up", "down", "left", "right", "north", "south", "east", "west"]

        # Try to parse as JSON
        try:
            json_match = re.search(r'\{[^}]+\}', response)
            if json_match:
                data = json.loads(json_match.group())
                self.last_thought = data.get("thought", "")

                # Check for chained moves first
                moves = data.get("moves", "").strip()
                if moves:
                    # Validate that moves string contains valid directions
                    move_list = [m.strip().lower() for m in moves.split(",")]
                    if all(m in valid_directions for m in move_list):
                        self.last_action = f"chain({len(move_list)})"
                        return {"moves": moves}
                    else:
                        self.last_thought = f"Invalid moves in chain: {moves}"

                # Check for single action
                action = data.get("action", "").lower().strip()
                if action in valid_actions:
                    self.last_action = action
                    return {"action": action}
                else:
                    self.last_thought = f"Invalid action: {action}"
        except json.JSONDecodeError:
            pass

        # Fallback: look for action keywords in response
        response_lower = response.lower()
        for action in valid_actions:
            if action in response_lower:
                self.last_thought = response[:100] + "..." if len(response) > 100 else response
                self.last_action = action
                return {"action": action}

        self.last_thought = f"Could not parse: {response[:50]}..."
        return None

    def plan_path(self, from_x: int, from_y: int, to_x: int, to_y: int) -> str:
        """Generate a Manhattan path from one position to another.

        Moves horizontally first, then vertically.
        Returns a comma-separated direction string for use with the chain action.

        Example: plan_path(10, 15, 14, 12) -> "right,right,right,right,up,up,up"
        """
        directions = []

        dx = to_x - from_x
        dy = to_y - from_y

        # Horizontal moves first
        if dx > 0:
            directions.extend(["right"] * dx)
        elif dx < 0:
            directions.extend(["left"] * abs(dx))

        # Then vertical moves
        if dy > 0:
            directions.extend(["down"] * dy)
        elif dy < 0:
            directions.extend(["up"] * abs(dy))

        return ",".join(directions)

    def is_ready(self) -> bool:
        """Check if LLM is available."""
        return self.llm.is_available()

    def get_stats(self) -> Dict[str, Any]:
        """Get brain statistics."""
        return {
            "moves": len(self.move_history),
            "recent_moves": self.move_history[-5:] if self.move_history else [],
            "stuck_count": self.stuck_count,
            "last_thought": self.last_thought
        }

    def decide_goal(self, state: Dict[str, Any], scan_data: Optional[Dict[str, Any]], memories: List[str]) -> Optional[Dict[str, Any]]:
        """
        Decide on a high-level goal based on state, scan results, and memories.
        Used by the cognitive loop.
        """
        user_message = self._format_goal_state(state, scan_data, memories)
        hooks.emit("llm_request", system_prompt=GOAL_SYSTEM_PROMPT, user_message=user_message)
        response = self.llm.chat(GOAL_SYSTEM_PROMPT, user_message)
        if not response:
            return None
        result = self._parse_goal_response(response)
        hooks.emit("llm_response", raw_response=response, parsed_result=result)
        return result

    def _format_buildings(self, buildings_data: list) -> str:
        """Format building info for the prompt."""
        if not buildings_data:
            return "  No known buildings."

        lines = []
        for b in buildings_data:
            name = b.get("name", "?")
            bid = b.get("id", "?")
            entrance = b.get("entrance", {})
            lines.append(f"  {name} (id: {bid}, entrance at ({entrance.get('x', '?')}, {entrance.get('y', '?')})):")
            for obj in b.get("objects", []):
                lines.append(f"    - {obj['name']} at ({obj['x']}, {obj['y']})  [go_to \"{bid}.{obj['name']}\"]")
        return "\n".join(lines)

    def _format_goal_state(self, state: Dict[str, Any], scan_data: Optional[Dict[str, Any]], memories: List[str]) -> str:
        """Format state + scan + memories into a goal-oriented prompt."""
        agent = state.get("agent", {})
        x = agent.get("x", 0)
        y = agent.get("y", 0)
        score = state.get("score", 0)
        stars_collected = state.get("stars_collected", 0)
        current_building = state.get("current_building", None)
        buildings = state.get("buildings", [])
        world_time = state.get("world_time", "--:--")
        world_day = state.get("world_day", 1)
        time_period = state.get("time_period", "")

        view = state.get("view", {})
        grid = view.get("grid", [])
        grid_str = "Current view (5x5, you are @):\n"
        for row in grid:
            grid_str += "  " + " ".join(cell for cell in row) + "\n"

        analysis = self._analyze_surroundings(grid)
        items_info = self._find_items_in_view(grid)

        # Location context
        location_str = f"  Location: {'Inside ' + current_building.title() if current_building else 'Outside'}"

        # Buildings section
        buildings_str = f"\nKNOWN LOCATIONS:\n{self._format_buildings(buildings)}"

        scan_str = ""
        if scan_data:
            objects = scan_data.get("objects", [])
            if objects:
                scan_str = "\nSCAN RESULTS:"
                for obj in objects:
                    obj_x = obj.get("x", 0)
                    obj_y = obj.get("y", 0)
                    obj_type = obj.get("type", "unknown")
                    distance = abs(obj_x - x) + abs(obj_y - y)
                    scan_str += f"\n  - {obj_type} at ({obj_x}, {obj_y}) [distance: {distance}]"
            else:
                scan_str = "\nSCAN RESULTS: No objects found in range."

        mem_str = ""
        if memories:
            mem_str = "\nRECENT MEMORIES:"
            for mem in memories:
                mem_str += f"\n  - {mem}"

        message = f"""CURRENT STATE:
  Time: {world_time} (Day {world_day}, {time_period})
  Position: ({x}, {y}) | Score: {score} | Stars collected: {stars_collected}
{location_str}
{buildings_str}

{grid_str}
Surroundings:
{analysis}
{items_info}{scan_str}{mem_str}

Decide your next goal. Respond with JSON only."""
        return message

    def _parse_goal_response(self, response: str) -> Optional[Dict[str, Any]]:
        """Parse LLM response to extract a goal."""
        valid_goals = ["go_to", "pathfind", "interact", "scan", "wait"]

        try:
            data = self._extract_json(response)
            if data:
                self.last_thought = data.get("thought", "")
                goal = data.get("goal", "").lower().strip()

                if goal == "go_to":
                    params = data.get("params", {})
                    target = params.get("target") if params else None
                    # Fallback: target at top level
                    if not target:
                        target = data.get("target")
                    if not target:
                        self.last_thought = f"Missing target for go_to in: {data}"
                        return None

                    target = str(target).strip()
                    self.last_action = f"go_to({target})"
                    return {"goal": "go_to", "params": {"target": target}, "thought": self.last_thought}

                elif goal == "pathfind":
                    # Legacy support: convert pathfind to go_to with coordinates
                    params = data.get("params", {})
                    px_raw = params.get("x") if params else data.get("x")
                    py_raw = params.get("y") if params else data.get("y")
                    try:
                        px = int(px_raw) if px_raw is not None else None
                        py = int(py_raw) if py_raw is not None else None
                    except (ValueError, TypeError):
                        self.last_thought = f"Invalid pathfind coords: x={px_raw}, y={py_raw}"
                        return None
                    if px is None or py is None:
                        self.last_thought = f"Missing pathfind coordinates in: {data}"
                        return None
                    self.last_action = f"go_to({px},{py})"
                    return {"goal": "go_to", "params": {"target": f"{px},{py}"}, "thought": self.last_thought}

                elif goal in valid_goals:
                    self.last_action = goal
                    return {"goal": goal, "thought": self.last_thought}
                else:
                    self.last_thought = f"Unknown goal: {goal}"
        except (json.JSONDecodeError, Exception):
            pass

        # Fallback: look for keywords
        response_lower = response.lower()
        for goal in ["interact", "scan", "wait"]:
            if goal in response_lower:
                self.last_thought = response[:100]
                self.last_action = goal
                return {"goal": goal, "thought": self.last_thought}

        self.last_thought = f"Could not parse: {response[:50]}..."
        return None

    def _extract_json(self, text: str) -> Optional[Dict[str, Any]]:
        """Extract the outermost JSON object from text, handling nested braces."""
        start = text.find('{')
        if start == -1:
            return None

        depth = 0
        for i in range(start, len(text)):
            if text[i] == '{':
                depth += 1
            elif text[i] == '}':
                depth -= 1
                if depth == 0:
                    try:
                        return json.loads(text[start:i+1])
                    except json.JSONDecodeError:
                        return None
        return None


# Simple test
if __name__ == "__main__":
    brain = AgentBrain()

    print("Checking if LLM is ready...")
    if brain.is_ready():
        print("LLM is ready!")

        test_state = {
            "agent": {"x": 5, "y": 5},
            "view": {
                "grid": [
                    [".", ".", ".", ".", "."],
                    [".", ".", ".", "#", "."],
                    [".", ".", "@", ".", "."],
                    [".", ".", ".", ".", "*"],
                    [".", ".", ".", ".", "."]
                ]
            }
        }

        print("\nTest state:")
        print(brain.format_state(test_state))

        print("\nGetting decision...")
        action = brain.decide(test_state)
        print(f"\nFinal action: {action}")
    else:
        print("LLM is not available!")
