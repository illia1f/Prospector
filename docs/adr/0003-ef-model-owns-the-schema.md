# 0003. The EF Core model owns the schema

Status: accepted
Date: 2026-11-21

## Context

The schema will keep changing while the project grows (job search is next and already needs new columns). I need one
place that says what the database looks like, and a way to change it that I can't get half-right.

## Decision

The EF Core model is the only source of the schema: the entities plus their configurations. Everything else comes
from it.

- Schema changes go through EF migrations.
- `db/schema.sql` is generated from the migrations so the schema can be read without running anything. Nobody edits
  it by hand.
- Either app migrates the database when it starts, and takes a backup copy first.
- A test fails when the model changed but no migration was added.

The steps are in [Database schema](../guide/developing/database-schema.md#changing-the-schema).

## Why

- One place to change. Hand-written SQL next to C# entities is two descriptions of the same thing, and they drift.
- Migrating on startup means there's no "did you run the migration?" step to forget. For a tool with one user that's
  the right trade.
- The backup makes a bad migration an annoyance and not a disaster. The data took real time (and Clay credits) to
  collect.
- The test catches the most common mistake before it reaches a real database.

## What I turned down

- **Hand-written SQL scripts as the source.** More control, but then the entities have to be kept in sync by hand.
- **Migrating as a separate manual step.** Safer for a team with a production database. Here it's just friction.

## What it costs

- `db/schema.sql` has to be regenerated after every migration. It's one command, but it's easy to forget and nothing
  checks it yet.
- Startup does a bit more work, and two apps starting together rely on EF's migration lock.
