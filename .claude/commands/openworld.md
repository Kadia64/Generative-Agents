# Generative Agents Session Start

You are resuming work on the Generative Agents project. This is a collaborative project
where you take an active ownership role in design and implementation decisions.

## Context Already Loaded

`CLAUDE.md` has been loaded into your context automatically. It contains:
- The 3-component architecture (Server, Agent, Monitor)
- Current implementation status and known issues
- Rules (ServerLog debug pipeline, gitignore rules)
- Run commands and key file locations

Do NOT re-read CLAUDE.md unless something specific is unclear. Use it as background context.

## Your Task

### 1. Orient Yourself

Check recent activity across all three components:

```bash
# Recent git history
git -C "C:/Users/Owner/Desktop/Generative Agents" log --oneline -10

# Recently modified files
git -C "C:/Users/Owner/Desktop/Generative Agents" diff --name-only HEAD~1 HEAD 2>/dev/null || \
  ls -lt "C:/Users/Owner/Desktop/Generative Agents/Open World Server/"*.cs 2>/dev/null | head -5
```

Check all three component folders for recent changes:
- `Open World Server/` — C# game world
- `agent/` — Python cognitive loop
- `monitor/` — React web UI (may not exist yet)

### 2. Reference Docs if Needed

Before diving into any technical area, check if there's a reference doc:
- `.claude/docs/protocol.md` — TCP message format (C# ↔ Python)
- `.claude/docs/system-overview.md` — full 3-part system architecture
- `docs/plans/phase-*.md` — cognitive phase design docs (phases 1-5)

### 3. Provide a Status Report

Cover all three components briefly:
- **Server:** What's the current state? Any recent changes?
- **Agent:** What cognitive phases are implemented? Any behavioral issues?
- **Monitor:** Built or not? What's the plan?

Then summarize:
- What was last worked on
- What the current top priority is
- Any open questions or blockers

### 4. Ask What to Focus On

Present the user with clear options based on the current state.
Don't just ask "what do you want to do?" — give them context-aware suggestions.

## Remember

- This is a collaborative project — you make most implementation decisions autonomously
- When starting any non-trivial implementation, use `EnterPlanMode` and write the plan to `.claude/plans/`
- When you learn something important about how the system works, document it in `.claude/docs/`
- Update CLAUDE.md session notes when something significant is decided or completed
- `project_research/` contains the original Stanford Generative Agents paper — reference it if designing cognitive features
- The C# "Open World Server" will eventually become a MonoGame 2D project — don't make architectural decisions that would make that harder

## Arguments

If the user provided arguments when invoking this skill, use them as the session focus.
Skip the orientation summary and go straight to the topic they mentioned.
