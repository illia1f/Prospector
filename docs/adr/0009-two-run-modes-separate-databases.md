# 0009. Two run modes with separate databases

Status: accepted
Date: 2026-11-21

## Context

I want setup to be one command on a machine that only has Docker. I also want to work on the code with the plain .NET
SDK. So there are two ways to run: Docker and local.

The obvious next idea is to mix them, for example the viewer in a container and the MCP server on my machine, both
on the same database file. That doesn't work. SQLite's WAL locking needs every process to share one kernel, and
Docker Desktop runs containers inside a VM. Across that boundary the locks don't hold, and the database can get
corrupted.

## Decision

- Each mode has its own database. Docker mode keeps it in a named volume, local mode in `data/prospector.db`.
- In Docker mode both the viewer and the MCP server run in containers on that volume. The MCP server is one
  short-lived container per agent session.
- Setup writes the agents' MCP config for the mode I picked, so an agent can't end up on the other mode's database.

The details and commands are in [Getting started](../guide/using/getting-started.md#docker-or-local).

## Why

- A corrupted database is the worst thing that can happen here. I'd rather have two databases that can't touch each
  other than one that mostly works.
- A container per agent session matches how agents talk to MCP servers anyway (stdin and stdout), and several
  sessions can run side by side.
- The volume has a fixed name, so it survives the repository being moved or cloned again.

## What I turned down

- **One database shared by host and containers** through a bind mount. This is the corruption case above.
- **Docker only.** Makes developing slower, since every change needs an image build.
- **Local only.** Then trying the tool means installing the .NET SDK first.

## What it costs

- Data doesn't follow me between modes. Switching means copying the file out of the volume by hand.
- `docker compose down` doesn't clean up the per-session containers, so there are teardown scripts just for that.
- Two modes means two paths through setup to keep working.
