# Agent Environment

> Facts about the machine, shell, and Claude Code setup in this repo that change how an agent should work. Each entry gives the rule, then why.

Scope: the agent's own working setup (OS, shell, harness tools, permissions). Quirks of an external platform or API belong in that platform's skill (e.g. `.agents/skills/platform-clay/`), not here.

## File tools before shell

- Read, search, list, and edit files with the harness's file tools (Claude Code: Read, Grep, Glob, Edit, Write). Don't use `cat`, `head`, `grep`, `find`, `ls`, `sed`, `Get-Content`, or similar for file work.
- Use the shell (Bash or PowerShell tool) only for what the file tools can't do, such as git, `dotnet build`/`test`, or running scripts.
- In shell commands, write paths literally. No variables (including `$_`), `$(...)`, subshells, script blocks (`{ }` in `Where-Object`/`ForEach-Object`), or chained `cd`s. To filter, use flags (`find -empty -not -path ...`) instead of code.

**Why:** a file tool call names one exact path, so Claude Code can check it without guessing and the user can see what it touches; reads inside the project never prompt. A shell command is checked as text: when Claude Code can't trace what it reads or writes (variables, substitutions, script blocks), it has to ask the user. Prefer the call whose target is unambiguous, so the user isn't asked.

Setup deliberately leaves `permissions.blockReadsOutsideWorkingDirectories` off in `.claude/settings.json` (see [agent-config.md](../../guide/developing/agent-config.md)): with it on, every untraceable shell command prompts in every permission mode, even when all its paths are inside the project. Don't turn it on.

**Rejected fix:** adding `~/.claude` as a working directory to silence the prompts. It doesn't stop prompts for untraceable commands, and it would make the user's settings, credentials, hooks, and other projects' transcripts readable and editable without prompts.

## Adding an entry

Add one when an agent trips over the setup (an unexpected prompt, a failed command, a wrong assumption about the OS or tools) and the fix is a change in agent behavior. Give the rule, the why, and any fix that was tried and rejected. Keep the one-line summary in `AGENTS.md` core rules only for entries that must apply in every session.
