# 0008. Agents propose, I decide

Status: accepted
Date: 2026-11-21

## Context

Agents are good at finding a lot of people and scoring them against a rubric. But who ends up in my network is a
personal call, and it's the one part of this whole thing I actually want to do myself.

## Decision

The MCP server has no tools to accept, reject or snooze a prospect. Agents can save prospects and score them. Only
the web viewer can turn a prospect into a person.

The tools are simply not there. It isn't a permission setting that could be switched on.

## Why

- A tool that doesn't exist can't be called by mistake, and can't be talked into by a prompt hidden in somebody's
  profile text. Agents read a lot of text I didn't write.
- It keeps the scores honest. If agents could accept their own picks, I'd stop looking at them.
- It gives the viewer a clear job (triage) and the agents a clear job (discovery).

## What I turned down

- **Accept and reject tools behind an "always ask" permission.** That depends on each agent's permission setup being
  right, on every machine. Leaving the tool out depends on nothing.
- **Auto-accept above some score.** Tempting. But the rubric is something I'm still tuning, and a wrong auto-accept
  ends with me messaging the wrong person.

## What it costs

- I have to open the viewer and go through the queue. Nothing moves forward while I don't.
- No "accept everything from this search" shortcut for agents, even when I'd be fine with it. If that starts to hurt,
  the fix is a bulk action in the viewer, not an MCP tool.
