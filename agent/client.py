"""
OpenWorld Game Client - TCP client for communicating with the C# game server.
"""

import socket
import json
import time
from typing import Optional, Dict, Any
from hooks import hooks


class GameClient:
    """Client for connecting to the OpenWorld game server."""

    def __init__(self):
        self._socket: Optional[socket.socket] = None
        self._buffer: str = ""

    def connect(self, host: str = "127.0.0.1", port: int = 5000) -> bool:
        """
        Connect to the game server.

        Args:
            host: Server hostname or IP address
            port: Server port number

        Returns:
            True if connection successful, False otherwise
        """
        try:
            self._socket = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
            self._socket.connect((host, port))
            print(f"[GameClient] Connected to {host}:{port}")
            return True
        except Exception as e:
            print(f"[GameClient] Connection failed: {e}")
            self._socket = None
            return False

    def disconnect(self):
        """Disconnect from the game server."""
        if self._socket:
            try:
                self._socket.close()
                print("[GameClient] Disconnected")
            except Exception as e:
                print(f"[GameClient] Disconnect error: {e}")
            finally:
                self._socket = None

    def is_connected(self) -> bool:
        """Check if connected to the server."""
        return self._socket is not None

    def _send_message(self, message: dict) -> bool:
        """
        Send a JSON message to the server (newline-delimited).

        Args:
            message: Dictionary to send as JSON

        Returns:
            True if sent successfully
        """
        if not self._socket:
            print("[GameClient] Not connected")
            return False

        try:
            json_str = json.dumps(message) + "\n"
            self._socket.sendall(json_str.encode("utf-8"))
            hooks.emit("network_send", direction="out", message=message)
            return True
        except Exception as e:
            print(f"[GameClient] Send error: {e}")
            return False

    def _receive_message(self, timeout: float = 5.0) -> Optional[dict]:
        """
        Receive a JSON message from the server (newline-delimited).

        Args:
            timeout: Receive timeout in seconds

        Returns:
            Parsed JSON dictionary or None on error
        """
        if not self._socket:
            print("[GameClient] Not connected")
            return None

        try:
            self._socket.settimeout(timeout)

            # Read until we get a newline
            while "\n" not in self._buffer:
                data = self._socket.recv(4096)
                if not data:
                    print("[GameClient] Connection closed by server")
                    return None
                self._buffer += data.decode("utf-8")

            # Extract the first complete line
            line, self._buffer = self._buffer.split("\n", 1)
            print(f"[GameClient] Received: {line}")

            parsed = json.loads(line)
            hooks.emit("network_receive", direction="in", message=parsed)
            return parsed

        except socket.timeout:
            print("[GameClient] Receive timeout")
            return None
        except json.JSONDecodeError as e:
            print(f"[GameClient] JSON parse error: {e}")
            return None
        except Exception as e:
            print(f"[GameClient] Receive error: {e}")
            return None

    def request_state(self) -> Optional[Dict[str, Any]]:
        """
        Request the current game state from the server.

        Returns:
            State dictionary with keys: type, tick, agent, view
            Or None on error
        """
        message = {"type": "get_state"}

        if not self._send_message(message):
            return None

        response = self._receive_message()

        if response and response.get("type") == "state":
            debug_log = response.get("debug_log", [])
            if debug_log:
                hooks.emit("server_debug", messages=debug_log)
            return response
        else:
            print(f"[GameClient] Unexpected response: {response}")
            return None

    def send_action(self, action: str, params: Optional[Dict[str, str]] = None) -> Optional[Dict[str, Any]]:
        """
        Send an action to the game server.

        Args:
            action: Action name (e.g., "move")
            params: Action parameters (e.g., {"direction": "right"})

        Returns:
            Result dictionary with keys: type, success, action, message
            Or None on error
        """
        message = {
            "type": "action",
            "action": action,
            "params": params or {}
        }

        if not self._send_message(message):
            return None

        response = self._receive_message()

        if response and response.get("type") == "result":
            return response
        else:
            print(f"[GameClient] Unexpected response: {response}")
            return None

    def receive_event(self, timeout: float = 30.0) -> Optional[Dict[str, Any]]:
        """
        Wait for a pathfind_event message from the server.
        Blocks until a terminal event (arrived, stopped_door, halted) or timeout.
        """
        terminal_events = {"arrived", "stopped_door", "halted"}
        start_time = time.time()

        while time.time() - start_time < timeout:
            remaining = timeout - (time.time() - start_time)
            if remaining <= 0:
                break

            msg = self._receive_message(timeout=remaining)
            if msg is None:
                continue

            msg_type = msg.get("type", "")

            if msg_type == "pathfind_event":
                event_name = msg.get("event", "")
                if event_name in terminal_events:
                    return msg
                # Non-terminal (progress), keep waiting
                continue

        return None

    def move(self, direction: str) -> bool:
        """
        Convenience method to move the agent.

        Args:
            direction: One of "left", "right", "up", "down"

        Returns:
            True if move was successful
        """
        result = self.send_action("move", {"direction": direction})
        return result is not None and result.get("success", False)

    def ping(self) -> Optional[Dict[str, Any]]:
        """
        Send a ping to check connection and get server tick.

        Returns:
            Pong response with tick, or None on error
        """
        message = {"type": "ping"}

        if not self._send_message(message):
            return None

        response = self._receive_message()

        if response and response.get("type") == "pong":
            return response
        else:
            print(f"[GameClient] Unexpected response: {response}")
            return None

    def __enter__(self):
        """Context manager entry."""
        return self

    def __exit__(self, exc_type, exc_val, exc_tb):
        """Context manager exit."""
        self.disconnect()
        return False
