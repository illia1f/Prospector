# 0001. Clean layers, dependencies point inward

Status: accepted
Date: 2026-11-21

> The reasons below were written down after the fact. Fix them if they don't match what I actually had in mind.

## Context

Prospector has two front doors onto the same data: an MCP server for agents and a web viewer for me. Both need the
same operations (save a search page, list prospects, score one) and the same rules.

## Decision

Four layers, each its own project: Domain, Application, Infrastructure, and then the two hosts (Mcp and Web) on top.
Dependencies only point inward. The project map is in [Architecture](../guide/developing/architecture.md).

## Why

- Two hosts share every use case. If the logic sat inside MCP tools or Razor pages, I'd end up writing it twice.
- The rules that matter (when is a search exhausted, how is a person identified) can be tested with no database and no
  server running.
- Most of the code here is written by agents. Hard project boundaries are a rule the compiler checks for me. "Please
  keep logic out of the UI" in a doc is not.

## What I turned down

- **One project.** Faster to start, but nothing stops a page from talking to EF directly, and sooner or later one will.
- **Vertical slices.** Nice when features are independent. Here the features are small and the two hosts are the real
  split, so slices would mostly cut across the thing I want to share.

## What it costs

- More files for a small feature: a use case, an interface, an implementation, two DI lines.
- Some DTO mapping that feels pointless while the app is this small.
