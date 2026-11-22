# 0002. SQLite in one file, WAL mode

Status: accepted
Date: 2026-11-21

> The reasons below were written down after the fact. Fix them if they don't match what I actually had in mind.

## Context

This is a personal tool with one user. The data is small: people, prospects, jobs, applications. But two processes
touch it at the same time, because an agent can be saving search pages through the MCP server while I'm triaging in
the web viewer.

## Decision

One SQLite file, opened in WAL mode by both apps. Where it lives and how to move it is in
[Data and backups](../guide/using/data-and-backups.md).

## Why

- Nothing to install or keep running. Clone, run setup, done.
- A backup is a file copy, so it's cheap enough to take one before every migration.
- The data is personal (it's about me and other people). A file in a gitignored folder is easy to reason about: I
  know exactly where it is and who can read it.
- WAL lets the viewer read while the MCP server writes, which is the only concurrency I actually have.

## What I turned down

- **Postgres or another server database.** It solves problems I don't have (many writers, network access) and adds one
  I'd rather not have (a service to run just to look at my own job search).
- **JSON or markdown files.** Fine until two agents save the same page at once. I want unique keys and transactions.

## What it costs

- One writer at a time. That's fine at this size. It would hurt with a lot of agents writing in parallel.
- WAL locking only works when every process is on the same machine and kernel. This is the reason for
  [0009](0009-two-run-modes-separate-databases.md).
- No remote access. If I ever want this on my phone, this decision is the first one to revisit.
