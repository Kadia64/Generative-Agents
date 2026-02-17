"""
Ollama LLM Wrapper - Handles communication with local Ollama instance.
"""

import json
import requests
from typing import Optional


class OllamaClient:
    """Client for communicating with Ollama API."""

    def __init__(self, model: str = "llama3.2:latest", base_url: str = "http://localhost:11434"):
        self.model = model
        self.base_url = base_url
        self.timeout = 60  # seconds

    def chat(self, system_prompt: str, user_message: str) -> Optional[str]:
        """
        Send a chat request to Ollama.

        Args:
            system_prompt: The system instructions
            user_message: The user's message/query

        Returns:
            The assistant's response text, or None on error
        """
        url = f"{self.base_url}/api/chat"

        payload = {
            "model": self.model,
            "messages": [
                {"role": "system", "content": system_prompt},
                {"role": "user", "content": user_message}
            ],
            "stream": False,
            "options": {
                "temperature": 0.7,
                "num_predict": 100  # Keep responses short
            }
        }

        try:
            response = requests.post(url, json=payload, timeout=self.timeout)
            response.raise_for_status()

            data = response.json()
            return data.get("message", {}).get("content", "")

        except requests.exceptions.Timeout:
            print(f"[LLM] Request timed out after {self.timeout}s")
            return None
        except requests.exceptions.ConnectionError:
            print("[LLM] Could not connect to Ollama. Is it running?")
            print("[LLM] Start Ollama with: ollama serve")
            return None
        except Exception as e:
            print(f"[LLM] Error: {e}")
            return None

    def generate(self, prompt: str) -> Optional[str]:
        """
        Send a simple generate request to Ollama.

        Args:
            prompt: The full prompt text

        Returns:
            The generated response text, or None on error
        """
        url = f"{self.base_url}/api/generate"

        payload = {
            "model": self.model,
            "prompt": prompt,
            "stream": False,
            "options": {
                "temperature": 0.7,
                "num_predict": 100
            }
        }

        try:
            response = requests.post(url, json=payload, timeout=self.timeout)
            response.raise_for_status()

            data = response.json()
            return data.get("response", "")

        except requests.exceptions.Timeout:
            print(f"[LLM] Request timed out after {self.timeout}s")
            return None
        except requests.exceptions.ConnectionError:
            print("[LLM] Could not connect to Ollama. Is it running?")
            return None
        except Exception as e:
            print(f"[LLM] Error: {e}")
            return None

    def is_available(self) -> bool:
        """Check if Ollama is running and the model is available."""
        try:
            response = requests.get(f"{self.base_url}/api/tags", timeout=5)
            if response.status_code == 200:
                models = response.json().get("models", [])
                model_names = [m.get("name", "") for m in models]
                # Check if our model is available (with or without :latest)
                base_model = self.model.split(":")[0]
                for name in model_names:
                    if name.startswith(base_model):
                        return True
                print(f"[LLM] Model '{self.model}' not found. Available: {model_names}")
                return False
            return False
        except Exception:
            return False


# Simple test
if __name__ == "__main__":
    client = OllamaClient()

    print("Checking Ollama availability...")
    if client.is_available():
        print("Ollama is running!")
        print("\nTesting chat...")
        response = client.chat(
            system_prompt="You are a helpful assistant. Be concise.",
            user_message="Say hello in 5 words or less."
        )
        print(f"Response: {response}")
    else:
        print("Ollama is not available. Make sure it's running.")
