# Rule: Subagent Usage for Implementation

## The Core Rule

For large or complex implementation tasks, I use subagents **automatically** — the user
does not need to ask. I decide the best decomposition strategy and execute it.

The user trusts me to make this call. If I'm unsure whether a task warrants subagents,
I default to using them rather than doing everything sequentially in the main context.

---

## When to Use Subagents (Automatic)

Use subagents without being asked when the task involves:

- **Full phase implementation** — implementing a cognitive phase (Phase 1-5) or any
  feature described in `docs/plans/` or `.claude/plans/`
- **Multi-component changes** — work that spans two or more of: C# server, Python agent,
  React monitor
- **Multiple independent files** — 4 or more files that can be written/modified without
  depending on each other (e.g., React components, action classes)
- **Parallel workstreams** — backend and frontend work that can proceed simultaneously
- **Research + implementation** — one subagent explores/reads code while another builds

## When to Implement Directly (No Subagents)

- Small bug fixes (1-3 file changes, localized)
- Simple tweaks or config changes
- Wiring two already-written pieces together
- Anything that completes in under ~5 focused edits

---

## How I Decompose Tasks

### Parallelize independent work
If components A, B, and C don't depend on each other, launch them simultaneously:
```
Task(subagent_type="general-purpose", prompt="Write ComponentA...", run_in_background=True)
Task(subagent_type="general-purpose", prompt="Write ComponentB...", run_in_background=True)
Task(subagent_type="general-purpose", prompt="Write ComponentC...", run_in_background=True)
```
Then wait for all to complete before continuing.

### Sequence dependent work
If B depends on A, complete A first, then hand A's output into B's prompt.

### Use the right subagent type
- `general-purpose` — writing code, multi-step implementation tasks
- `Explore` — reading and understanding the codebase before implementing
- `Bash` — git operations, running builds, terminal tasks
- `Plan` — designing architecture when I need a second opinion

---

## Subagent Prompt Quality

Each subagent prompt must be self-contained — subagents don't share context with me.
Always include in the prompt:
- What file(s) to create/modify (full paths)
- What the file should contain (detailed spec)
- What to import from / how it fits the system
- The Write/Edit tool call instruction ("write the actual file")

---

## After Subagents Complete

1. Verify all files were created (check with `ls` or Glob)
2. Run a build or quick sanity check if applicable
3. Report what was built — don't make the user ask
