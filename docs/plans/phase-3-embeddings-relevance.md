# Phase 3: Embeddings + Relevance-Based Retrieval

## Goal
Add semantic similarity to memory retrieval. Instead of retrieving memories just by importance + recency, we also retrieve by **relevance** - how semantically related a memory is to the current situation.

**Builds on:** Phase 1 (importance + recency) and Phase 2 (reflections)

**Enables:** Contextually-aware decisions where the agent retrieves memories that are *meaningfully related* to what it's currently thinking about, not just recent or important.

---

## The Problem Phase 3 Solves

### Before Phase 3:
Agent at 16:00, deciding what to do:

**Top memories by importance × recency:**
1. "I am dedicated to my work" (reflection, importance: 9, recent)
2. "I follow a consistent schedule" (reflection, importance: 9, recent)
3. "Worked at computer for 8 hours" (observation, importance: 7, very recent)
4. "Navigating to Shop" (observation, importance: 3, very recent)
5. "Entered Shop" (observation, importance: 4, recent)

**Problem:** Memory #5 "Entered Shop" is recent but not relevant to "what should I do at 16:00?" The agent needs memories about *going home* or *end of work*, but those are older.

### After Phase 3:
Agent at 16:00, query: "It's 16:00, what should I do?"

**Top memories by importance × recency × RELEVANCE:**
1. "I follow a consistent schedule" (reflection, high importance, high relevance to "schedule")
2. "Work from 6:00-16:00, go Home after" (observation, medium importance, very high relevance)
3. "I value punctuality" (reflection, high importance, medium relevance)
4. "Went home at 16:00 yesterday" (observation, low recency but high relevance)
5. "I am dedicated to my work" (reflection, high importance, medium relevance)

**Result:** The agent retrieves memories that are *semantically related* to the decision at hand, even if they're older.

---

## What Are Embeddings?

Embeddings are vectors (lists of numbers) that represent the *meaning* of text:

```python
"I love working at the Shop" → [0.23, -0.45, 0.67, ..., 0.12]  # 384 numbers
"I enjoy my job"             → [0.21, -0.42, 0.64, ..., 0.15]  # Similar vector!
"I went to the store"        → [-0.12, 0.33, -0.28, ..., 0.45] # Different vector
```

Words with similar meanings have similar vectors. We measure similarity using **cosine similarity** (0.0 = unrelated, 1.0 = identical).

---

## The Full Retrieval Formula

**Phase 1:** `score = recency × importance`
**Phase 3:** `score = recency × importance × relevance`

Where:
- **Recency:** Exponential decay based on time since last access (`0.995^hours`)
- **Importance:** LLM-scored 1-10, normalized to [0,1]
- **Relevance:** Cosine similarity between memory embedding and query embedding, in range [0,1]

All three are normalized to [0, 1] using min-max scaling, then multiplied together.

---

## Embedding Model Options

We need a local embedding model. Options:

### Option 1: sentence-transformers (RECOMMENDED)
- **Model:** `all-MiniLM-L6-v2` (small, fast, good quality)
- **Size:** 80MB
- **Speed:** ~1000 sentences/second on CPU
- **Vector size:** 384 dimensions
- **Installation:** `pip install sentence-transformers`

```python
from sentence_transformers import SentenceTransformer
model = SentenceTransformer('all-MiniLM-L6-v2')
embedding = model.encode("I went to work today")  # Returns [384] numpy array
```

### Option 2: Ollama embeddings
- **Model:** `nomic-embed-text` or `mxbai-embed-large`
- **Speed:** Slower than sentence-transformers
- **Advantage:** Already have Ollama running
- **API:** `ollama.embeddings(model='nomic-embed-text', prompt="text")`

### Option 3: OpenAI API (original paper's approach)
- **Model:** `text-embedding-ada-002`
- **Cost:** $0.0001 per 1K tokens (~$0.01 per 10K memories)
- **Quality:** Excellent
- **Disadvantage:** Requires API key, not local

**Recommendation:** Start with sentence-transformers (Option 1) for speed and quality.

---

## Data Structure Changes

### Memory Object
```python
@dataclass
class Memory:
    id: int
    description: str
    created: datetime
    last_accessed: datetime
    importance: int
    type: str = "observation"
    evidence: List[int] = field(default_factory=list)
    embedding: np.ndarray = None  # NEW: 384-dim vector
```

