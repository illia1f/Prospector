# Platform extensibility

Status: done
Date: 2026-11-20

## Goal

Adding a platform (a place agents search for people, jobs or companies) must not require editing the domain.
Today LinkedIn and Clay are hardcoded in the domain, the use cases, the MCP tool contract and the `scout` skill.

Success: a new people source works with **zero server code** (one skill plus one setup entry), and a platform whose
profile URLs identify people adds **one class and one DI line**.

## Constraints (from the user)

- The `prospector` MCP server only stores and searches the local database. It never calls a platform.
- Agents fetch from platforms through each platform's own MCP server, guided by skills.
- Jobs and companies will get platform search later. Automation such as data sync will be added later as extensions.

## Concepts

One concept, **platform**, identified by a slug (`clay`, `linkedin`, `github`). A platform can play two roles:

| Role | Meaning | Today |
|---|---|---|
| Source | Agents run searches there. Owns filters, cursors and its own record ids. | `clay` |
| Identity host | A person's profile lives there; its URL identifies the person on every source. | `linkedin` |

A platform can be both (GitHub would be). The current code mixes the roles inside `ProfileKey.From(profileUrl, clayId)`.

A **platform pack** is everything needed to add a platform. It is the unit of extension ("plugin"):

| Part | Needed when | Where |
|---|---|---|
| Skill `platform-<slug>` | always | `.agents/skills/platform-<slug>/SKILL.md` |
| MCP server entry and tool cost policy | the platform has an MCP server | `tools/Prospector.AgentSetup/Servers/ServerCatalog.cs`, `.agents/permissions.json` |
| Name and icon in the web viewer | optional | `src/Prospector.Web/Theme/PlatformStyle.cs` |
| Profile identifier class | the platform is an identity host | `src/Prospector.Application/Platforms/<Name>/` |

Later automation (sync, enrichment, job import) is added the same way: a workflow skill that reads a platform through
its MCP server and writes through `prospector` tools. The server gains tools only when the database needs a new
operation, never a platform connector.

## Design

### Domain

- **`PlatformId`** (new, `Domain/Platforms/`): value object for the slug. Lowercases and trims; accepts `[a-z0-9-]+`.
  Used for `Search.Source`, `Prospect.Source` and the platform part of a key. Stored as text, so no column changes.
- **`ProfileKey`** becomes platform-neutral: `ProfileKey.Create(PlatformId platform, string id)`, stored as
  `platform:id` exactly as today. `Parse` validates the shape (`<slug>:<non-empty id>`) instead of a prefix whitelist.
  `From` and `TryFromLinkedInUrl` are removed. Stored keys stay valid: **no data migration**.
- **`SearchSources`** is deleted. The source arrives as data.
- **`ProspectProfile.ClayId` / `Prospect.ClayId`** are renamed `ExternalId`: the record's id on the source it came from.

### Application

- **`IProfileIdentifier`** (`Application/Platforms/`): `ProfileKey? TryIdentify(Uri profileUrl)`. One implementation per
  identity host. Pure string logic, no I/O, so implementations live in Application.
- **`LinkedInProfileIdentifier`** (`Application/Platforms/LinkedIn/`): today's URL rules, moved unchanged
  (`/in/<slug>`, lowercased, any `linkedin.com` host).
- **`ProfileKeyResolver`**: `Resolve(PlatformId source, string? profileUrl, string? externalId)`.
  1. Parse the URL once (adding `https://` when the scheme is missing) and ask each identifier; first match wins.
  2. Otherwise `source:externalId`.
  3. Otherwise a `DomainException`: the person needs a recognised profile URL or an external id.
- **`DiscoveredPerson.ClayId`** becomes `ExternalId`.
- **`CommitSearchPageCommand`** and **`GetSearchState`** take the source instead of using a constant.

Result: the same LinkedIn person found on two sources resolves to one key and one prospect. The same filters on two
sources are two separate searches (the `Source + FiltersHash` unique index already guarantees this).

