# 0010. Agent config is generated from `.agents/`

Status: accepted
Date: 2026-11-21

## Context

I use two agents here, Claude Code and Codex. Each wants its own files in its own format: MCP servers, tool
approvals, skills. Written by hand that's every fact twice, and the copies will drift. With tool approvals a drift
is not cosmetic, because they are what keeps Clay tools that spend credits behind a prompt.

On top of that, the MCP server command depends on the run mode and on where the repository sits on disk, so it can't
be the same on every machine.

## Decision

`.agents/` is the committed source: skills and `permissions.json`. The list of MCP servers lives in the setup tool.
Setup generates each agent's own files from those. The generated files are gitignored and overwritten on every run.

Which file is written when is listed in [Agent config](../guide/developing/agent-config.md#what-setup-writes).

## Why

- One place to change an approval or a skill, and both agents get it.
- No machine paths or mode choices in git.
- Supporting a third agent means one more writer in the setup tool, not a third copy of everything.
- The generator is ordinary C# with tests. A wrong approval rule is the kind of bug I want a test for.

## What I turned down

- **Committing `.claude/` and `.codex/` configs.** Two copies to keep in sync, and the paths in them only fit my
  machine.
- **Supporting one agent.** I really do use both.
- **Symlinks from `.claude/skills` to `.agents/skills`.** Unreliable on Windows, and Claude Code needs the skill's
  frontmatter in its own file anyway. So setup writes small stub files that point at the real skill.

## What it costs

- Edit a generated file and the change is gone on the next setup run. People and agents both fall into this.
- After adding a skill or changing an approval, setup has to run again and the agents have to restart.
- The setup tool has to keep up with both agents' config formats, and those change.