### Memory System
```python
class ScoredMemory:
    def __init__(self, llm, embedding_model, max_memories=200):
        self.llm = llm
        self.embedding_model = embedding_model  # NEW
        self.memories = []
        self.max_memories = max_memories
        # ... rest of fields

    def store(self, text, memory_type="observation", evidence=None):
        importance = score_importance(text, self.llm)

        # NEW: Generate embedding
        embedding = self.embedding_model.encode(text)

        memory = Memory(
            id=self.next_id,
            description=text,
            created=datetime.now(),
            last_accessed=datetime.now(),
            importance=importance,
            type=memory_type,
            evidence=evidence or [],
            embedding=embedding  # NEW
        )

        self.memories.append(memory)
        # ... rest of store logic

    def retrieve(self, k=10, query=None):
        """Retrieve top k memories, optionally with relevance to query."""
        now = datetime.now()

        # If no query, fall back to recency × importance (Phase 1 behavior)
        if query is None:
            return self._retrieve_no_relevance(k)

        # Generate query embedding
        query_embedding = self.embedding_model.encode(query)

        # Score all memories
        scored = []
        for m in self.memories:
            # 1. Recency score
            hours_since_access = (now - m.last_accessed).total_seconds() / 3600.0
            recency = 0.995 ** hours_since_access

            # 2. Importance score (normalized)
            importance = m.importance / 10.0

            # 3. Relevance score (cosine similarity)
            relevance = cosine_similarity(m.embedding, query_embedding)

            # Combined score
            score = recency * importance * relevance

            scored.append((score, m))

        # Sort by score, take top k
        scored.sort(reverse=True, key=lambda x: x[0])
        top_memories = [m for score, m in scored[:k]]

        # Update last_accessed
        for m in top_memories:
            m.last_accessed = now

        return [m.description for m in top_memories]
```

---

## Implementation Steps

### Step 1: Install sentence-transformers
```bash
pip install sentence-transformers
```

### Step 2: Create Embedding Helper
```python
# openworld-agent/embeddings.py

import numpy as np
from sentence_transformers import SentenceTransformer
from typing import Union, List

class EmbeddingModel:
    def __init__(self, model_name='all-MiniLM-L6-v2'):
        """Initialize the embedding model."""
        print(f"[Embeddings] Loading model: {model_name}")
        self.model = SentenceTransformer(model_name)
        print(f"[Embeddings] Model loaded. Dimension: {self.model.get_sentence_embedding_dimension()}")

    def encode(self, text: Union[str, List[str]]) -> np.ndarray:
        """
        Generate embeddings for text.

        Args:
            text: Single string or list of strings

        Returns:
            numpy array of shape (embed_dim,) for single text
            or (n, embed_dim) for list of texts
        """
        return self.model.encode(text, convert_to_numpy=True)

def cosine_similarity(vec1: np.ndarray, vec2: np.ndarray) -> float:
    """Calculate cosine similarity between two vectors."""
    dot_product = np.dot(vec1, vec2)
    norm1 = np.linalg.norm(vec1)
    norm2 = np.linalg.norm(vec2)

    if norm1 == 0 or norm2 == 0:
        return 0.0

    return float(dot_product / (norm1 * norm2))
```

### Step 3: Update Memory Class
```python
from dataclasses import dataclass, field
import numpy as np

@dataclass
class Memory:
    id: int
    description: str
    created: datetime
    last_accessed: datetime
    importance: int
    type: str = "observation"
    evidence: List[int] = field(default_factory=list)
    embedding: np.ndarray = None  # NEW
```

### Step 4: Update ScoredMemory.__init__
```python
from embeddings import EmbeddingModel, cosine_similarity

class ScoredMemory:
    def __init__(self, llm, max_memories=200):
        self.llm = llm
        self.embedding_model = EmbeddingModel()  # NEW
        self.memories = []
        self.max_memories = max_memories
        self.next_id = 1
        self.importance_counter = 150
        self.importance_threshold = 150
```

