# Decisions

Short notes on the bigger decisions in this project and why I made them. The guide says how things
work. These say why they work that way, and what I turned down.

| # | Decision |
|---|---|
| [0001](0001-clean-layers.md) | Clean layers, dependencies point inward |
| [0002](0002-sqlite-with-wal.md) | SQLite in one file, WAL mode |
| [0003](0003-ef-model-owns-the-schema.md) | The EF Core model owns the schema |
| [0004](0004-mcp-server-only-stores.md) | The Prospector MCP server only stores, it never calls a platform |
| [0005](0005-platforms-are-packs.md) | Platforms are packs, and there is no list of allowed sources |
| [0006](0006-profile-keys.md) | People are identified by a `platform:id` key |
| [0007](0007-search-slices.md) | Searches are resumable slices keyed by a filter hash |
| [0008](0008-agents-propose-i-decide.md) | Agents propose, I decide |
| [0009](0009-two-run-modes-separate-databases.md) | Two run modes with separate databases |
| [0010](0010-agent-config-is-generated.md) | Agent config is generated from `.agents/` |
| [0011](0011-blazor-server-viewer.md) | Blazor Server viewer, localhost only, no login |

## Adding one

Write one when a choice would be expensive to undo, or when somebody (me in six months) would look at the code and
ask "why not just X?".

- Copy any file here, take the next number, name it `NNNN-short-title.md`, add a row above.
- Keep it to one screen: context, decision, why, what I turned down, what it costs.
- Don't rewrite an accepted decision. If it changes, write a new one and set the old one's status to
  `superseded by NNNN`.
- Don't explain how the thing works. Link to the guide page that does.
