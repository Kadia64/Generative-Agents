# Future Improvements for OpenWorld AI Agent

Ideas and enhancements to implement in future sessions.

---

## Priority 1: Movement & Traversal

### Sprint Action ("move N steps")
**Problem:** Agent moves 1 tile at a time, with 5-10s thinking between each. Crossing the 100-tile map takes forever.

**Solution:** Add a "sprint" action that moves multiple steps at once.

```
Current:  Think → step → Think → step → Think → step  (30 sec, 3 tiles)
Sprint:   Think → "sprint right 10" → execute → Think  (10 sec, up to 10 tiles)
```

**Implementation:**
- C# side: New action `sprint` with params `{direction, steps}`
- Execute steps rapidly, stop if wall hit
- Return how many steps actually moved
- Python side: Add to available actions in prompt
- LLM decides when to sprint vs careful movement

**When to use:**
- Large open spaces with no obstacles
- Agent detects it's been going in circles
- No items visible in current view

---

## Priority 2: Memory Systems

### RAG-Based Memory
**Problem:** Agent has no long-term memory. Forgets where it's been, what it's seen.

**Solution:** Store observations in a vector database, retrieve relevant memories.

**Components:**
1. **Memory Store** - Save observations with embeddings
   - Position visited
   - What was seen (items, walls, open space)
   - Timestamp / move number

2. **Retrieval** - Query relevant memories before deciding
   - "What do I remember about the area to my east?"
   - "Where did I last see an item?"
   - "Have I been here before?"

3. **Injection** - Add retrieved memories to prompt

**Tech options:**
- ChromaDB (local, simple)
- FAISS (fast, lightweight)
- SQLite + manual similarity (no dependencies)

### Simple Breadcrumb Trail
**Problem:** Agent revisits same areas repeatedly.

**Solution:** Track visited positions, penalize revisiting.

```python
visited = set()  # (x, y) positions
visited_recently = deque(maxlen=50)  # Last 50 positions

# In prompt:
"You have already visited these nearby positions: (5,5), (5,6), (6,6)
Prefer moving to unexplored areas."
```

---

## Priority 3: Exploration Intelligence

### Mental Map Building
**Problem:** Agent doesn't build understanding of world layout.

**Solution:** Maintain a discovered map that grows over time.

```python
discovered_map = {}  # (x,y) -> tile_type
landmarks = []  # Notable locations (items, rooms, dead ends)

# Share summary with LLM:
"Known landmarks:
- Item at (14, 5) - inside a room
- Large open area from (20,0) to (50,15)
- Dead end corridor at (45, 6)"
```

### Boredom/Stuck Detection
**Problem:** Agent doesn't recognize when it's stuck in a loop.

**Solution:** Track exploration progress, trigger different behavior.

```python
tiles_discovered_last_20_moves = calculate()

if tiles_discovered_last_20_moves < 3:
    # Stuck in a loop!
    prompt += """
    !! EXPLORATION STALLED !!
    You've barely discovered any new areas in 20 moves.
    Consider: Sprint in a random direction, or backtrack to last intersection.
    """
```

---

## Priority 4: Goal System

### Item Collection Goal
**Problem:** Agent wanders aimlessly.

**Solution:** Give explicit goals with progress tracking.

```
CURRENT GOAL: Find and collect items
Progress: 2/10 items collected
Last item found: move #45 at position (14, 5)
Moves since last item: 67

Hints:
- You haven't explored the eastern part of the map
- Try moving right for extended distance
```

### Waypoint Navigation
**Problem:** Agent can't navigate to known locations.

**Solution:** Simple pathfinding to remembered locations.

```python
# Agent remembers seeing an item at (75, 7)
# Calculate rough direction
target = (75, 7)
current = (30, 5)
dx = target[0] - current[0]  # +45 (east)
dy = target[1] - current[1]  # +2 (south)

# Suggest to LLM:
"Known item location: (75, 7)
Direction: East-Southeast
Distance: ~45 tiles
Suggested: Sprint right, then adjust south"
```

---

## Priority 5: Multi-Agent

### Agent Communication
**Problem:** Single agent is limited.

**Solution:** Multiple agents that can communicate.

**Implementation:**
- Each agent on separate TCP connection
- Agents visible to each other in grid (use different symbols: @, &, %)
- New action: `speak` with message param
- Messages delivered to nearby agents in their state

**Use cases:**
- Divide and conquer exploration
- Share discovered locations
- Coordinate to solve puzzles

---

## Implementation Order

1. **Sprint action** - Biggest impact, relatively simple
2. **Breadcrumb trail** - Simple memory, helps with loops
3. **Boredom detection** - Trigger sprints when stuck
4. **Mental map** - More complex but powerful
5. **RAG memory** - Requires vector DB setup
6. **Multi-agent** - Major feature, save for later

---

## Notes

- Current model: llama3.2:latest (local, ~5-10s per decision)
- Faster model = more viable multi-step planning
- GPU acceleration would enable real-time feel

---

---

## Priority 6: Multi-Provider Support

### API Model Testing
**Goal:** Swap between local and API models to compare performance.

**Providers to support:**
- Ollama (current)
- OpenAI (GPT-4o, GPT-4o-mini, o1)
- Anthropic (Claude Sonnet, Opus)
- Google (Gemini)

**Usage:**
```bash
python main.py --ai --provider ollama --model llama3.2
python main.py --ai --provider openai --model gpt-4o
python main.py --ai --provider anthropic --model claude-sonnet-4-20250514
```

**Compare:**
- Speed (local ~5-10s vs API ~0.5s)
- Decision quality
- Cost per move
- Personality/behavior differences

---

*Created: Session 2024-02-04*
*Status: Ideas captured, not yet implemented*
