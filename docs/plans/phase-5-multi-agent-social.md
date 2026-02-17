# Phase 5: Multi-Agent + Social Behaviors

## Goal
Enable multiple agents to coexist in the same world, perceive each other, form relationships, have conversations, share information, and coordinate activities. Transform the simulation from a single-agent sandbox into a living social environment with emergent behaviors.

**Builds on:** All previous phases (memory, reflection, embeddings, planning)

**Enables:** Emergent social dynamics, information diffusion, relationships, coordinated activities

---

## The Vision: Emergent Social Behaviors

From the Stanford paper's Valentine's Day party example:
1. Isabella is given the seed intent: "Plan a Valentine's Day party 5-7pm on Feb 14"
2. Isabella invites customers when she sees them at the cafe
3. Maria (Isabella's friend) agrees to help decorate
4. Maria has a crush on Klaus (from her character description)
5. Maria invites Klaus to the party
6. On Feb 14 at 5pm, five agents show up and interact

**None of this was scripted** - it emerged from:
- Agents perceiving each other
- Deciding to initiate conversations
- Sharing information through dialogue
- Storing memories about relationships
- Acting on those memories later

This is what Phase 5 enables.

---

## Core Mechanisms

### 1. Agent Perception
Agents must be aware of other agents in their vicinity.

**C# Server responsibilities:**
- Track all agent positions
- Calculate which agents are within perception range of each other
- Send "nearby agents" in state message

**Python Agent responsibilities:**
- Receive list of nearby agents
- Store observations: "Saw {agent_name} {doing_action} at {location}"
- Use these observations for decision-making

### 2. Conversation Initiation
When two agents are near each other, decide whether to start a conversation.

**Decision factors:**
- Relationship (friends more likely to chat than strangers)
- Current activity (working = less likely, idle = more likely)
- Recent interactions (just talked = less likely)
- Relevance (if one agent has info relevant to the other)

### 3. Dialogue Generation
Generate realistic back-and-forth conversations.

**Process:**
1. Agent A decides to talk to Agent B
2. Retrieve memories about B ("What do I know about them?")
3. Summarize relationship ("B is my friend/coworker/stranger")
4. Generate opening utterance based on context
5. B perceives the utterance, retrieves memories about A, generates response
6. Conversation continues until one agent decides to end it
7. Both agents store the conversation as memories

### 4. Relationship Memory
Track and evolve relationships over time.

**Mechanism:**
- Memories about other agents are tagged with their name
- Retrieval query: "What is my relationship with {name}?" pulls relevant memories
- LLM summarizes: "Close friend", "Coworker", "Stranger I just met"
- Relationships influence behavior (more likely to help friends, share info with them)

### 5. Information Diffusion
Knowledge spreads through conversations.

**Example:**
- Sam tells Tom: "I'm running for mayor"
- Tom stores: "Sam is running for mayor"
- Later, Tom tells John: "Did you hear Sam is running?"
- John stores: "Sam is running for mayor" (heard from Tom)
- Information spreads through the network

### 6. Coordination
Agents work together toward shared goals.

**Example:**
- Isabella: "Can you help me decorate for the party?"
- Maria: "Sure!" → Maria updates her plan to include decorating
- Both agents coordinate timing and location
- Shared goal emerges from conversation

---

## Data Structures

### Agent Representation (C# Server)
```csharp
public class Agent {
    public int Id { get; set; }
    public string Name { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public string CurrentAction { get; set; }
    public string CurrentBuilding { get; set; }
}

public class Globals {
    public static List<Agent> AllAgents = new List<Agent>();
}
```

### State Message Update (C# Server)
```csharp
public class StateMessage {
    // ... existing fields ...

    [JsonPropertyName("nearby_agents")]
    public List<AgentInfo> NearbyAgents { get; set; }
}

public class AgentInfo {
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("action")]
    public string Action { get; set; }

    [JsonPropertyName("building")]
    public string Building { get; set; }
}
```

### Conversation State (Python)
```python
@dataclass
class Conversation:
    agent_a: str  # Name of first agent
    agent_b: str  # Name of second agent
    utterances: List[Tuple[str, str]]  # [(speaker, text), ...]
    started: datetime
    ended: datetime = None
    active: bool = True

class ConversationManager:
    def __init__(self):
        self.active_conversations = {}  # {(agent_a, agent_b): Conversation}
        self.conversation_history = []

    def start_conversation(self, agent_a, agent_b):
        """Initiate a new conversation."""
        key = tuple(sorted([agent_a, agent_b]))
        self.active_conversations[key] = Conversation(
            agent_a=agent_a,
            agent_b=agent_b,
            utterances=[],
            started=datetime.now(),
            active=True
        )

    def add_utterance(self, agent_a, agent_b, speaker, text):
        """Add an utterance to an active conversation."""
        key = tuple(sorted([agent_a, agent_b]))
        if key in self.active_conversations:
            self.active_conversations[key].utterances.append((speaker, text))

    def end_conversation(self, agent_a, agent_b):
        """End a conversation and archive it."""
        key = tuple(sorted([agent_a, agent_b]))
        if key in self.active_conversations:
            conv = self.active_conversations.pop(key)
            conv.ended = datetime.now()
            conv.active = False
            self.conversation_history.append(conv)
            return conv
```

---

## Implementation Steps

### Step 1: Multi-Agent C# Server

```csharp
// Program.cs - Initialize multiple agents

static void Main(string[] args) {
    // ... existing setup ...

    // Create multiple agents
    var agent1 = new Agent(1, "Alex", 13, 7);  // Starts at Home
    var agent2 = new Agent(2, "Jordan", 27, 6);  // Starts at Shop

    Globals.AllAgents.Add(agent1);
    Globals.AllAgents.Add(agent2);

    // ... game loop handles all agents ...
}

// Protocol.cs - Add nearby agents to state
public static StateMessage CreateStateMessage(int tick, Agent currentAgent, World world, WorldTime time) {
    var state = new StateMessage {
        // ... existing fields ...
    };

    // Find nearby agents (within 10 tile radius)
    state.NearbyAgents = new List<AgentInfo>();
    foreach (var other in Globals.AllAgents) {
        if (other.Id == currentAgent.Id) continue;

        int distance = Math.Abs(other.X - currentAgent.X) + Math.Abs(other.Y - currentAgent.Y);
        if (distance <= 10) {
            state.NearbyAgents.Add(new AgentInfo {
                Id = other.Id,
                Name = other.Name,
                X = other.X,
                Y = other.Y,
                Action = other.CurrentAction,
                Building = other.CurrentBuilding
            });
        }
    }

    return state;
}
```

### Step 2: Agent Perception (Python)

```python
# cognitive.py

def run(self):
    while self.running:
        state = self.client.request_state()

        # Perceive nearby agents (NEW)
        nearby_agents = state.get('nearby_agents', [])
        for agent_info in nearby_agents:
            self._perceive_agent(agent_info)

        # ... rest of cognitive loop ...

def _perceive_agent(self, agent_info):
    """Store observation of another agent."""
    name = agent_info['name']
    action = agent_info['action']
    building = agent_info.get('building', 'outside')

    observation = f"Saw {name} {action}"
    if building:
        observation += f" at {building}"

    self.memory.store(observation, memory_type="observation")
```

### Step 3: Decide Whether to Converse

```python
# conversation.py

def should_initiate_conversation(agent_name, other_agent_name, memory, llm):
    """Decide if agent should start a conversation with another agent."""

    # Retrieve memories about the other agent
    query = f"What is my relationship with {other_agent_name}?"
    memories = memory.retrieve(k=10, query=query)

    prompt = f"""Agent: {agent_name}
Current situation: You see {other_agent_name} nearby.

Memories about {other_agent_name}:
{chr(10).join(['- ' + m for m in memories])}

Should you initiate a conversation with {other_agent_name}?
Consider:
- Your relationship with them
- What you're currently doing
- Whether you have something to discuss
- When you last talked

Respond with JSON:
{{"should_talk": true/false, "reason": "brief explanation"}}
"""

    response = llm.generate(prompt)

    # Parse decision
    import json, re
    match = re.search(r'\{.*\}', response, re.DOTALL)
    if match:
        decision = json.loads(match.group())
        return decision.get('should_talk', False), decision.get('reason', '')

    return False, "Could not decide"
```

### Step 4: Generate Dialogue

```python
def generate_conversation(agent_a_name, agent_b_name, memory_a, memory_b, llm, max_turns=8):
    """Generate a conversation between two agents."""

    conversation = []

    # Summarize what each agent knows about the other
    summary_a = summarize_relationship(agent_a_name, agent_b_name, memory_a, llm)
    summary_b = summarize_relationship(agent_b_name, agent_a_name, memory_b, llm)

    # Generate opening utterance from Agent A
    utterance_a = generate_utterance(
        speaker=agent_a_name,
        listener=agent_b_name,
        relationship_summary=summary_a,
        conversation_so_far=[],
        memory=memory_a,
        llm=llm,
        is_opening=True
    )

    conversation.append((agent_a_name, utterance_a))

    # Continue conversation turn-by-turn
    current_speaker = agent_b_name
    current_listener = agent_a_name
    current_memory = memory_b
    current_summary = summary_b

    for turn in range(max_turns):
        # Generate response
        utterance, should_end = generate_utterance(
            speaker=current_speaker,
            listener=current_listener,
            relationship_summary=current_summary,
            conversation_so_far=conversation,
            memory=current_memory,
            llm=llm,
            is_opening=False
        )

        conversation.append((current_speaker, utterance))

        if should_end:
            break

        # Swap roles
        current_speaker, current_listener = current_listener, current_speaker
        current_memory = memory_a if current_speaker == agent_a_name else memory_b
        current_summary = summary_a if current_speaker == agent_a_name else summary_b

    return conversation


def summarize_relationship(agent_name, other_name, memory, llm):
    """Summarize the relationship between two agents."""
    query = f"What is my relationship with {other_name}?"
    memories = memory.retrieve(k=15, query=query)

    prompt = f"""Agent: {agent_name}

Memories about {other_name}:
{chr(10).join(['- ' + m for m in memories])}

Summarize your relationship with {other_name} in 1-2 sentences.
"""

    response = llm.generate(prompt)
    return response.strip()


def generate_utterance(speaker, listener, relationship_summary, conversation_so_far, memory, llm, is_opening=False):
    """Generate one utterance in a conversation."""

    # Format conversation history
    conv_history = ""
    if conversation_so_far:
        conv_history = "Conversation so far:\n"
        for name, text in conversation_so_far[-4:]:  # Last 4 utterances
            conv_history += f"{name}: {text}\n"

    # Retrieve relevant memories
    if conversation_so_far:
        last_utterance = conversation_so_far[-1][1]
        query = f"{listener} said: {last_utterance}"
    else:
        query = f"Talking with {listener}"

    memories = memory.retrieve(k=10, query=query)
    memory_context = '\n'.join(['- ' + m for m in memories[:5]])

    prompt = f"""You are {speaker}.

Relationship with {listener}: {relationship_summary}

Relevant memories:
{memory_context}

{conv_history}

{"What do you say to start the conversation?" if is_opening else f"How do you respond to {listener}?"}

Also, should the conversation end after this? (yes/no)

Respond with JSON:
{{"utterance": "your words here", "end_conversation": false}}
"""

    response = llm.generate(prompt)

    # Parse response
    import json, re
    match = re.search(r'\{.*\}', response, re.DOTALL)
    if match:
        data = json.loads(match.group())
        return data.get('utterance', ''), data.get('end_conversation', False)

    return response.strip(), False
```

### Step 5: Store Conversation as Memory

```python
def store_conversation(agent_name, other_name, conversation, memory):
    """Store conversation summary and individual utterances as memories."""

    # Store summary
    summary = f"Had a conversation with {other_name}"
    memory.store(summary, memory_type="observation")

    # Store key utterances (not all of them, to avoid memory spam)
    if len(conversation) <= 4:
        # Short conversation, store all
        for speaker, text in conversation:
            if speaker == agent_name:
                memory.store(f"I said to {other_name}: {text}", memory_type="observation")
            else:
                memory.store(f"{other_name} said: {text}", memory_type="observation")
    else:
        # Long conversation, store first, last, and middle
        for i in [0, len(conversation)//2, -1]:
            speaker, text = conversation[i]
            if speaker == agent_name:
                memory.store(f"I said to {other_name}: {text}", memory_type="observation")
            else:
                memory.store(f"{other_name} said: {text}", memory_type="observation")
```

### Step 6: Integrate into Cognitive Loop

```python
# cognitive.py

def run(self):
    conversation_manager = ConversationManager()

    while self.running:
        state = self.client.request_state()

        # Check for nearby agents
        nearby_agents = state.get('nearby_agents', [])

        for agent_info in nearby_agents:
            other_name = agent_info['name']

            # Check if already in conversation with this agent
            key = tuple(sorted([self.agent_name, other_name]))
            if key in conversation_manager.active_conversations:
                continue

            # Decide whether to initiate conversation
            should_talk, reason = should_initiate_conversation(
                self.agent_name, other_name, self.memory, self.brain.llm
            )

            if should_talk:
                # Start conversation (simplified - in real impl, coordinate with other agent)
                self._log("CONVERSATION", f"Initiating conversation with {other_name}: {reason}")

                # For now, just store the intent
                self.memory.store(f"Talked with {other_name} about: {reason}")

        # ... rest of cognitive loop ...
```

---

## Files to Modify

### C# Server:
- **`OpenWorld/Agent.cs`** - Add Name, Id properties
- **`OpenWorld/Globals.cs`** - Add AllAgents list
- **`OpenWorld/Protocol.cs`** - Add NearbyAgents to state message
- **`OpenWorld/Program.cs`** - Initialize multiple agents, manage all in loop

### Python Agent:
- **New:** `openworld-agent/conversation.py` - All conversation logic
- **`openworld-agent/cognitive.py`** - Add agent perception, conversation initiation
- **`openworld-agent/memory.py`** - Tag memories with agent names for relationship retrieval

---

## Testing Plan

### Test 1: Agent Perception
**Setup:** Start 2 agents, Alex at Home, Jordan at Shop
**Action:** Move Alex toward Shop
**Check:** When Alex is within 10 tiles of Jordan, does Jordan appear in `nearby_agents`?
**Success:** Jordan appears when close, disappears when far

### Test 2: Relationship Memory
**Setup:** Agent has memories about another agent
**Action:** Query "What is my relationship with Jordan?"
**Check:** Relevant memories retrieved?
**Success:** Memories about Jordan rank higher than random memories

### Test 3: Conversation Decision
**Setup:** Two agents meet for first time
**Action:** Should they talk?
**Check:** Decision makes sense based on context
**Success:** Agents don't spam conversations, but do talk when appropriate

### Test 4: Dialogue Generation
**Setup:** Two agents initiate conversation
**Action:** Generate 4-turn conversation
**Check:** Does conversation sound natural? Does it end gracefully?
**Success:** Realistic back-and-forth, natural ending

### Test 5: Information Diffusion
**Setup:** Agent A knows "Sam is running for mayor", talks to Agent B
**Action:** After conversation, check Agent B's memory
**Check:** Does B now know Sam is running?
**Success:** Knowledge transferred through conversation

---

## Performance Considerations

### LLM Calls Added:
For each conversation:
- 1 call: Should we talk?
- 2 calls: Summarize relationships (one per agent)
- 4-8 calls: Generate utterances (turn-by-turn)
- **Total:** ~7-11 LLM calls per conversation

**Frequency:**
- With good conversation gating, agents might have 2-3 conversations per day
- That's ~20-30 extra LLM calls per agent per day

**Mitigation:**
- Don't check for conversation every tick - only when movement changes
- Conversation cooldown - can't talk to same agent twice within N minutes
- Batch utterance generation

### Multi-Agent Scaling:
- 2 agents: manageable
- 5 agents: starts to get expensive (10 possible pairs)
- 25 agents: prohibitive without batching

**Approach for this phase:**
- Start with 2 agents (proof of concept)
- Optimize before scaling to 5+

---

## Emergent Behaviors to Expect

With all 5 phases implemented, you should see:

### Information Spread:
- Agent A learns something new
- Tells Agent B during conversation
- B stores it and tells Agent C
- Information propagates through the network

### Relationship Formation:
- Agents meet as strangers
- Have multiple conversations
- Build memories about each other
- Become friends/coworkers/etc.

### Coordinated Activities:
- Agent A: "Want to meet at the cafe at 3pm?"
- Agent B: "Sure!" → updates plan
- Both show up at 3pm
- Emergent coordination without scripting

### Routine Recognition:
- Agents work same shift daily
- See each other every day
- Form routine: "I see Jordan at work every morning"
- Reflection: "Jordan and I are coworkers"

---

## Integration with Previous Phases

Phase 5 leverages everything:

**Phase 1 (Importance):**
- Conversations scored high importance (8-9)
- Relationship memories scored high
- Ensures social info isn't lost

**Phase 2 (Reflection):**
- Agents reflect on relationships: "Jordan is my close friend"
- Reflect on social patterns: "I often talk to people at the cafe"

**Phase 3 (Relevance):**
- Retrieve memories about specific agents
- Find relevant conversation topics

**Phase 4 (Planning):**
- Plans can include social activities: "Meet Jordan at 3pm"
- Conversations can alter plans

---

## Simplified Version (Phase 5a)

If full conversations are too complex to start, begin with:

**Phase 5a: Basic Multi-Agent Awareness**
- Multiple agents in world
- Agents perceive each other
- Store observations: "Saw Jordan at Shop"
- Retrieve memories about other agents
- No conversations yet, just awareness

Then later:

**Phase 5b: Full Conversations**
- Add conversation initiation logic
- Add dialogue generation
- Add information sharing

---

## Key Insight

Phase 5 is where the simulation becomes truly **alive**. A single agent following a routine is interesting. Multiple agents forming relationships, sharing gossip, coordinating activities, and developing social dynamics is **magical**.

This is the Stanford paper's core contribution - not the technical architecture (which we're replicating), but showing that simple mechanisms (perceive, remember, retrieve, reflect, plan, converse) create genuinely believable social behavior when combined.

The Valentine's Day party wasn't scripted - it emerged from agents acting on their memories and plans. That's the goal.