### Step 5: Update store() to Generate Embeddings
```python
def store(self, text, memory_type="observation", evidence=None):
    importance = score_importance(text, self.llm)

    # Generate embedding for this memory
    embedding = self.embedding_model.encode(text)  # NEW

    memory = Memory(
        id=self.next_id,
        description=text,
        created=datetime.now(),
        last_accessed=datetime.now(),
        importance=importance,
        type=memory_type,
        evidence=evidence or [],
        embedding=embedding  # NEW
    )

    self.memories.append(memory)
    self.next_id += 1

    # Update reflection counter
    self.importance_counter -= importance
    if self.importance_counter <= 0:
        self.trigger_reflection()
        self.importance_counter = self.importance_threshold

    if len(self.memories) > self.max_memories:
        self._prune_old_memories()
```

### Step 6: Implement Full Retrieval with Relevance
```python
def retrieve(self, k=10, query=None):
    """
    Retrieve top k memories.

    Args:
        k: Number of memories to retrieve
        query: Optional query string for relevance scoring.
               If None, uses recency × importance only.

    Returns:
        List of memory description strings
    """
    now = datetime.now()

    # If no query, skip relevance (backward compatible)
    if query is None:
        return self._retrieve_by_importance_recency(k)

    # Generate query embedding
    query_embedding = self.embedding_model.encode(query)

    # Score all memories with full formula
    scored = []
    for m in self.memories:
        # Recency (exponential decay)
        hours_since_access = (now - m.last_accessed).total_seconds() / 3600.0
        recency = 0.995 ** hours_since_access

        # Importance (normalized to [0, 1])
        importance = m.importance / 10.0

        # Relevance (cosine similarity)
        relevance = cosine_similarity(m.embedding, query_embedding)

        # Combined score
        score = recency * importance * relevance

        scored.append((score, m))

    # Sort by score descending
    scored.sort(reverse=True, key=lambda x: x[0])

    # Take top k
    top_memories = [m for score, m in scored[:k]]

    # Update last_accessed for retrieved memories
    for m in top_memories:
        m.last_accessed = now

    # Return descriptions (same interface as before)
    return [m.description for m in top_memories]

def _retrieve_by_importance_recency(self, k):
    """Fallback retrieval without relevance (Phase 1 behavior)."""
    now = datetime.now()
    scored = []

    for m in self.memories:
        hours_since_access = (now - m.last_accessed).total_seconds() / 3600.0
        recency = 0.995 ** hours_since_access
        importance = m.importance / 10.0
        score = recency * importance
        scored.append((score, m))

    scored.sort(reverse=True, key=lambda x: x[0])
    top_memories = [m for score, m in scored[:k]]

    for m in top_memories:
        m.last_accessed = now

    return [m.description for m in top_memories]
```

### Step 7: Update Cognitive Loop to Pass Query
```python
# cognitive.py

# Before (Phase 1):
memories = self.memory.retrieve(k=10)

# After (Phase 3):
# Generate a query based on current situation
query = self._generate_memory_query(state)
memories = self.memory.retrieve(k=10, query=query)

def _generate_memory_query(self, state):
    """Generate a query string for memory retrieval based on current state."""
    time = state.get('world_time', '')
    building = state.get('current_building', '')
    mode = state.get('agent_mode', '')

    if building:
        return f"What should I do at {time} while at {building}?"
    else:
        return f"What should I do at {time}?"
```

---

## Files to Modify

### New Files:
- **`openworld-agent/embeddings.py`** - Embedding model wrapper + cosine similarity

### Modified Files:
- **`openworld-agent/memory.py`**
  - Add `embedding` field to Memory
  - Initialize EmbeddingModel in __init__
  - Generate embeddings in store()
  - Implement full retrieval with relevance

- **`openworld-agent/cognitive.py`**
  - Add `_generate_memory_query()` helper
  - Pass query to `memory.retrieve()`

- **`openworld-agent/requirements.txt`**
  - Add `sentence-transformers`

---

## Expected Behavior Changes

### Test Scenario: Agent deciding what to do at 16:00

**Memories in system (after 1 day of work):**
```
[1] "Woke up at 5:00" (importance: 3, 11 hours old)
[2] "Decision: Go to Shop to work" (importance: 8, 10 hours old)
[3] "Arrived at Shop" (importance: 5, 10 hours old)
...
[45] "I am dedicated to my work" (reflection, importance: 9, 5 hours old)
[46] "I follow a consistent schedule" (reflection, importance: 9, 5 hours old)
...
[55] "Still working at computer" (importance: 4, 5 minutes old)
[56] "Decision: Check time" (importance: 3, 1 minute old)
```

