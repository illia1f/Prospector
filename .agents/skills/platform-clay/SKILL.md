---
name: platform-clay
description: Rules and reference for the Clay MCP server (people/company search, enrichment). Use whenever calling any mcp__clay__ tool or planning a Clay search.
---

# Using Clay

Source name for the `prospector` tools: `clay`. Pass it as `source`, spelled exactly like that.

Connection: the `clay` server, Clay's hosted MCP over HTTP with OAuth, written into the agent configs by setup (`docs/guide/developing/agent-config.md`). Harness guard: `.agents/permissions.json` enforces the cost tables below: the Free tools are on `allow`, every other tool on `ask`. Setup writes those lists into each agent's own config.
When Clay adds or reclassifies a tool, update both the table here and the lists in `permissions.json`, then re-run setup so the agents follow; a tool on neither list asks first in Codex and falls back to the permission mode in Claude Code.

## Hard rules
1. **Credits are money.** Search is expected to be free. Enrichment (email, phone, waterfall, anything "enrich" or "credits") costs Data Credits.
   - Before any credit-spending call, state `<n people> × <estimated credits each> = <total>` and wait for an explicit "yes" for that exact call.
   - If a tool's cost is unknown, assume it spends credits.
   - Never enrich during `/scout`. Enrich only people I have accepted.
   - After a credit-spending call, report credits used if the tool returns that.
2. **Read-only toward people.** Never send messages, connection requests, emails, or add anyone to sequences or campaigns, even if a tool offers it.
3. **Never write to Clay** (tables, workbooks, settings) unless I ask.
4. **LinkedIn is never automated.** Use only URLs or text I paste myself.

## Building a search
1. Translate the request into structured filters (a JSON object of strings or string arrays), not free text:
   ```json
   {"company":"monzo.com","locations":["london"],"seniority":["director","manager"],"titles":["engineering manager","head of backend"]}
   ```
   Use the company's domain for `company`: it is what `search-contacts` takes, and one spelling keeps one slice.
2. Pass these filters unchanged to the `prospector` tools. The server normalises and hashes them
   (`src/Prospector.Domain/Searches/SearchFilters.cs`), so the same slice resumes in any session. Never hash them yourself.
3. Build the Clay call from the same filters: `companyIdentifiers` = `[company]`; express titles, seniority and locations
   in `dslQuery` (syntax: the tool's schema).
4. Prefer narrow slices (one title family × one location) over broad searches. Broad searches return the same top results every time.

## Cursors
- Clay's cursor is the page's `taskId`: `load-more-search-results` takes it and returns the next page with a new `taskId`.
- Save it with `commit_search_page` (`cursorOut`) before doing anything else with the page. The server stores it verbatim;
  never construct or modify one.
- If Clay rejects a cursor (expired): run `search-contacts` again and commit with `restarted: true`. The server skips the
  people it already has.
- Never keep a cursor only in conversation.

## People identity
Send each person's `profileUrl` (the LinkedIn URL as Clay returns it) and `externalId` (Clay's id for the person); each
person needs at least one, and both is best. The server derives the dedupe key from them: the LinkedIn URL when there is
one, so the same person found on another source is not a new prospect; otherwise `clay:<externalId>`
(`docs/guide/developing/platforms.md`).

