# Database schema

Where the database file lives, its backups and how to open it: [Data and backups](../using/data-and-backups.md).
`db/schema.sql` shows the current schema. It is **generated**, so don't edit it by hand.

## Changing the schema

The schema's single source of truth is the EF Core model: the entities in `src/Prospector.Domain` plus the
configurations in `src/Prospector.Infrastructure/Persistence/Configurations/`.

1. Change the entity or its configuration.
2. Create a migration:
   ```
   dotnet ef migrations add <Name> --project src/Prospector.Infrastructure --startup-project src/Prospector.Infrastructure --output-dir Persistence/Migrations
   ```
3. Regenerate the schema snapshot:
   ```
   dotnet ef migrations script --project src/Prospector.Infrastructure --startup-project src/Prospector.Infrastructure --output db/schema.sql
   ```
4. Run `dotnet test`. A test fails if the model changed without a migration.
5. Start either app: it backs up the database and applies the migration.

`dotnet ef` is pinned in `dotnet-tools.json`; run `dotnet tool restore` once after cloning.

## Running both apps at once

Fine. WAL mode lets the web viewer read while the MCP server writes, and EF Core locks migrations so two apps starting
together don't apply one twice. If two agents save the same search page, the second gets a conflict error and reloads.
The same goes for a prospect or a job application changed in two places at once (an agent scoring while I decide, or
two viewer tabs): the later save gets the conflict error instead of overwriting the earlier one.
