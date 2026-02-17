# Phase 1: Memory Stream with Importance Scoring

## Goal
Replace flat FIFO memory with a scored memory system where each memory has:
- Timestamp (creation + last access)
- Importance score (1-10, LLM-generated)
- Retrieval by `recency × importance` instead of just "last N"

This solves: Agent forgetting important context (like "I'm at work") when trivial events (navigation steps) push it out of the queue.

---

## What Changes

### 1. Memory Data Structure (`openworld-agent/memory.py`)

**Before:**
```python
memories = [
    {"text": "Decision #5: Going to shop", "timestamp": 1234567890.0},
    {"text": "Navigating to Shop, 15 steps", "timestamp": 1234567891.0},
    ...
]
```

**After:**
```python
class Memory:
    description: str           # "Decision #5: Going to shop"
    created: datetime          # When it was created
    last_accessed: datetime    # Last time it was retrieved
    importance: int            # 1-10 (LLM-scored)
    type: str                  # "observation" | "reflection" | "plan"

memories = [Memory(...), Memory(...), ...]
```

---

### 2. Importance Scoring (New LLM Call)

**When:** Every time we call `memory.store(text)`

**Prompt:**
```
On the scale of 1 to 10, where 1 is purely mundane (e.g., brushing teeth, making bed)
and 10 is extremely poignant (e.g., a break up, college acceptance), rate the likely
poignancy of the following piece of memory.

Memory: {memory_description}
Rating:
```

**Expected Response:** A single integer 1-10 (e.g., `7`)

**Parsing:**
- Extract first integer from response
- If no integer found, default to 5
- Clamp to range [1, 10]

**Performance:**
- This adds ONE extra LLM call per memory stored
- Typical: ~5-10 memories per decision cycle
- LLM call is async, doesn't block (can batch later if needed)

---

### 3. Retrieval Algorithm

**Before:**
```python
def recent(k=10):
    return last k memories
```

**After:**
```python
def retrieve(k=10, query_time=None):
    for each memory:
        # 1. Calculate recency score (exponential decay)
        hours_since_access = (now - memory.last_accessed).hours
        recency = 0.995 ^ hours_since_access

        # 2. Get importance (already stored)
        importance = memory.importance / 10.0  # normalize to [0, 1]

        # 3. Combine scores
        score = recency * importance

    # 4. Sort by score, return top k
    top_k = sort(memories, by=score, desc=True)[:k]

    # 5. Update last_accessed for retrieved memories
    for m in top_k:
        m.last_accessed = now

    return [m.description for m in top_k]
```

**Key Details:**
- Decay factor: 0.995 (from the paper)
- If memory was accessed 1 hour ago: `0.995^1 = 0.995` (almost no decay)
- If memory was accessed 100 hours ago: `0.995^100 = 0.605` (significant decay)
- Importance is normalized to [0, 1] by dividing by 10
- Updating `last_accessed` means frequently used memories stay fresh

---

### 4. Files to Modify

#### **`openworld-agent/memory.py`**
- Add `Memory` class (dataclass or regular class)
- Replace `SimpleMemory` with `ScoredMemory`
- Add `score_importance(description, llm_client)` function
- Implement `retrieve(k)` with scoring algorithm
- Keep `count()` and `all()` for compatibility

#### **`openworld-agent/cognitive.py`**
- Change line ~82: `memories = self.memory.recent(k=10)` → `memories = self.memory.retrieve(k=10)`
- Pass LLM client to memory system (needed for scoring)

#### **`openworld-agent/main.py`**
- Update memory initialization to pass LLM client

#### **No changes needed:**
- `brain.py` - still receives list of strings
- `llm.py` - already has everything we need
- System prompts - unchanged
- C# server - unchanged

---

## Implementation Steps

### Step 1: Create Memory Class
```python
from dataclasses import dataclass
from datetime import datetime

@dataclass
class Memory:
    description: str
    created: datetime
    last_accessed: datetime
    importance: int  # 1-10
    type: str = "observation"
```

### Step 2: Create Importance Scoring Function
```python
def score_importance(description: str, llm) -> int:
    """Score a memory's importance from 1-10 using LLM."""
    prompt = f"""On the scale of 1 to 10, where 1 is purely mundane (e.g., brushing teeth, making bed) and 10 is extremely poignant (e.g., a break up, college acceptance), rate the likely poignancy of the following piece of memory.

Memory: {description}
Rating: """

    response = llm.generate(prompt)

    # Parse integer from response
    import re
    match = re.search(r'\d+', response or "5")
    score = int(match.group()) if match else 5

    # Clamp to [1, 10]
    return max(1, min(10, score))
```

