# Data and backups

Everything Prospector knows is in one SQLite file.

## Where the data lives

- **File:** `data/prospector.db` at the repository root. `data/` is gitignored: it holds personal data about me and other people.
- **Docker mode:** a Docker volume instead, a separate database: see [Docker data](#docker-data).
- **Backups:** `data/backups/`. A copy is taken automatically before any migration runs.
- **Files I import:** `imports/`, gitignored for the same reason, e.g. the connections file LinkedIn exports
  ([Daily workflow](daily-workflow.md#import-connections-from-linkedin)).
- **Another location:** set `Database:FilePath` (configuration, environment variable `Database__FilePath`, or the
  command-line argument `--Database:FilePath=...`). Relative paths resolve against the repository root, so both apps
  open the same file whichever folder they start in. Defaults: `src/Prospector.Infrastructure/Persistence/DatabaseOptions.cs`.

## Reading it

The file is plain SQLite, so any SQLite tool works (DB Browser for SQLite, the `sqlite3` CLI).
Timestamps are stored as UTC text and statuses as their names, so rows read naturally.
`db/schema.sql` shows the current schema; changing it is covered in [Database schema](../developing/database-schema.md).

## Docker data

The database and its automatic backups live in the volume `prospector_prospector-data`, mounted at `/data`.

- **Copy it out:** close your agents, run `docker compose stop web`, then
  `docker compose cp web:/data/prospector.db data/prospector-docker.db`.
- **Delete it:** run [teardown](getting-started.md#stopping), then `docker compose down -v`. This removes the volume and **all data in
  it**.
