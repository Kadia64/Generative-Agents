# Phase 2: Reflection System

## Goal
Add the ability for agents to generate higher-level insights from their memories. Instead of only storing raw observations ("went to Shop", "used computer"), agents periodically step back and generate abstract thoughts ("I am dedicated to my work", "I follow a daily routine").

**Builds on:** Phase 1's importance-scored memory stream

**Enables:** Better decision-making through self-awareness and pattern recognition

---

## What Are Reflections?

Reflections are a special type of memory that represent higher-order thoughts:
- **Observations:** "Arrived at Shop at 6:15"
- **Observations:** "Worked at computer for 8 hours"
- **Observations:** "Went home at 16:00"
- **→ Reflection:** "I am dedicated to my work at the Shop" ← *insight generated from pattern*

Reflections:
- Are stored in the same memory stream as observations
- Have `type = "reflection"` (vs "observation")
- Automatically get high importance scores (8-10)
- Can cite other memories as evidence (including other reflections)
- Form a tree structure (observations → reflections → higher reflections)

---

## When Do Reflections Happen?

**Trigger Mechanism:**
- Track a **cumulative importance counter**
- Every time a memory is stored, add its importance score to the counter
- When counter exceeds threshold (150), trigger reflection
- After reflection, reset counter to 150

**In Practice:**
- With threshold = 150 and average importance = 5, reflection happens every ~30 memories
- For our agent: ~2-3 reflections per game day
- More eventful days (high importance events) trigger reflections faster

**Example:**
```
Memory 1: importance 7, counter = 143 → 150 (no reflection)
Memory 2: importance 5, counter = 150 → 155 (trigger!)
  → Run reflection
  → Reset counter to 150
Memory 3: importance 6, counter = 150 → 156 (no reflection)
...
```

---

## The Reflection Process

### Step 1: Generate Focal Points (Questions)
Take the 100 most recent memories and ask the LLM:

**Prompt:**
```
Statements about {agent_name}:
{list of last 100 memory descriptions}

Given only the information above, what are 3 most salient high-level questions
we can answer about the subjects in the statements?
```

**Example Output:**
```
["What is {agent_name} passionate about?",
 "What does {agent_name}'s daily routine look like?",
 "How does {agent_name} spend their work time?"]
```

### Step 2: Retrieve Relevant Memories
For each focal point question:
- Use the question as a retrieval query
- Pull relevant memories using Phase 1's `retrieve()` function
- This gives us the evidence pool for that question

### Step 3: Generate Insights
For each focal point + its relevant memories, ask the LLM:

**Prompt:**
```
Statements about {agent_name}:
1. {memory description 1}
2. {memory description 2}
3. {memory description 3}
...

What 5 high-level insights can you infer from the above statements?
(example format: insight (because of 1, 5, 3))
```

**Example Output:**
```
1. {agent_name} is dedicated to their work (because of 1, 4, 7, 12)
2. {agent_name} follows a consistent daily schedule (because of 2, 5, 9)
3. {agent_name} spends most of their time at the Shop (because of 1, 3, 8)
4. {agent_name} values punctuality (because of 2, 6)
5. {agent_name} prefers routine over spontaneity (because of 5, 9, 11)
```

### Step 4: Store Reflections
For each insight:
- Parse the insight text and evidence citations
- Score importance (8-10, since reflections are inherently important)
- Store as `Memory(type="reflection", importance=9, ...)`
- Include pointers to the cited memories as evidence

---

## Data Structure Changes

### Memory Object (from Phase 1)
```python
@dataclass
class Memory:
    description: str
    created: datetime
    last_accessed: datetime
    importance: int
    type: str  # "observation" or "reflection"
    evidence: List[int] = None  # NEW: IDs of memories this cites
```

### Memory System
```python
class ScoredMemory:
    def __init__(self, llm, max_memories=200):  # Increased from 50
        self.llm = llm
        self.memories = []
        self.max_memories = max_memories
        self.next_id = 1

        # Reflection trigger
        self.importance_counter = 150  # Starts at threshold
        self.importance_threshold = 150

    def store(self, text, memory_type="observation", evidence=None):
        importance = score_importance(text, self.llm)

        memory = Memory(
            id=self.next_id,
            description=text,
            created=datetime.now(),
            last_accessed=datetime.now(),
            importance=importance,
            type=memory_type,
            evidence=evidence or []
        )

        self.memories.append(memory)
        self.next_id += 1

        # Update reflection counter
        self.importance_counter -= importance

        # Check if reflection should trigger
        if self.importance_counter <= 0:
            self.trigger_reflection()
            self.importance_counter = self.importance_threshold

        # Prune if needed
        if len(self.memories) > self.max_memories:
            self._prune_old_memories()

    def trigger_reflection(self):
        """Generate reflections and store them."""
        # Step 1: Get last 100 memories
        recent = sorted(self.memories, key=lambda m: m.created, reverse=True)[:100]

        # Step 2: Generate focal points
        focal_points = generate_focal_points(recent, self.llm)

        # Step 3: For each focal point, retrieve & generate insights
        for question in focal_points:
            relevant_memories = self.retrieve_for_question(question, k=20)
            insights = generate_insights(question, relevant_memories, self.llm)

            # Step 4: Store each insight as a reflection
            for insight_text, evidence_ids in insights.items():
                self.store(
                    text=insight_text,
                    memory_type="reflection",
                    evidence=evidence_ids
                )
```