### Step 3: Implement ScoredMemory Class
```python
class ScoredMemory:
    def __init__(self, llm, max_memories=50):
        self.llm = llm
        self.memories = []
        self.max_memories = max_memories

    def store(self, text: str, memory_type="observation"):
        importance = score_importance(text, self.llm)

        memory = Memory(
            description=text,
            created=datetime.now(),
            last_accessed=datetime.now(),
            importance=importance,
            type=memory_type
        )

        self.memories.append(memory)

        # Prune old memories if needed
        if len(self.memories) > self.max_memories:
            # Remove lowest importance memories that are old
            self.memories.sort(key=lambda m: (m.importance, m.created))
            self.memories.pop(0)

    def retrieve(self, k=10):
        now = datetime.now()
        scored = []

        for m in self.memories:
            # Calculate hours since last access
            delta = (now - m.last_accessed).total_seconds() / 3600.0

            # Recency score (exponential decay)
            recency = 0.995 ** delta

            # Importance score (normalized)
            importance = m.importance / 10.0

            # Combined score
            score = recency * importance

            scored.append((score, m))

        # Sort by score descending, take top k
        scored.sort(reverse=True, key=lambda x: x[0])
        top_memories = [m for score, m in scored[:k]]

        # Update last_accessed
        for m in top_memories:
            m.last_accessed = now

        # Return as strings (same interface as before)
        return [m.description for m in top_memories]

    def count(self):
        return len(self.memories)

    def all(self):
        return [m.description for m in self.memories]
```

### Step 4: Update Cognitive Loop
```python
# cognitive.py, line ~23
def __init__(self, client, brain, display_callback=None):
    self.client = client
    self.brain = brain
    self.memory = ScoredMemory(llm=brain.llm, max_memories=50)  # Pass LLM
    ...

# cognitive.py, line ~82
memories = self.memory.retrieve(k=10)  # Changed from .recent(k=10)
```

---

## Expected Behavior Changes

### Before Phase 1:
Agent has 50 memories, last 10 shown to LLM:
```
[41] "Navigating to Shop"
[42] "Arrived at (25, 8)"
[43] "Entered Shop"
[44] "Navigating to computer"
[45] "Arrived at computer"
[46] "Decision #10: waiting at computer"
[47] "Decision #11: waiting at computer"
[48] "Decision #12: waiting at computer"
[49] "Decision #13: I should scan"
[50] "Scanned area: nothing found"
```

**Problem:** "I'm supposed to be working" (memory #38) is gone!

### After Phase 1:
Agent has 50 memories, top 10 by score shown:
```
[5]  "Decision #1: Going to Shop to work" (importance: 8, recent)
[38] "Arrived at Shop to start work shift" (importance: 7, older but important)
[45] "Arrived at computer" (importance: 6, very recent)
[46] "Decision #10: waiting at computer" (importance: 5, recent)
[47] "Decision #11: waiting at computer" (importance: 5, recent)
[48] "Decision #12: waiting at computer" (importance: 5, recent)
[49] "Decision #13: I should scan" (importance: 4, recent)
[50] "Scanned area: nothing found" (importance: 3, very recent)
[2]  "Schedule: Work 6:00-16:00 at Shop" (importance: 9, old but critical)
[18] "Entered Shop building" (importance: 4, older, low score)
```

**Result:** Important context stays in the prompt!

---

## Testing Plan

### Test 1: Importance Scoring Works
**Setup:** Start server and agent
**Action:** Let agent make 5 decisions
**Check:** Print each memory with its importance score
**Success:**
- Navigation memories score 2-4
- Decision memories score 5-7
- Task-related memories score 7-9

### Test 2: Retrieval Prioritizes Important Memories
**Setup:** Agent starts at Home, goes to Shop, works for 30 game-minutes
**Action:** Trigger 20+ navigation/waiting memories
**Check:** At 16:00, what are the top 10 retrieved memories?
**Success:** "Going to work" and "Work schedule" memories are in top 10 despite being 30+ memories ago

### Test 3: Agent Remembers Its Task
**Setup:** Full workday scenario (6:00 start work, 16:00 go home)
**Action:** Let agent run autonomously
**Check:** Does it go home at 16:00?
**Success:** Agent remembers work schedule and acts on it at the right time

---

## Performance Considerations

### LLM Calls Added:
- **Before:** ~1 call per decision (for goal selection)
- **After:** ~1 goal call + ~5 importance scoring calls per decision
- **Impact:** ~5x more LLM calls, but each importance call is tiny (1 token output)

### Mitigation Options (Future):
- Batch importance scoring (score 5 memories in one call)
- Cache importance scores for similar text
- Use keyword rules for common patterns, LLM for edge cases

### Memory Usage:
- Before: ~50 strings
- After: ~50 Memory objects (strings + timestamps + int)
- Impact: Negligible (~10KB total)

---

## Rollback Plan

If Phase 1 breaks things:
1. Keep `ScoredMemory` class but add fallback mode
2. If importance scoring fails, default score = 5
3. If retrieval fails, fall back to `recent(k)`
4. Easy to toggle: `USE_SCORED_MEMORY = False` flag

---

## Next Phase Preview

Phase 2 will add:
- **Reflection** - memories with type="reflection", auto-generated periodically
- Reflections get stored with importance = 8-10 automatically
- Same retrieval system, now includes reflections alongside observations

Phase 1's importance scoring is the foundation that makes reflection valuable.
