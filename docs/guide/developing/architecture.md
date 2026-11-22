# Architecture

Clean layers: dependencies point inward, toward the domain. The rule itself is described in
[separation-of-concerns.md](../../agents/rules/separation-of-concerns.md); this page maps it onto this repository.

```
Prospector.Mcp ─┐
               ├──▶ Prospector.Infrastructure ──▶ Prospector.Application ──▶ Prospector.Domain
Prospector.Web ─┘                                        ▲
        └───────────────────────────────────────────────┘
```

| Project | Holds | Example |
|---|---|---|
| `src/Prospector.Domain` | Entities and business rules. No packages. | `Search.RecordPage` decides when a search is exhausted |
| `src/Prospector.Application` | Use cases, the interfaces they need (ports), result DTOs | `CommitSearchPage` saves a page, its cursor and new prospects together |
| `src/Prospector.Infrastructure` | EF Core + SQLite: implements the ports, migrations, startup | `ProfileKeyLookup`, `DatabaseInitializer` |
| `src/Prospector.Mcp` | MCP server for agents. Thin tools, one use case each | `commit_search_page` |
| `src/Prospector.Web` | Blazor Server viewer (MudBlazor). Pages call use cases directly | Triage page |
| `tools/Prospector.AgentSetup` | Dev tooling, not part of the app: prints the agents' MCP configs and tool approvals for setup ([Agent config](agent-config.md)). References no app project | `CodexConfigWriter` |
| `tests/*` | One test project per layer, plus one for the setup tool | |

## Key ideas

- **Profile keys identify people.** Every person has a key of the form `platform:id` (`Domain/People/ProfileKey.cs`),
  and every lookup and "already seen?" check uses it. The core names no platform: see [Platforms](platforms.md).
- **Platforms are packs.** A new search source is a skill and a setup entry, with no server code; only a platform whose
  profile URLs identify people adds one class in `Application/Platforms/`.
- **Search slices.** Filters are normalised and hashed (`Domain/Searches/SearchFilters.cs`), so the same filters in any
  spelling resume the same search, page and cursor in any session.
- **Agents propose, I decide.** The MCP server has no accept / reject tools. Only the web viewer can turn a prospect
  into a person.
- **Concurrency.** The MCP server and the web viewer can run at the same time. SQLite runs in WAL mode, and unique keys
  turn "two sessions saved the same page" into a clear conflict instead of duplicate data.

## Adding a feature

1. Rule or entity change → `Domain`.
2. New operation → a use case class in `Application/<Feature>/`, registered in `Application/DependencyInjection.cs`.
3. New data access → an interface in `Application`, implemented in `Infrastructure`, registered in
   `Infrastructure/DependencyInjection.cs`.
4. Expose it → an MCP tool, a web page, or both.
5. Schema changed → follow [Database schema](database-schema.md#changing-the-schema).