---

## Implementation Steps

### Step 1: Update Memory Class
```python
@dataclass
class Memory:
    id: int
    description: str
    created: datetime
    last_accessed: datetime
    importance: int
    type: str = "observation"  # or "reflection"
    evidence: List[int] = field(default_factory=list)
```

### Step 2: Add Focal Point Generation
```python
def generate_focal_points(memories: List[Memory], llm, n=3) -> List[str]:
    """Generate n focal point questions from recent memories."""
    statements = "\n".join([m.description for m in memories])

    prompt = f"""Statements:
{statements}

Given only the information above, what are {n} most salient high-level questions
we can answer about the subjects in the statements?

Output as a JSON list of strings:
["question 1", "question 2", "question 3"]
"""

    response = llm.generate(prompt)

    # Parse JSON list
    import json, re
    match = re.search(r'\[.*\]', response, re.DOTALL)
    if match:
        questions = json.loads(match.group())
        return questions[:n]

    # Fallback
    return [
        "What patterns do I notice in my daily routine?",
        "What am I passionate about?",
        "What relationships are important to me?"
    ]
```

### Step 3: Add Insight Generation
```python
def generate_insights(question: str, memories: List[Memory], llm, n=5) -> Dict[str, List[int]]:
    """Generate insights with evidence citations."""
    statements = "\n".join([f"{i}. {m.description}" for i, m in enumerate(memories)])

    prompt = f"""Statements:
{statements}

What {n} high-level insights can you infer from the above statements?
Format each as: insight (because of 1, 5, 3)

Example:
- I am dedicated to my work (because of 0, 2, 7)
- I follow a consistent schedule (because of 1, 4)
"""

    response = llm.generate(prompt)

    # Parse insights and evidence
    insights = {}
    for line in response.split('\n'):
        if '(because of' in line:
            # Extract insight text
            insight = line.split('(because of')[0].strip('- ').strip()

            # Extract evidence IDs
            evidence_str = line.split('(because of')[1].split(')')[0]
            evidence_ids = [int(x.strip()) for x in re.findall(r'\d+', evidence_str)]

            # Map back to memory IDs
            memory_ids = [memories[i].id for i in evidence_ids if i < len(memories)]

            insights[insight] = memory_ids

    return insights
```

### Step 4: Add Reflection Method to ScoredMemory
```python
def trigger_reflection(self):
    """Generate and store reflections."""
    # Get last 100 memories
    recent = sorted(self.memories, key=lambda m: m.created, reverse=True)[:100]

    if len(recent) < 10:
        return  # Not enough memories to reflect on

    # Generate focal points
    focal_points = generate_focal_points(recent, self.llm, n=3)

    for question in focal_points:
        # Retrieve relevant memories for this question
        # Use the question text as the query
        relevant = self._retrieve_for_reflection(question, recent, k=20)

        # Generate insights
        insights = generate_insights(question, relevant, self.llm, n=3)

        # Store each insight as a reflection
        for insight_text, evidence_ids in insights.items():
            # Reflections get high importance automatically
            importance = 9  # Could also LLM-score it

            memory = Memory(
                id=self.next_id,
                description=insight_text,
                created=datetime.now(),
                last_accessed=datetime.now(),
                importance=importance,
                type="reflection",
                evidence=evidence_ids
            )

            self.memories.append(memory)
            self.next_id += 1

            # Don't update counter for reflections (prevent infinite loop)

def _retrieve_for_reflection(self, query: str, memory_pool: List[Memory], k=20):
    """Retrieve memories relevant to a reflection query."""
    # For now, simple text matching
    # In Phase 3, we'll use embeddings for better relevance

    query_words = set(query.lower().split())
    scored = []

    for m in memory_pool:
        desc_words = set(m.description.lower().split())
        overlap = len(query_words & desc_words)
        score = overlap * m.importance
        scored.append((score, m))

    scored.sort(reverse=True, key=lambda x: x[0])
    return [m for score, m in scored[:k]]
```

### Step 5: Update Cognitive Loop
No changes needed! Reflections are just memories with `type="reflection"`. The retrieval system from Phase 1 already handles them.

