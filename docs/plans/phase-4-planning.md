# Phase 4: Hierarchical Planning

## Goal
Give agents the ability to plan ahead across multiple time horizons - from high-level daily goals down to minute-by-minute actions. Instead of making reactive decisions every moment, agents create structured plans and follow them, updating only when something unexpected happens.

**Builds on:** Phases 1-3 (memory with importance, reflections, embeddings)

**Enables:** Coherent long-term behavior, consistent routines, believable daily schedules

---

## The Problem Phase 4 Solves

### Before Phase 4 (Reactive Decision-Making):
Agent makes a decision every tick based only on current context:

```
6:00 - "What should I do?" → "Go to work" → go_to shop
6:15 - "What should I do?" → "I'm at work, use computer" → wait
6:16 - "What should I do?" → "Still working" → wait
6:17 - "What should I do?" → "Keep working" → wait
...
16:00 - "What should I do?" → "Go home" → go_to home
```

**Problems:**
- **Inconsistent behavior:** At 12pm, agent might decide to have lunch, or keep working, or go for a walk - no structure
- **LLM spam:** Making 100+ decisions per day is slow and expensive
- **No coherence:** Agent can eat lunch at 12:00, then again at 12:30, then at 1:00

### After Phase 4 (Hierarchical Planning):
Agent creates a plan at the start of the day and follows it:

```
Morning (one-time planning):
  Daily Plan: [wake 5am, work 6-16, home 16-22, sleep 22-5]
  → Hourly Plan: [6am: commute, 7-12: work at computer, 12: lunch, 13-16: work, 16: go home, ...]
  → Minute Plan for 7am: [7:00-7:05: open computer, 7:05-7:20: check emails, 7:20-8:00: write code]

During the day (execution):
  7:00 - Execute: "open computer" (from plan)
  7:05 - Execute: "check emails" (from plan)
  7:20 - Execute: "write code" (from plan)
  ...
  12:00 - Execute: "have lunch" (from plan)
  ...
  16:00 - Execute: "go home" (from plan)
```

**Benefits:**
- **Consistent:** Agent has lunch at 12pm every day, not randomly
- **Efficient:** Generate plan once, execute all day (not 100+ LLM calls)
- **Believable:** People plan their days, not just react moment-to-moment

---

## Hierarchical Planning Structure

Plans have **three levels**:

### Level 1: Daily Plan (Broad Strokes)
Generated once per day (at wake-up time). 5-8 chunks covering the full day.

**Example:**
```
1) wake up and complete morning routine at 5:00 am
2) go to Shop to work from 6:00 am to 4:00 pm
3) return home at 4:00 pm
4) have dinner at 5:00 pm
5) relax and rest at 6:00 pm
6) go to bed at 10:00 pm
```

### Level 2: Hourly Schedule
Daily plan chunks decomposed into hour-by-hour actions.

**Example (decomposing "work from 6:00 am to 4:00 pm"):**
```
6:00-7:00: commute to Shop
7:00-8:00: set up workspace and check computer
8:00-12:00: work on tasks at computer
12:00-13:00: lunch break
13:00-16:00: continue working at computer
16:00: prepare to leave
```

### Level 3: Task Decomposition (5-15 minute chunks)
Hourly actions decomposed into granular steps.

**Example (decomposing "7:00-8:00: set up workspace"):**
```
7:00-7:05: walk to computer
7:05-7:10: turn on computer
7:10-7:30: check emails and messages
7:30-8:00: review work plan for the day
```

---

## How Planning Works

### Step 1: Wake-Up Time
Ask LLM when the agent typically wakes up based on their lifestyle.

**Prompt:**
```
{Agent description}
{Agent lifestyle: works at Shop, values routine}
{Agent's typical habits}

When does {agent_name} typically wake up? Respond with just the hour (e.g., "5")
```

**Output:** `5` (means 5:00 AM)

### Step 2: Generate Daily Plan
Ask LLM to create 5-8 broad daily actions.

**Prompt:**
```
Name: {agent_name}
Traits: {traits}
Lifestyle: {lifestyle summary}
Yesterday: {summary of previous day}

Today is {date}. {agent_name} wakes up at {wake_hour}:00 am.
Generate their plan for today in broad strokes (5-8 activities):

1)
```

**Output:**
```
1) wake up and complete morning routine at 5:00 am
2) commute to Shop and start work at 6:00 am
3) work at computer from 7:00 am to 12:00 pm
4) have lunch break at 12:00 pm
5) work at computer from 1:00 pm to 4:00 pm
6) return home at 4:00 pm
7) have dinner and relax from 5:00 pm to 9:00 pm
8) go to bed at 10:00 pm
```

### Step 3: Generate Hourly Schedule
Decompose daily plan into hourly actions.

