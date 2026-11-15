# AGENTS.md

Rules for AI coding agents (Claude Code, Codex, etc.) in this repo.
This file loads into every session, so keep it short. Detailed rules live in `docs/agents/rules/`; read them **on demand**.

## Core rules (always apply)

1. **Single Source of Truth.** Every fact (config value, constant, business rule, schema, contract, doc) has exactly one authoritative home. Reference or derive it; never copy it.
2. **Separation of Concerns.** Business logic stays independent of I/O, frameworks, and UI. Dependencies point inward, toward the domain.
3. **SOLID (C#).** Single-purpose types, extend instead of edit, honest subtypes, narrow interfaces, constructor-injected abstractions. No abstraction without a current reason.
4. **Agent files vs human files.** Markdown that drives or records agent work (specs, plans, research, notes) goes in `docs/agents/`. Documentation for people goes in `docs/guide/` (never inside `docs/agents/`), or in the root `README.md`. This overrides plugin defaults: superpowers specs go to `docs/agents/specs/` and plans to `docs/agents/plans/`, never `docs/superpowers/`.
5. **File tools before shell.** Do file work with the harness's file tools (Claude Code: Read, Grep, Glob, Edit, Write). Keep shell commands for what those can't do, write their paths literally, and filter with flags, not script blocks or variables.

## Rules (progressive disclosure)

Read a rule file when its trigger applies. Don't load them all up front.

| Rule | Read when you are... |
|---|---|
| [single-source-of-truth.md](docs/agents/rules/single-source-of-truth.md) | adding a constant, config key, enum, DTO, validation rule, schema change, package version, or documentation |
| [separation-of-concerns.md](docs/agents/rules/separation-of-concerns.md) | creating a project, folder, or class; deciding where code belongs; touching logging, validation, auth, caching, or error handling |
| [solid-csharp.md](docs/agents/rules/solid-csharp.md) | writing or refactoring a C# class or interface, or a DI registration |
| [comments.md](docs/agents/rules/comments.md) | writing or editing a C# XML doc comment (`///`) |
| [testing.md](docs/agents/rules/testing.md) | writing, renaming, or refactoring a test, or adding a test project or test package |
| [file-placement.md](docs/agents/rules/file-placement.md) | creating or moving any `.md`/doc file, or when a skill wants to save a spec, plan, or report |
| [agent-environment.md](docs/agents/rules/agent-environment.md) | about to run a shell command, or after an unexpected permission prompt, blocked read, or failed command caused by the setup |

## When rules conflict

1. **Explicit user instructions win** over everything in this file and in `docs/agents/rules/`.
2. **SRP over SSOT for look-alike code.** Code that looks the same but changes for different reasons stays separate. Merge only when both copies must always change together.
3. **YAGNI over OCP until the 2nd variant.** Write concrete code for a single case. Introduce the abstraction when a second real variant arrives, or when the user confirms one is coming.
4. **The dependency rule beats convenience.** Never point a dependency outward to save a file or a mapping (e.g. returning EF entities to skip a DTO).
5. **Existing consistent patterns beat these defaults.** Follow the codebase and flag the deviation in your summary. Don't restructure unless asked.
6. **Settle alone or ask?** Resolve a conflict yourself, and note it in your summary, when it stays inside the files you're already changing. **Stop and ask** when the resolution changes a public contract, the DB schema, the project/folder structure, or `docs/agents/rules/`, or touches code outside the task's scope.

## Before finishing a task

- [ ] No duplicated knowledge introduced (searched for existing constants/types/docs first).
- [ ] New code sits in the correct layer; no infrastructure types in Domain/Application.
- [ ] New C# types pass the checklist in `solid-csharp.md`.
- [ ] New or changed tests follow `testing.md`.
- [ ] New docs are in the right zone (`docs/agents/` vs human docs), with correct naming and header.
- [ ] Once a solution exists: `dotnet build` and `dotnet test` pass.

## Maintaining these rules

- New rule → add a file in `docs/agents/rules/` and one row in the table above. Don't paste rule content here.
- Link rules with plain markdown links, **not** `@` imports (`@` would load them eagerly into every session).
- `CLAUDE.md` only imports this file; setup creates it for Claude Code users and git ignores it. Edit rules here or in `docs/agents/rules/`, never in `CLAUDE.md`.
