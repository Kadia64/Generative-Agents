"""
hooks.py - Observable hook system for GUI instrumentation.

Provides a lightweight pub/sub mechanism so the GUI can observe
LLM calls, network traffic, and cognitive decisions without the
core agent code depending on the GUI.

All hooks are optional. Non-GUI usage simply never registers listeners.
"""

import time
from typing import Callable, Dict, List


class HookRegistry:
    """Central registry for observable hooks."""

    def __init__(self):
        self._listeners: Dict[str, List[Callable]] = {}

    def on(self, event: str, callback: Callable):
        """Register a listener for an event type."""
        self._listeners.setdefault(event, []).append(callback)

    def emit(self, event: str, **kwargs):
        """Fire all listeners for an event. Adds timestamp automatically."""
        kwargs["timestamp"] = time.time()
        for cb in self._listeners.get(event, []):
            try:
                cb(**kwargs)
            except Exception:
                pass  # Never let a hook crash the core loop

    def clear(self):
        """Remove all listeners (used on agent restart)."""
        self._listeners.clear()


# Singleton instance — imported by all instrumented modules
hooks = HookRegistry()
