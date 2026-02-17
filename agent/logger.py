"""
Decision Logger - Records agent sessions to JSON files.

Creates logs/run_YYYYMMDD_HHMMSS.json with full session data:
- All decisions and thoughts
- Memory state at each decision
- World state snapshots
- LLM interactions
"""

import json
import os
from datetime import datetime
from typing import Dict, Any, List, Optional


class SessionLogger:
    """Logs agent session data to JSON file."""

    def __init__(self, log_dir: str = "logs"):
        self.log_dir = log_dir
        self.log_file = None
        self.session_data = {
            "session_start": None,
            "session_end": None,
            "decisions": [],
            "states": [],
            "config": {},
            "summary": {
                "total_decisions": 0,
                "total_states": 0,
                "errors": 0,
            }
        }
        self._ensure_log_dir()
        self._create_log_file()

    def _ensure_log_dir(self):
        """Create logs directory if it doesn't exist."""
        if not os.path.exists(self.log_dir):
            os.makedirs(self.log_dir)

    def _create_log_file(self):
        """Create a new log file with timestamp."""
        timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
        self.log_file = os.path.join(self.log_dir, f"run_{timestamp}.json")
        self.session_data["session_start"] = datetime.now().isoformat()

    def log_config(self, config: Dict[str, Any]):
        """Log session configuration."""
        self.session_data["config"] = config

    def log_decision(self, decision_num: int, action: str, thought: str, timestamp: float, **kwargs):
        """Log a decision entry."""
        entry = {
            "decision": decision_num,
            "action": action,
            "thought": thought,
            "timestamp": timestamp,
            "iso_time": datetime.fromtimestamp(timestamp).isoformat(),
            **kwargs
        }
        self.session_data["decisions"].append(entry)
        self.session_data["summary"]["total_decisions"] = decision_num

        if action == "ERROR":
            self.session_data["summary"]["errors"] += 1

    def log_state(self, state: Dict[str, Any], memory_snapshot: Optional[List[Dict]] = None):
        """Log world state and memory snapshot."""
        state_entry = {
            "timestamp": datetime.now().isoformat(),
            "agent": state.get("agent", {}),
            "score": state.get("score", 0),
            "stars_collected": state.get("stars_collected", 0),
            "world_time": state.get("world_time", ""),
            "world_day": state.get("world_day", 1),
            "current_building": state.get("current_building"),
            "agent_mode": state.get("agent_mode", ""),
        }

        if memory_snapshot:
            state_entry["memory_snapshot"] = memory_snapshot

        self.session_data["states"].append(state_entry)
        self.session_data["summary"]["total_states"] = len(self.session_data["states"])

    def get_memory_snapshot(self, memory_obj) -> List[Dict]:
        """Extract memory snapshot with importance scores."""
        if not memory_obj:
            return []

        # Check if it's ScoredMemory with Memory objects
        if hasattr(memory_obj, 'memories') and memory_obj.memories:
            snapshot = []
            for m in memory_obj.memories:
                if hasattr(m, 'importance'):  # ScoredMemory with Memory dataclass
                    snapshot.append({
                        "description": m.description,
                        "importance": m.importance,
                        "created": m.created.isoformat() if hasattr(m.created, 'isoformat') else str(m.created),
                        "last_accessed": m.last_accessed.isoformat() if hasattr(m.last_accessed, 'isoformat') else str(m.last_accessed),
                        "type": m.type
                    })
                else:
                    snapshot.append({"text": str(m)})
            return snapshot

        # Fallback: SimpleMemory or other format
        return [{"text": mem} for mem in memory_obj.all()]

    def save(self):
        """Save session data to JSON file."""
        if not self.log_file:
            return

        self.session_data["session_end"] = datetime.now().isoformat()

        try:
            with open(self.log_file, 'w', encoding='utf-8') as f:
                json.dump(self.session_data, f, indent=2, ensure_ascii=False)
            print(f"[Logger] Session saved to {self.log_file}")
        except Exception as e:
            print(f"[Logger] Failed to save session: {e}")

    def get_log_path(self) -> str:
        """Get the path to the current log file."""
        return self.log_file or "no log file"
