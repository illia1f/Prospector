---
name: scout
description: Find and evaluate people worth contacting for my job search on a search platform (Clay by default), and collect their profile links. Use when I run /scout or ask to find people at a company or for a role.
argument-hint: "<who> --company <name> [--source <platform>] [--job <id>] [--rubric <name>] [--pages <n>]"
---

# /scout

Request: $ARGUMENTS

## Source
The source is the platform to search: `--source` in lowercase, default `clay`. Load the `platform-<source>` skill first; its hard
rules apply throughout, and the steps below name its sections. If that skill does not exist, stop and tell me: a platform
needs its skill before it can be searched (`docs/guide/developing/platforms.md`).
Pass the source name that skill states as `source` to `get_search_state` and `commit_search_page`.

## Where state lives
Everything (search slices, pages, cursors, prospects, scores) lives in the Prospector database behind the `prospector` MCP server.
Never keep a cursor or a list of seen people in the conversation or in files. If the `prospector` tools are missing,
stop and tell me to approve the server with `/mcp`; don't fall back to files.

| Need | Tool |
|---|---|
| People I already know at a company | `find_people` |
| Where a slice stopped: next page, cursor, exhausted or not | `get_search_state` |
| Save a fetched page and its new prospects | `commit_search_page` |
| Prospects waiting for a score | `list_prospects` |
| Store a score | `evaluate_prospect` |

The server normalises filters, derives profile keys, skips people already known and decides when a slice is exhausted.
Don't redo any of that here.

## Rubric
The rubric is `.agents/skills/scout/rubrics/<name>.md`, where `<name>` is `--rubric`, default `default`. It is mine: who I
want to reach, how to score them, and what a search defaults to. This skill holds none of that; read it from the rubric.

Rubrics are personal, so git ignores them; the committed template is `rubrics/default.example.md`. Before step 1:
- The rubric file is missing: stop. Tell me to run setup, which copies the template to `default.md`, or to copy the
  template myself for another name.
- It still has a `TODO(you)` line: stop and list those lines for me to fill in.

## Steps
1. **Parse** the request into structured filters (source skill → "Building a search"). Show me the filters and the slice
   you will run. If the company or titles are ambiguous, ask once.
   - A filter the request leaves unset: apply the rubric's "Search defaults" section, and say which defaults you applied.
   - The rubric has no "Search defaults" section, or it does not cover that filter: leave the filter unset, and tell me.
2. **Warm contacts:** `find_people` with the company. List anyone found before searching: people I know beat cold contacts.
3. **Resume check:** `get_search_state` with the source and the filters.
   - `canRun: false`: the slice is exhausted until `recheckAfter`. Suggest untried adjacent slices (other title families,
     other locations, and whatever the rubric's "Search defaults" say to try next) and stop.
   - Otherwise continue at `nextPageNo`, using `cursorOut` as the cursor (missing means first page).
4. **Fetch one page from the source**, free tools only (source skill → "Cursors" and "Tool reference"):
   - no cursor: the source's first-page search
   - cursor: the source's next-page call with that cursor. If the source rejects it, run the first-page search again
     and set `restarted: true` in the next step.
5. **Commit the page immediately**, before evaluating anyone: `commit_search_page` with
   - the same source and filters, `pageNo` = `nextPageNo`
   - `cursorIn`: the cursor used for this page (null for a first page)
   - `cursorOut`: the cursor the source returned for the next page, or null when it has no more pages
   - `restarted`, and `targetJobId` from `--job`
   - every person on the page: `name, title, company, location, profileUrl, externalId` (source skill → "People identity")

   A conflict or "expected page N" error means another session saved this page first: go back to step 3.
6. **Evaluate:** `list_prospects` with `statuses: ["New"]`. Dispatch a `general-purpose` subagent with `model: sonnet`.
   Its prompt is the text below the line in [references/evaluator.md](references/evaluator.md), followed by those
   prospects (one JSON object per line), the rubric path and the target context (company, role, job id). Call `evaluate_prospect` for each line it returns.
7. **Report the page:** `returned / new / top 3 (score + one-line reason)`. Ask "next page?" unless `--pages` was given.
8. **Stop** when `commit_search_page` returns `status: "Exhausted"`, when `--pages` is reached, or when I say so.
9. **Finish** with a summary in chat: pages fetched, people returned, new prospects, the top 5 with profile links, and
   suggested next slices. Remind me to triage them in the web viewer (`dotnet run --project src/Prospector.Web`).

## Never
- accept, reject or snooze prospects: those are my decisions, made in the web viewer (no tool exists for them)
- enrich, message, or connect (source skill hard rules)
