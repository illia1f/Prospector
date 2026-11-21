# 0011. Blazor Server viewer, localhost only, no login

Status: accepted
Date: 2026-11-21

> The reasons below were written down after the fact. Fix them if they don't match what I actually had in mind.

## Context

I need a screen to triage what agents found and to keep jobs and applications up to date. One user, on my own
machine. The backend is already C#.

## Decision

The viewer is a Blazor Server app with MudBlazor. Pages call the use cases directly, with no HTTP API in between. It
listens on localhost only and has no login.

## Why

- One language and one process. A page injects a use case and calls it. No API layer, no client-side copies of DTOs,
  no second build.
- MudBlazor gives tables, dialogs and a theme out of the box, so the time goes into the triage flow and not into CSS.
- Blazor Server's weak spots (it needs a live connection, and holds memory per user) don't matter with one user on
  localhost.
- No login because there's nobody else. Binding to localhost is the access control.

## What I turned down

- **A SPA (React or similar) with a JSON API.** Two codebases and a contract between them, for one user.
- **Blazor WebAssembly.** It still needs an API, because the browser can't open the SQLite file.
- **No UI, just agents and a database browser.** Then accept and reject would have to happen through agents, which
  [0008](0008-agents-propose-i-decide.md) rules out.

## What it costs

- **It must never be reachable from the network as it is.** There's no login, and the database holds personal data
  about other people. Opening it up means adding authentication first, and that needs its own decision.
- There's no API for anything else to use. A phone app or a browser extension would need one built.
- The UI is tied to MudBlazor, and its major versions do break things.