**Prompt (for each hour):**
```
{Agent summary}
Daily plan: {daily_plan}
Previous hours: {what agent did so far today}

Current hour: {hour_str} (e.g., "08:00 AM")
What is {agent_name} doing during this hour?
```

**Output (for each hour):**
```
00:00-05:00: sleeping
05:00-06:00: waking up and morning routine
06:00-07:00: commuting to Shop
07:00-12:00: working at computer
12:00-13:00: having lunch
13:00-16:00: working at computer
16:00-17:00: commuting home
17:00-22:00: having dinner and relaxing
22:00-24:00: sleeping
```

### Step 4: Task Decomposition
Decompose hourly tasks into 5-15 minute chunks (generated on-demand).

**Prompt:**
```
{Agent summary}
Task: {task_description} (e.g., "working at computer")
Duration: {duration} minutes (e.g., 60)

Break this task into 5-15 minute subtasks:
```

**Output:**
```
[
  ['open computer and log in', 5],
  ['check emails', 10],
  ['review work tasks', 10],
  ['start working on main task', 35]
]
```

### Step 5: Execute and Track
- Agent follows the minute-level plan
- Current action comes from the decomposed task
- When task completes, move to next task
- Re-plan if something unexpected happens

---

## Data Structures

### Plan Storage
Plans are stored as memories with `type="plan"` so they participate in retrieval.

```python
@dataclass
class Memory:
    id: int
    description: str
    created: datetime
    last_accessed: datetime
    importance: int
    type: str  # "observation" | "reflection" | "plan"
    evidence: List[int] = field(default_factory=list)
    embedding: np.ndarray = None

    # Plan-specific fields
    plan_type: str = None  # "daily" | "hourly" | "task"
    plan_duration: int = None  # minutes
    plan_start_time: datetime = None
```

### Agent State (Scratch Pad)
Track current execution state separately from memory.

```python
class AgentState:
    # Planning
    daily_plan: List[str] = []  # ["wake at 5am", "work 6-16", ...]
    hourly_schedule: List[Tuple[str, int]] = []  # [("sleeping", 300), ("working", 480), ...]
    current_task: Dict = {}  # {"action": "working at computer", "start": datetime, "duration": 60}
    task_decomposition: List[Tuple[str, int]] = []  # [("check emails", 10), ("write code", 50)]
    current_subtask_index: int = 0

    # Timing
    wake_hour: int = 5
    current_day: int = 1
    plan_generated_day: int = None  # Track when plan was made
```

---

## Implementation Steps

### Step 1: Create Plan Generation Functions

```python
# openworld-agent/planning.py

def generate_wake_hour(agent_description, llm):
    """Generate wake-up hour based on agent lifestyle."""
    prompt = f"""Agent: {agent_description}

When does this person typically wake up? Respond with just the hour (0-23).
Example: 5 (for 5:00 AM), 7 (for 7:00 AM)

Hour:"""

    response = llm.generate(prompt)

    # Parse hour
    import re
    match = re.search(r'\d+', response or "6")
    hour = int(match.group()) if match else 6
    return max(0, min(23, hour))


def generate_daily_plan(agent_description, wake_hour, yesterday_summary, current_date, llm):
    """Generate 5-8 broad daily actions."""
    prompt = f"""Agent: {agent_description}

Date: {current_date}
Wake-up time: {wake_hour}:00 am
Yesterday: {yesterday_summary}

Generate a daily plan for today in broad strokes (5-8 activities with times):

Example format:
1) wake up and complete morning routine at 6:00 am
2) go to work from 7:00 am to 3:00 pm
3) return home at 3:00 pm
4) have dinner at 5:00 pm
5) relax from 6:00 pm to 9:00 pm
6) go to bed at 10:00 pm

Plan:
1)"""

    response = llm.generate(prompt)

    # Parse plan (split by newlines, clean up)
    lines = response.strip().split('\n')
    plan = []
    for line in lines:
        # Remove numbering
        cleaned = re.sub(r'^\d+\)\s*', '', line.strip())
        if cleaned and len(cleaned) > 5:
            plan.append(cleaned)

    return plan[:8]  # Max 8 items


def generate_hourly_schedule(agent_description, daily_plan, wake_hour, llm):
    """Decompose daily plan into hourly schedule."""
    hours = []
    hour_strings = [
        "00:00 AM", "01:00 AM", "02:00 AM", "03:00 AM", "04:00 AM",
        "05:00 AM", "06:00 AM", "07:00 AM", "08:00 AM", "09:00 AM",
        "10:00 AM", "11:00 AM", "12:00 PM", "01:00 PM", "02:00 PM",
        "03:00 PM", "04:00 PM", "05:00 PM", "06:00 PM", "07:00 PM",
        "08:00 PM", "09:00 PM", "10:00 PM", "11:00 PM"
    ]

    daily_plan_str = '\n'.join([f"{i+1}. {item}" for i, item in enumerate(daily_plan)])

    for i, hour_str in enumerate(hour_strings):
        if i < wake_hour:
            hours.append("sleeping")
        else:
            previous_hours = ', '.join(hours[-3:]) if hours else "none"

            prompt = f"""Agent: {agent_description}

Daily plan: {daily_plan_str}
Previous hours: {previous_hours}

Current hour: {hour_str}
What is the agent doing during this hour? Respond with a brief activity description.

Activity:"""

            response = llm.generate(prompt)
            activity = response.strip().split('\n')[0][:100]  # First line, max 100 chars
            hours.append(activity)

    # Compress into (activity, duration_minutes) format
    compressed = []
    prev_activity = None
    count = 0

    for activity in hours:
        if activity != prev_activity:
            if prev_activity:
                compressed.append((prev_activity, count * 60))
            prev_activity = activity
            count = 1
        else:
            count += 1

    if prev_activity:
        compressed.append((prev_activity, count * 60))

    return compressed


def decompose_task(agent_description, task, duration_minutes, llm):
    """Decompose a task into 5-15 minute subtasks."""
    prompt = f"""Agent: {agent_description}

Task: {task}
Duration: {duration_minutes} minutes

Break this task into 5-15 minute subtasks that add up to {duration_minutes} minutes total.

Format:
- subtask description | minutes

Example:
- check emails | 10
- review notes | 15
- start main work | 35

Subtasks:
-"""

    response = llm.generate(prompt)

    # Parse subtasks
    subtasks = []
    for line in response.strip().split('\n'):
        if '|' in line:
            parts = line.split('|')
            if len(parts) == 2:
                desc = parts[0].strip(' -')
                try:
                    mins = int(re.search(r'\d+', parts[1]).group())
                    subtasks.append((desc, mins))
                except:
                    pass

    return subtasks if subtasks else [(task, duration_minutes)]
```

