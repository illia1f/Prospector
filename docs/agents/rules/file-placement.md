# File Placement: Agent Zone vs Human Docs

> `docs/agents/` is the **agent zone**: all markdown that exists to drive or record agent work. Documentation meant for people lives **outside** it.

## Decision test

Ask: **who is the primary reader, and why does this file exist?**

| The file exists to... | Goes in |
|---|---|
| Instruct agents (rules, conventions) | `docs/agents/rules/` |
| Drive agent work (design spec, implementation plan) | `docs/agents/specs/`, `docs/agents/plans/` |
| Record agent work (investigation, codebase map, review findings, handoff notes) | `docs/agents/research/` |
| Hold throwaway working notes | `docs/agents/scratch/` (gitignored) |
| Serve as project documentation people read (overview, setup, architecture, user guides) | `docs/guide/` (**not** `agents/`) or root `README.md` |
| Record a decision and why it was made (ADR) | `docs/adr/` |

- **The audience decides, not the author.** A README an agent writes is human docs. A rule guide a human edits is still agent zone.
- **Unsure?** Ask the user. Don't guess.

## Layout

```
README.md                  human: project entry point
docs/
  agents/                  AGENT ZONE
    rules/                 curated rules agents follow (linked from AGENTS.md)
    specs/                 design specs: what and why
    plans/                 implementation plans: step-by-step how
    research/              investigations, codebase maps, reviews, findings
    scratch/               throwaway notes (gitignored, may vanish)
  guide/                   HUMAN ZONE: project docs people read; README.md is the index, by task
    using/                 running and using the app (setup, daily workflow, data, troubleshooting)
    developing/            changing the app (architecture, schema, MCP tools, platforms, UI rules, agent config)
  adr/                     HUMAN ZONE: decision records, one per decision; README.md is the index
```

- Create a subfolder the first time it's needed. Don't pre-create empty ones.
- A new *kind* of artifact needs a new sibling folder. Add it to this layout in the same change (this file is the single source for the layout).

## Naming

| Folder | Pattern | Example |
|---|---|---|
| `rules/` | `<kebab-topic>.md` (living docs, no date) | `file-placement.md` |
| `specs/`, `plans/`, `research/` | `YYYY-MM-DD-<kebab-topic>.md` | `2026-11-18-job-import.md` |
| `scratch/` | anything | — |
| `adr/` | `NNNN-<kebab-title>.md` (next free number; never renumber) | `0004-mcp-server-only-stores.md` |

## Artifact header

Every file in `specs/`, `plans/`, and `research/` starts with:

```markdown
# <Title>

Status: draft | active | done | superseded by [<file>](<relative-path>)
Date: YYYY-MM-DD
```

Update `Status` when the work finishes. Keep finished artifacts as history; mark them `done` or `superseded` instead of deleting them.

## Rules

1. **Agent artifacts never go** in the repo root, directly under `docs/` (including `docs/superpowers/`), or in human-zone folders.
2. **Human docs never go** inside `docs/agents/`.
3. **Promote knowledge instead of copying it.** Artifacts go stale. When one contains knowledge people need long-term (an architecture decision, setup steps), write it into the human docs and link to it from the artifact. One home per fact (see [single-source-of-truth.md](single-source-of-truth.md)).
4. **Human docs don't depend on agent artifacts.** Never link human docs to `scratch/`, and avoid linking them to plans or specs. Promote the content instead.
5. **`rules/` is curated.** Edit it only when the user asks. Otherwise propose the change in your summary.

## Tool and plugin defaults

This layout **overrides** default output paths of skills and plugins:

| Default | Use instead |
|---|---|
| superpowers `brainstorming` → `docs/superpowers/specs/YYYY-MM-DD-<topic>-design.md` | `docs/agents/specs/YYYY-MM-DD-<topic>.md` |
| superpowers `writing-plans` → `docs/superpowers/plans/YYYY-MM-DD-<feature>.md` | `docs/agents/plans/YYYY-MM-DD-<feature>.md` |
| Any other skill that saves a markdown report | Matching agent-zone folder (usually `research/`) |
| Creating a skill (e.g. `skill-creator`) → `.claude/skills/<name>/` | `.agents/skills/<name>/`, then re-run setup so Claude Code gets a stub that references it |

Tool-managed state (`.claude/`, `.codex/`, plugin data such as `.claude/forge/`) stays where the tool requires. This rule covers markdown you author.

**Skills** live only in `.agents/skills/` (committed; Codex reads it directly). `.claude/skills/` holds stubs that setup generates (frontmatter plus an `@` reference to the source) and git ignores: a skill created there is invisible to Codex and never committed. Never edit a stub; edit the source. See [agent-config.md](../../guide/developing/agent-config.md).