---

## Files to Modify

### `openworld-agent/memory.py`
- Add `id` and `evidence` fields to Memory
- Add `importance_counter` and `importance_threshold` to ScoredMemory
- Add `trigger_reflection()` method
- Add `generate_focal_points()` and `generate_insights()` functions
- Update `store()` to decrement counter and check trigger

### `openworld-agent/llm.py`
No changes needed (unless we want to add batch generation)

### `openworld-agent/cognitive.py`
No changes needed (reflections are transparent to the decision loop)

---

## Expected Behavior Changes

### Before Phase 2:
Agent has 50 memories, all observations:
```
[1] "Woke up at 5:00"
[2] "Decision: Go to Shop to work"
[3] "Navigating to Shop"
...
[48] "Still working at computer"
[49] "Decision: Go home"
[50] "Navigating home"
```

Top 10 retrieved: mix of recent + important observations

### After Phase 2:
Agent has 60 memories (50 observations + 10 reflections):
```
Observations:
[1] "Woke up at 5:00"
[2] "Decision: Go to Shop to work"
...
[48] "Still working at computer"

Reflections (generated periodically):
[51] "I am dedicated to my work at the Shop" (type=reflection, importance=9)
[52] "I follow a consistent daily schedule" (type=reflection, importance=9)
[53] "I value punctuality" (type=reflection, importance=8)
```

Top 10 retrieved: **Reflections dominate** because they have high importance + recency

**Result:** The agent's prompt now includes self-aware insights:
```
RECENT MEMORIES:
- I am dedicated to my work at the Shop
- I follow a consistent daily schedule
- Went to Shop at 6:00
- Worked at computer for 8 hours
- I value punctuality
...
```

This fundamentally changes decision-making. At 16:00, instead of just seeing "worked at computer", the agent sees "I follow a consistent daily schedule" and reasons about what comes next in the schedule.

---

## Testing Plan

### Test 1: Reflection Trigger Works
**Setup:** Start agent at Home
**Action:** Let agent work a full day (generates ~30-50 memories)
**Check:** Print all memories with type="reflection"
**Success:** Agent generates 2-3 reflections during the day

### Test 2: Reflections Have High Importance
**Setup:** After Test 1
**Check:** Print importance scores of reflections vs observations
**Success:** Reflections score 8-10, observations average 4-6

### Test 3: Reflections Influence Decisions
**Setup:** Agent with reflections about work dedication
**Action:** Ask agent at 16:00 what it should do
**Check:** Does it reference its routine/schedule in decision?
**Success:** Agent's reasoning includes reflection-based insights

### Test 4: Evidence Citations Work
**Setup:** After reflection is generated
**Check:** Print a reflection's evidence list
**Success:** Evidence IDs point to real observations that support the insight

---

## Performance Considerations

### LLM Calls Added:
- **Focal points:** 1 call per reflection (generates 3 questions)
- **Insights:** 3 calls per reflection (1 per focal point, generates 3-5 insights each)
- **Total:** ~4 LLM calls per reflection

**Frequency:**
- Reflections happen 2-3 times per game day
- That's ~8-12 extra LLM calls per day
- Compared to Phase 1's ~50-100 calls per day for decisions + importance
- **Impact:** +10-20% more LLM calls

### Memory Growth:
- Each reflection adds 1 memory
- ~3 reflections/day × 7 days = ~21 reflections/week
- With max_memories=200, we can store ~6-7 game days before pruning

### Mitigation:
- Increase `importance_threshold` to 200 → fewer reflections
- Batch insight generation (ask for 10 insights in one call instead of 3+3+3)
- Prune low-importance observations more aggressively

---

## Integration with Phase 3 (Preview)

Phase 3 will add embeddings and relevance scoring. This will improve reflection in two ways:

1. **Better memory retrieval for reflection:** Instead of keyword matching in `_retrieve_for_reflection()`, we'll use cosine similarity between the question embedding and memory embeddings.

2. **Reflections benefit from relevance:** When retrieving memories for decisions, reflections that are *semantically relevant* to the current situation will surface, even if they're older.

---

## Rollback Plan

If Phase 2 breaks things:
1. Set `importance_threshold = 999999` (effectively disable reflections)
2. Filter out `type="reflection"` memories when retrieving
3. Easy toggle: `ENABLE_REFLECTION = False` flag in memory.py

---

## Key Insight

Reflection is what gives agents "personality" and "wisdom." Without it, agents are purely reactive. With it, they develop a sense of self:

- "I am a dedicated worker"
- "I value routine and punctuality"
- "I enjoy spending time at the computer"

These aren't just observations - they're conclusions the agent draws about itself. This is the foundation for coherent, believable long-term behavior.
