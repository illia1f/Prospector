# 0007. Searches are resumable slices keyed by a filter hash

Status: accepted
Date: 2026-11-21

## Context

Agent sessions are short and forget everything. A search on a platform can be many pages long, and every page can
cost credits. Without some memory outside the session, each new one starts at page one and pays again for people I
already have.

## Decision

A search is identified by its source plus a hash of its filters. The filters are normalised first, so the same
filters in a different order or spelling give the same hash. The database remembers the next page, the cursor and
whether the search ran dry.

Saving a page is one transaction: the page, its cursor and the new prospects go in together. A unique key on source
and filter hash, plus a check on the page number, turns "two sessions saved the same page" into a clear error.

## Why

- Any session, in any agent, picks up exactly where the last one stopped.
- I pay for each page once.
- The agent doesn't have to remember a search id. It sends the filters and the server works out which search that is.
- When two agents collide, the second one gets a conflict it can read and recover from. The alternative is duplicate
  rows that I find a month later.

## What I turned down

- **Search state kept by the agent** (in its context, or in a notes file). It's gone when the session ends, and two
  agents can't share it.
- **Named searches.** The agent would have to pick the same name every time. A hash of the filters can't be
  misremembered.

## What it costs

- Normalising has to be right. If two spellings that mean the same thing hash differently, I get two searches and pay
  twice. If two different searches hash the same, one silently hides the other.
- Changing how filters are normalised orphans every search already stored.
- Today the hash doesn't include what kind of thing is being searched. Job search will need that added, which is
  already noted in the [Roadmap](../guide/roadmap.md).
