"""
OpenWorld AI Agent - Main Entry Point

Connects to the OpenWorld game server and makes autonomous decisions
using a local LLM (Ollama). Uses a cognitive loop for high-level
goal-driven decision making.
"""

import time
import signal
import sys
import os
import argparse
from client import GameClient
from brain import AgentBrain
from cognitive import CognitiveLoop


class OpenWorldAgent:
    """Main agent class that connects to the game and runs the AI loop."""

    def __init__(self, host: str = "127.0.0.1", port: int = 5000, model: str = "llama3.2:latest"):
        self.host = host
        self.port = port
        self.client = GameClient()
        self.brain = AgentBrain(model=model)
        self.running = False
        self.cognitive_loop = None

    def connect(self) -> bool:
        """Connect to the game server."""
        print(f"[Agent] Connecting to {self.host}:{self.port}...")
        if self.client.connect(self.host, self.port):
            pong = self.client.ping()
            if pong:
                print(f"[Agent] Connected! Server tick: {pong.get('tick', 'unknown')}")
                return True
            else:
                print("[Agent] Connected but ping failed")
                return False
        return False

    def disconnect(self):
        """Disconnect from the game server."""
        self.client.disconnect()
        print("[Agent] Disconnected")

    def clear_screen(self):
        """Clear the console."""
        os.system('cls' if os.name == 'nt' else 'clear')

    def display_cognitive(self, state: dict, thought_log: list, decision_count: int, memory=None):
        """Display callback for the cognitive loop."""
        self.clear_screen()

        print("=" * 80)
        print("  OpenWorld AI Agent - COGNITIVE MODE")
        print("=" * 80)

        agent = state.get('agent', {})
        x = agent.get('x', 0)
        y = agent.get('y', 0)
        score = state.get('score', 0)
        stars = state.get('stars_collected', 0)
        tick = state.get('tick', 0)

        world_time = state.get('world_time', '--:--')
        world_day = state.get('world_day', 1)
        time_period = state.get('time_period', '')

        print(f"\n  Day {world_day} - {world_time} ({time_period})  |  Position: ({x}, {y})  |  Decisions: {decision_count}  |  Score: {score}  |  Stars: {stars}")

        if memory:
            print(f"  Memories: {memory.count()}")

        # Display 5x5 grid
        view = state.get('view', {})
        grid = view.get('grid', [])

        print("\n  Vision (5x5):        Legend: @ = you, . = empty, # = wall, * = star")
        print("  +" + "-" * 11 + "+")
        for row in grid:
            row_str = " ".join(cell for cell in row)
            print(f"  | {row_str} |")
        print("  +" + "-" * 11 + "+")

        # Thought log
        print("\n" + "=" * 80)
        print("  DECISION LOG (most recent at bottom)")
        print("-" * 80)

        for entry in thought_log:
            dec_num = entry.get('decision', 0)
            action = entry.get('action', '?')
            thought = entry.get('thought', '')

            prefix = f"  [{dec_num:3d}] {action:12s} | "
            max_width = 80 - len(prefix)

            if len(thought) <= max_width:
                print(f"{prefix}{thought}")
            else:
                words = thought.split()
                lines = []
                current_line = ""
                for word in words:
                    if len(current_line) + len(word) + 1 <= max_width:
                        current_line += (" " if current_line else "") + word
                    else:
                        if current_line:
                            lines.append(current_line)
                        current_line = word
                if current_line:
                    lines.append(current_line)

                if lines:
                    print(f"{prefix}{lines[0]}")
                    continuation = " " * len(prefix)
                    for line in lines[1:]:
                        print(f"{continuation}{line}")

        print("-" * 80)
        print("  Press Ctrl+C to stop")
        print("=" * 80)

    def run_observe_mode(self):
        """Run in observation mode - just display state."""
        self.running = True
        print("[Agent] Starting observe mode... (Ctrl+C to stop)")
        time.sleep(1)

        while self.running:
            try:
                state = self.client.request_state()
                if state:
                    self.display_cognitive(state, [], 0)
                else:
                    print("[Agent] Lost connection to server")
                    break
                time.sleep(0.5)
            except KeyboardInterrupt:
                print("\n[Agent] Stopping...")
                self.running = False
            except Exception as e:
                print(f"[Agent] Error: {e}")
                self.running = False

    def run_ai_mode(self):
        """Run in cognitive AI mode - goal-driven decision making."""
        self.running = True

        print("[Agent] Starting cognitive AI mode...")
        print("[Agent] Checking LLM availability...")

        if not self.brain.is_ready():
            print("[Agent] ERROR: LLM is not available!")
            print("[Agent] Make sure Ollama is running: ollama serve")
            print(f"[Agent] And model is pulled: ollama pull {self.brain.llm.model}")
            return

        print("[Agent] LLM is ready! Starting cognitive loop...")
        time.sleep(2)

        self.cognitive_loop = CognitiveLoop(
            client=self.client,
            brain=self.brain,
            display_callback=self.display_cognitive
        )

        self.cognitive_loop.run()

    def stop(self):
        """Stop the agent."""
        self.running = False
        if self.cognitive_loop:
            self.cognitive_loop.stop()


def main():
    """Entry point."""
    parser = argparse.ArgumentParser(description="OpenWorld AI Agent")
    parser.add_argument("--ai", action="store_true", help="Run in AI mode (cognitive loop)")
    parser.add_argument("--model", type=str, default="llama3.2:latest", help="Ollama model to use")
    parser.add_argument("--host", type=str, default="127.0.0.1", help="Game server host")
    parser.add_argument("--port", type=int, default=5000, help="Game server port")
    args = parser.parse_args()

    print("=" * 50)
    print("OpenWorld AI Agent")
    print("=" * 50)

    if args.ai:
        print(f"Mode: Cognitive AI (using {args.model})")
    else:
        print("Mode: Observe (run with --ai for AI control)")

    agent = OpenWorldAgent(host=args.host, port=args.port, model=args.model)

    def signal_handler(sig, frame):
        print("\n[Agent] Received interrupt signal")
        agent.stop()

    signal.signal(signal.SIGINT, signal_handler)

    if agent.connect():
        if args.ai:
            agent.run_ai_mode()
        else:
            agent.run_observe_mode()
        agent.disconnect()
    else:
        print("[Agent] Failed to connect to server")
        print("[Agent] Make sure the C# game is running first:")
        print("        cd OpenWorld && dotnet run")
        sys.exit(1)

    print("[Agent] Goodbye!")


if __name__ == "__main__":
    main()