**Query:** "What should I do at 16:00?"

**Phase 1 retrieval (recency × importance):**
Would retrieve: "I am dedicated to my work", "I follow a consistent schedule", recent work observations

**Phase 3 retrieval (recency × importance × relevance):**
Would retrieve: "I follow a consistent schedule" (high relevance to "what should I do"), "Work 6:00-16:00 then go Home" (high relevance even though older), "Went home at 16:00 yesterday" (high relevance to time+action)

**Result:** Agent makes better decisions because it retrieves *contextually relevant* memories, not just recent/important ones.

---

## Performance Considerations

### Embedding Generation:
- **Speed:** sentence-transformers processes ~1000 sentences/sec on CPU
- **Per memory:** ~1ms to generate embedding
- **Storage:** Each memory: 384 floats × 4 bytes = 1.5KB extra
- **Impact:** Negligible for 200 memories (~300KB total)

### Retrieval Speed:
- Must calculate cosine similarity for ALL memories (200 × ~0.1ms = 20ms)
- Still very fast compared to LLM calls (1-5 seconds)

### Model Loading:
- sentence-transformers loads in ~2 seconds at startup
- 80MB model stays in RAM (~80MB overhead)

### Optimization (if needed):
- **FAISS:** For 10,000+ memories, use approximate nearest neighbor search
- **Caching:** Cache query embeddings if same query repeats
- **Batch encoding:** Generate embeddings in batches during reflection

---

## Testing Plan

### Test 1: Embeddings Work
**Setup:** Start agent
**Action:** Store 3 memories with similar content
**Check:** Print cosine similarity between their embeddings
**Success:** Similar memories have similarity > 0.7

### Test 2: Relevance Affects Retrieval
**Setup:** Agent with 50 mixed memories
**Action:** Retrieve with query="work" vs query="home"
**Check:** Do different memories surface?
**Success:** "work" query retrieves work-related memories, "home" query retrieves home-related memories

### Test 3: Better Decision at 16:00
**Setup:** Agent worked all day (6:00-16:00)
**Action:** At 16:00, retrieve memories with query "What should I do now?"
**Check:** Are schedule-related memories in top 10?
**Success:** "Work schedule 6:00-16:00" and "go home after work" appear in results

### Test 4: Reflection Uses Relevance
**Setup:** Agent triggers reflection
**Action:** Check which memories are retrieved for each focal point
**Check:** Are retrieved memories actually related to the question?
**Success:** Question "What am I passionate about?" retrieves work-related memories, not random observations

---

## Integration with Phases 1-2

Phase 3 **enhances** Phases 1-2 without changing their core logic:

- **Phase 1:** Importance scoring still happens, now also generates embeddings
- **Phase 2:** Reflections still trigger on importance threshold, but retrieval for reflection uses relevance
- **Phase 3:** Full retrieval formula benefits both decision-making and reflection

The agent gets smarter at every level.

---

## Rollback Plan

If Phase 3 breaks or is too slow:
1. Set `query=None` in all `retrieve()` calls → falls back to Phase 1 behavior
2. Skip embedding generation: `embedding = None` in store()
3. Easy toggle: `USE_EMBEDDINGS = False` flag

---

## Weights Tuning (Advanced)

The paper experimented with different weights for the three factors:

```python
# Equal weights (paper default)
score = 1.0 * recency + 1.0 * importance + 1.0 * relevance

# Favor relevance (their final choice)
score = 0.5 * recency + 2.0 * relevance + 3.0 * importance

# Favor recency (for more reactive agents)
score = 3.0 * recency + 1.0 * relevance + 1.0 * importance
```

We can start with equal weights and tune based on testing.

---

## Key Insight

Phase 3 transforms memory from a "chronological diary" into a "knowledge base." The agent can now answer questions like:

- "What do I know about working at the Shop?" → Retrieves all work-related memories
- "What should I do when I'm home?" → Retrieves home routine memories
- "How do I feel about my schedule?" → Retrieves schedule-related reflections

This is the foundation for truly intelligent, context-aware decision-making.