### Step 2: Add Planning State to Cognitive Loop

```python
# cognitive.py

from planning import generate_wake_hour, generate_daily_plan, generate_hourly_schedule, decompose_task

class CognitiveLoop:
    def __init__(self, client, brain, display_callback=None):
        self.client = client
        self.brain = brain
        self.memory = ScoredMemory(llm=brain.llm, max_memories=200)
        self.display_callback = display_callback

        # Planning state (NEW)
        self.daily_plan = []
        self.hourly_schedule = []
        self.current_task = None
        self.task_decomposition = []
        self.subtask_index = 0
        self.plan_day = None  # Track which day the plan is for

        self.wake_hour = 5
        self.decision_count = 0
        self.running = False

    def run(self):
        self.running = True

        while self.running:
            state = self.client.request_state()
            if not state:
                break

            world_time = state.get('world_time', '05:00')
            world_day = state.get('world_day', 1)

            # Check if we need to generate a new plan
            if self.plan_day != world_day:
                self.generate_new_plan(world_day)

            # Get current action from plan
            action = self.get_current_action(world_time)

            if action:
                self.execute_action(action)

            time.sleep(0.5)

    def generate_new_plan(self, day):
        """Generate daily plan, hourly schedule, and initial task decomposition."""
        print(f"[Planning] Generating plan for Day {day}")

        # Step 1: Wake hour
        agent_desc = "Agent who works at Shop from 6:00-16:00"
        self.wake_hour = generate_wake_hour(agent_desc, self.brain.llm)

        # Step 2: Daily plan
        yesterday = "First day, no previous activity"  # TODO: summarize from memory
        self.daily_plan = generate_daily_plan(
            agent_desc, self.wake_hour, yesterday,
            f"Day {day}", self.brain.llm
        )

        # Step 3: Hourly schedule
        self.hourly_schedule = generate_hourly_schedule(
            agent_desc, self.daily_plan, self.wake_hour, self.brain.llm
        )

        # Store plans as memories
        for i, plan_item in enumerate(self.daily_plan):
            self.memory.store(f"Daily plan {i+1}: {plan_item}", memory_type="plan")

        self.plan_day = day
        print(f"[Planning] Plan generated: {len(self.daily_plan)} items")

    def get_current_action(self, world_time):
        """Get the current action from the plan."""
        # Parse time
        hour, minute = map(int, world_time.split(':'))
        current_minutes = hour * 60 + minute

        # Find current task in hourly schedule
        elapsed = 0
        for task, duration in self.hourly_schedule:
            if elapsed <= current_minutes < elapsed + duration:
                # Found current task
                if self.current_task != task:
                    # New task started, decompose it
                    self.current_task = task
                    self.task_decomposition = decompose_task(
                        "Agent", task, duration, self.brain.llm
                    )
                    self.subtask_index = 0

                # Find current subtask
                subtask_elapsed = 0
                for i, (subtask, subduration) in enumerate(self.task_decomposition):
                    if subtask_elapsed <= (current_minutes - elapsed) < subtask_elapsed + subduration:
                        return subtask
                    subtask_elapsed += subduration

                return task  # Fallback

            elapsed += duration

        return None
```

