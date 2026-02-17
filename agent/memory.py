"""
Memory system for the agent with importance scoring.

v1: SimpleMemory - FIFO list (kept for backward compatibility)
v2: ScoredMemory - Importance-scored retrieval (Phase 1)
"""

import time
import re
from typing import List, Optional
from dataclasses import dataclass
from datetime import datetime


@dataclass
class Memory:
    """A single memory with importance scoring."""
    description: str
    created: datetime
    last_accessed: datetime
    importance: int  # 1-10
    type: str = "observation"  # "observation" | "reflection" | "plan"


def score_importance(description: str, llm) -> int:
    """
    Score a memory's importance from 1-10 using LLM.

    Args:
        description: The memory text to score
        llm: OllamaClient instance for scoring

    Returns:
        Importance score (1-10)
    """
    prompt = f"""On the scale of 1 to 10, where 1 is purely mundane (e.g., brushing teeth, making bed) and 10 is extremely poignant (e.g., a break up, college acceptance), rate the likely poignancy of the following piece of memory.

Memory: {description}
Rating: """

    response = llm.generate(prompt)

    # Parse integer from response
    match = re.search(r'\d+', response or "5")
    score = int(match.group()) if match else 5

    # Clamp to [1, 10]
    return max(1, min(10, score))


class ScoredMemory:
    """v2: Importance-scored memory with recency × importance retrieval."""

    def __init__(self, llm, max_memories: int = 50):
        """
        Initialize scored memory system.

        Args:
            llm: OllamaClient instance for importance scoring
            max_memories: Maximum number of memories to keep
        """
        self.llm = llm
        self.memories: List[Memory] = []
        self.max_memories = max_memories

    def store(self, text: str, memory_type: str = "observation"):
        """
        Store a memory with importance scoring.

        Args:
            text: The memory description
            memory_type: Type of memory ("observation", "reflection", "plan")
        """
        # Score importance using LLM
        importance = score_importance(text, self.llm)

        # Create memory object
        memory = Memory(
            description=text,
            created=datetime.now(),
            last_accessed=datetime.now(),
            importance=importance,
            type=memory_type
        )

        self.memories.append(memory)

        # Prune old, low-importance memories if needed
        if len(self.memories) > self.max_memories:
            # Sort by importance (ascending) then by created time (oldest first)
            # Remove the least important, oldest memory
            self.memories.sort(key=lambda m: (m.importance, m.created))
            self.memories.pop(0)

    def retrieve(self, k: int = 10) -> List[str]:
        """
        Retrieve top k memories by recency × importance score.

        Args:
            k: Number of memories to retrieve

        Returns:
            List of memory descriptions (as strings)
        """
        now = datetime.now()
        scored = []

        for m in self.memories:
            # Calculate hours since last access
            delta = (now - m.last_accessed).total_seconds() / 3600.0

            # Recency score (exponential decay)
            recency = 0.995 ** delta

            # Importance score (normalized to [0, 1])
            importance = m.importance / 10.0

            # Combined score
            score = recency * importance

            scored.append((score, m))

        # Sort by score descending, take top k
        scored.sort(reverse=True, key=lambda x: x[0])
        top_memories = [m for score, m in scored[:k]]

        # Update last_accessed for retrieved memories
        for m in top_memories:
            m.last_accessed = now

        # Return as strings (same interface as SimpleMemory)
        return [m.description for m in top_memories]

    def count(self) -> int:
        """Number of stored memories."""
        return len(self.memories)

    def all(self) -> List[str]:
        """Get all memories as text strings."""
        return [m.description for m in self.memories]


class SimpleMemory:
    """v1: Simple list-based memory. Last N entries fed into prompt."""

    def __init__(self, max_memories: int = 50):
        self.memories = []
        self.max_memories = max_memories

    def store(self, text: str):
        """Store a memory."""
        self.memories.append({
            "text": text,
            "timestamp": time.time()
        })
        if len(self.memories) > self.max_memories:
            self.memories.pop(0)

    def recent(self, k: int = 10) -> List[str]:
        """Get k most recent memories as text strings."""
        return [m["text"] for m in self.memories[-k:]]

    def all(self) -> List[str]:
        """Get all memories as text strings."""
        return [m["text"] for m in self.memories]

    def count(self) -> int:
        """Number of stored memories."""
        return len(self.memories)