## Tool reference
Discovered 2026-11-18: 14 tools. The server publishes full input schemas at runtime (ToolSearch `+clay`); this section records only what the schemas don't: cost, paging, traps.
Cost source: [Clay MCP FAQ](https://university.clay.com/docs/mcp-troubleshooting-and-faqs). People/company search is free, Audiences queries use actions (not credits), and enrichment or Function runs use credits. "inferred" means Clay doesn't say; the label follows from what the tool does.

### Free (OK in `/scout`)
| Tool | Purpose | Key inputs | Paging | Cost |
|---|---|---|---|---|
| `search-contacts` | Find *types* of people at given companies | `companyIdentifiers[]` (domain or LinkedIn company URL, ≤10), `dslQuery` (`select from people …`), `companyTenure` (`current`/`past`/`current_or_past`) | 20 per page; `hasMore` + `taskId` → `load-more-search-results`. Max 100 results (5 pages) per search | free (FAQ) |
| `search-companies` | Find lists of companies by industry, size, location, tech, open jobs | `dslQuery` (`select from companies …`) | same as `search-contacts` | free (FAQ) |
| `load-more-search-results` | Next page of a `search-contacts` / `search-companies` result | `taskId` of the **current** page | Returns a new `taskId` + `hasMore`. Errors on `search-contacts-by-name` tasks | free (FAQ: search paginates via Load more) |
| `get-task-context` | Read a task's entities, enrichment values and states | `taskId`, `entityIds[]?`, `page?` | `page` (100 per page), direct tasks only | free (inferred: read-only) |
| `get-task` | Task status poller used by Clay's widget; prefer `get-task-context` | `taskId`, `page?` | `page` (100 per page), direct tasks only | free (inferred: read-only) |
| `list_subroutines` | List workspace Functions: id, entity type, required inputs | none | no | free (inferred: metadata) |
| `get-current-workspace` | Show which workspace this connection is pinned to | none | no | free (inferred: metadata) |

### Ask first (actions or unknown cost)
| Tool | Purpose | Key inputs | Paging | Cost |
|---|---|---|---|---|
| `search-contacts-by-name` | Look up specific named people at a company | `contactIdentifiers[]` of `{contactName, companyIdentifier}` | no | unknown → treat as credits. Its description says both "find and enrich" and "does NOT enrich" |
| `query-objects` | Natural-language query over own Audiences (CRM accounts, contacts, deals) | `query`, `audienceName?`, `onlyMine?`, `limit` (1–100, default 50), `offset` | `offset` / `limit` | actions, not credits (FAQ). Not useful without a CRM |
| `ask-question-about-accounts` | AI analysis of own Audiences accounts (contacts, opps, Gong, emails) | `accountIds[]` (1–10, from `query-objects`), `question` | no | unknown → treat as credits |

### Credits (hard rule 1: explicit "yes" per call)
| Tool | Purpose | Key inputs | Paging | Cost |
|---|---|---|---|---|
| `add-contact-data-points` | Enrich contacts in a task (`Email`, work history, thought leadership, `Custom`) | `taskId`, `dataPoints[]`, `entityIds[]?` | no; read results with `get-task-context` | credits. **Omitting `entityIds` enriches every contact in the task** |
| `add-company-data-points` | Enrich companies in a task (funding, tech stack, headcount, news, `Custom`, …) | `taskId`, `dataPoints[]`, `entityIds[]?` | no; read results with `get-task-context` | credits. Same `entityIds` trap |
| `run_subroutine` | Run a workspace Function on entities from an existing search | `subroutine_id`, `taskId`, `entityIds[]` **or** `fieldMapping {entityField: input}`, `inputs {}?` (one value for all entities) | no; read results with `get-task-context` | credits. `fieldMapping` without `entityIds` runs on all entities |
| `run_subroutine_direct` | Run a Function on literal values (LinkedIn URL, domain, …) | `subroutine_id`, `inputs[]` (1–1000 objects; keys = Function input names) | results paged via `get-task-context` (100 per page) | credits. N input sets = N runs (stated in schema) |

### Traps
- Every search page has its own `taskId`. That `taskId` is the cursor to persist (see Cursors). Clay doesn't document expiry.
- One search returns at most 100 results. To get more people, use more and narrower slices (Building a search, rule 4), not more pages.
- Search results carry only base fields (name, title, company, LinkedIn URL). Enrichment values appear only in `get-task-context`.
- Functions: take IDs and inputs from `list_subroutines` at call time; never hard-code them. All are enrichments, so all cost credits. `Work Email`, `Mobile Phone Number` and `Enrich Person and Find Contact Details` fetch contact details. `Find People at Company` is a paid copy of the free `search-contacts`; don't use it.
- `run_subroutine` `inputs` can carry values such as a Salesforce Campaign ID, so a Function may write to outside systems or campaigns (hard rules 2–3). Read what a Function does before proposing it.