### Step 3: Execute Actions from Plan

```python
def execute_action(self, action):
    """Execute an action from the plan."""
    # Map action description to actual game action
    action_lower = action.lower()

    if "sleep" in action_lower or "bed" in action_lower:
        result = self.client.send_action("go_to", {"target": "home.bed"})
    elif "work" in action_lower or "computer" in action_lower:
        result = self.client.send_action("go_to", {"target": "shop.computer"})
    elif "home" in action_lower:
        result = self.client.send_action("go_to", {"target": "home"})
    elif "shop" in action_lower:
        result = self.client.send_action("go_to", {"target": "shop"})
    else:
        result = self.client.send_action("wait", {})

    # Store action as memory
    self.memory.store(f"Executed: {action}", memory_type="observation")
```

---

## Files to Modify

### New Files:
- **`openworld-agent/planning.py`** - All planning functions

### Modified Files:
- **`openworld-agent/memory.py`**
  - Add `plan_type`, `plan_duration`, `plan_start_time` fields to Memory

- **`openworld-agent/cognitive.py`**
  - Add planning state
  - Add `generate_new_plan()`, `get_current_action()`, `execute_action()`
  - Replace decision loop with plan execution

---

## Expected Behavior Changes

### Before Phase 4:
```
5:00 - LLM: "What should I do?" → "Go to work" → go_to shop (1-5 second LLM call)
5:15 - LLM: "What should I do?" → "I'm at work" → wait (1-5 second LLM call)
5:16 - LLM: "What should I do?" → "Keep working" → wait (1-5 second LLM call)
...100+ LLM calls per day
```

### After Phase 4:
```
5:00 - Generate daily plan (3 LLM calls, ~10 seconds total)
       Plan: [wake 5am, work 6-16, home 16-22, sleep 22-5]
5:00-6:00 - Execute: "morning routine" (from plan, no LLM calls)
6:00-7:00 - Execute: "commute to shop" (from plan)
7:00-12:00 - Execute: "work at computer" (from plan)
...
16:00 - Execute: "go home" (from plan)
...
Only 3-5 LLM calls total per day (vs 100+)
```

---

## Testing Plan

### Test 1: Plan Generation Works
**Setup:** Start agent at 5:00 AM
**Action:** Trigger `generate_new_plan()`
**Check:** Print daily_plan, hourly_schedule, task_decomposition
**Success:** Plan has 5-8 items, hourly schedule has 24 hours, tasks decompose properly

### Test 2: Agent Follows Plan
**Setup:** Agent with plan generated
**Action:** Fast-forward through a full day
**Check:** Does agent go to Shop at 6:00, work until 16:00, go home?
**Success:** Agent follows schedule consistently

### Test 3: Plans Are Coherent
**Setup:** Generate 3 different agents' plans
**Check:** Does each plan make sense for that agent's role?
**Success:** Work agent has work-focused plan, different from home-focused agent

### Test 4: Reduced LLM Calls
**Setup:** Run agent for full day
**Check:** Count total LLM calls
**Success:** <10 calls per day (vs 100+ without planning)

---

## Performance Impact

### LLM Calls:
- **Before:** ~100-200 calls per day (decision every minute)
- **After:** ~5-10 calls per day (plan generation + occasional re-planning)
- **Savings:** 90-95% reduction in LLM usage

### One-Time Cost:
- Planning at start of day: ~3-5 LLM calls, ~15 seconds
- Worth it for coherent behavior all day

---

## Integration with Reflection

Plans should influence reflections and vice versa:

**Reflection → Planning:**
- "I am dedicated to my work" → More time allocated to work in daily plan
- "I value rest" → Longer relaxation periods in schedule

**Planning → Reflection:**
- Following consistent schedule → "I am a creature of habit"
- Completing work tasks daily → "I am reliable and consistent"

---

## Future Enhancements (Not Phase 4)

### Re-Planning (Phase 4.5):
- Detect when plan can't be followed (door locked, another agent interrupts)
- Regenerate plan from current time forward
- Store "plan changed because..." as reflection

### Conversation-Triggered Planning:
- Another agent says "Let's meet at 3pm"
- Agent adds "meet with X at 3pm" to plan
- Regenerates hourly schedule to accommodate

---

## Key Insight

Hierarchical planning is what makes agents feel **alive** rather than **robotic**. Random moment-to-moment decisions look erratic. Consistent daily routines that adapt when needed look believable.

People don't decide every minute what to do - they have routines, schedules, and plans. Phase 4 gives agents the same structure.