### MCP contract (breaking)

`get_search_state` and `commit_search_page` gain a required `source` parameter. `results[].clayId` becomes
`externalId`. Descriptions stop naming Clay and LinkedIn. `docs/guide/mcp-server.md` is updated.

### Database

`Prospects.ClayId` becomes `ExternalId`. The database had not been used yet, so `InitialCreate` was regenerated with
the new column name instead of adding a rename migration; existing databases are deleted and recreated.

### Skills

- **`scout`** becomes source-neutral: `--source <slug>` (default `clay`) picks the pack; it loads `platform-<slug>` and
  takes fetch, cursor and identity steps from it. Its own steps keep only the flow (state, fetch, commit, evaluate).
- **`platform-<slug>` contract**: every pack skill has these sections, which `scout` refers to by name:
  `Hard rules`, `Building a search`, `Cursors`, `People identity`, `Tool reference`. `platform-clay` already has them;
  only `People identity` changes (`externalId`, and `source: "clay"`).

### Human docs

- New `docs/guide/platforms.md`: the concepts above and the "add a platform" checklist. This is the
  long-term home of that knowledge; this spec is history once done.
- `architecture.md`: replace the "Profile keys" bullet with a link to it. `README.md`: Clay becomes an example.

## Error handling

- Invalid source slug, or a person with neither a recognised URL nor an external id: `DomainException`, surfaced by
  `ToolErrors` as today.
- An unknown source is **not** an error: any valid slug starts a search. A registry of allowed sources would bring back
  a code edit per platform. Typos are prevented by the pack skill stating its slug once.
- A source that is also an identity host must send profile URLs, so its keys come from the identifier and not from
  the `source:externalId` fallback. The pack skill states this under `People identity`.

## Testing

- `ProfileKey`: create, parse, round-trip, rejected shapes; previously stored `linkedin:` and `clay:` values still parse.
- `LinkedInProfileIdentifier`: the existing URL cases, moved from `ProfileKeyTests`.
- `ProfileKeyResolver`: URL beats external id; fallback uses the source; neither throws; non-LinkedIn URL falls back.
- `CommitSearchPage`: same person from two sources gives one prospect; same filters on two sources give two searches.
- Persistence: the existing "model changed without a migration" test covers the schema; source and external id round-trip.

## Job search comes next

Job search is the next feature (see `docs/guide/roadmap.md`). This spec does not build it, but these
choices are made for it:

| Choice here | Why it serves job search |
|---|---|
| `PlatformId` lives in `Domain/Platforms/`, not under `People` | Jobs and companies use the same slug for sources and keys |
| The source is a parameter of every search use case and tool | A job board is just another slug |
| `Application/Platforms/<Name>/` is one folder per platform | A platform's job identifier sits beside its profile identifier |
| The `platform-<slug>` skill contract is a list of named sections | A pack adds `Job search` and `Job identity` sections without changing `scout` |
| The identifier interface is named for profiles (`IProfileIdentifier`) | Jobs get their own narrow interface instead of widening this one |

What the job search spec will have to change, deliberately left alone now because each needs decisions that belong to it:

- **`Search` gets a kind** (people, jobs, later companies). Today the same source and filters would collide across
  kinds. One column with default `people`, and the unique index becomes `Source + Kind + FiltersHash`.
- **Search hits stop being typed as `ProfileKey`.** `Search.RecordPage` and `SearchHit` take a key of the shared
  `platform:id` shape. `ProfileKey` and the new job key then share that format in one place.
- **A job equivalent of the prospect** (a discovered job waiting for triage) with its own commit tool.

## Out of scope (later specs)

- **Job and company discovery**, beyond the preparation above.
- **Several profiles per discovered person** (LinkedIn and GitHub URLs in one result).
- **Server-side connectors or runtime-loaded plugin assemblies.** Excluded by the constraints above.
- **Sync workflows.** Each is a skill and its own spec.
