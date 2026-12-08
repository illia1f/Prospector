#!/usr/bin/env bash
# Spins up Prospector: checks prerequisites, builds, writes MCP configs and skill links for the agents it finds,
# starts the web viewer.
#
# Usage: bash scripts/setup/macos-linux.sh [docker|local] [--hosted-clay]
# Leave the mode out to be asked. Docs: docs/guide/using/getting-started.md
# Use --hosted-clay to connect Codex directly to Clay.
# Works with the bash 3.2 that macOS ships, and with Git Bash on Windows.

# `sh macos-linux.sh` runs dash on Debian and Ubuntu, which fails on this script's bash syntax without naming the fix.
if [ -z "${BASH_VERSION:-}" ]; then
  echo 'error: this script needs bash. Run: bash scripts/setup/macos-linux.sh' >&2
  exit 2
fi
set -euo pipefail

# CDPATH would let a relative cd land in another folder, and make it print that folder.
script_dir="$(CDPATH='' cd -- "$(dirname -- "$0")" && pwd)"
self="$script_dir/$(basename -- "$0")"
cd "$script_dir/../.."

is_windows() { case "$(uname -s)" in MINGW* | MSYS* | CYGWIN*) return 0 ;; esac; return 1; }

if is_windows; then
  # Agents on Windows start Windows programs, which need C:/... paths rather than Git Bash's /c/...
  repo_root="$(pwd -W)"
else
  repo_root="$(pwd)"
fi

# Colors only on a terminal, and never when NO_COLOR is set (https://no-color.org). $1 is the file descriptor.
has_color() { [ -t "$1" ] && [ -z "${NO_COLOR:-}" ] && [ "${TERM:-dumb}" != dumb ]; }
if has_color 1; then cyan=$'\033[36m' green=$'\033[32m' out_reset=$'\033[0m'; else cyan='' green='' out_reset=''; fi
if has_color 2; then yellow=$'\033[33m' red=$'\033[31m' err_reset=$'\033[0m'; else yellow='' red='' err_reset=''; fi

step() { printf '\n%s==> %s%s\n' "$cyan" "$*" "$out_reset"; }
warn() { printf '%swarning: %s%s\n' "$yellow" "$*" "$err_reset" >&2; }
fail() { printf '%serror: %s%s\n' "$red" "$*" "$err_reset" >&2; exit 1; }
has() { command -v "$1" > /dev/null 2>&1; }
# An agent counts as installed when it's on PATH or its home folder (~/.claude, ~/.codex) exists. The folder check
# catches installs that only a shell profile, alias or function exposes.
uses_agent() { has "$1" || [ -d "$HOME/.$1" ]; }

# The comment block at the top of this file is the help text, so the usage line has one home.
show_help() { awk 'NR == 1 { next } !/^#/ { exit } { sub(/^# ?/, ""); print }' "$self"; }
usage_error() { printf '%serror: %s%s\n\n' "$red" "$1" "$err_reset" >&2; show_help >&2; exit 2; }

# Under sudo the configs and the build output would belong to root, and later runs as yourself couldn't replace them.
# Agents also start the MCP server as you, so a Docker that only root may use leaves them without one.
# A real root login (a container, CI) has no SUDO_USER and passes.
refuse_sudo() {
  if [ "$(id -u)" -eq 0 ] && [ -n "${SUDO_USER:-}" ]; then
    fail "don't run setup with sudo: the files it writes would belong to root. Run it as $SUDO_USER. If Docker needs sudo here, run \`sudo usermod -aG docker $SUDO_USER\` first, then log out and back in."
  fi
}

choose_mode() {
  mode="${1:-}"
  if [ -z "$mode" ]; then
    printf 'Run Prospector with [1] Docker or [2] the local .NET SDK? '
    # No terminal (stdin at EOF): read fails, and set -e would exit without the usage text.
    read -r mode || { mode=''; printf '\n'; }
    case "$mode" in 1) mode=docker ;; 2) mode=local ;; esac
  fi
  # Any letter case, as on Windows. Bash 3.2 has no ${mode,,}.
  mode="$(printf '%s' "$mode" | tr '[:upper:]' '[:lower:]')"
  case "$mode" in
    docker | local) ;;
    *) usage_error "the mode must be docker or local, not '$mode'" ;;
  esac
}

missing=''
add_missing() { missing="$missing"$'\n'"  - $1"; }

check_prerequisites() {
  step "Checking prerequisites ($mode mode)"
  if [ "$mode" = docker ]; then
    if ! has docker; then
      add_missing 'Docker: install Docker Desktop from https://docs.docker.com/get-docker/'
    elif ! docker_output="$(docker info 2>&1)"; then
      case "$docker_output" in
        # Linux without Docker Desktop: the engine is up, but its socket belongs to root and the docker group.
        *'permission denied'*)
          add_missing "Docker is running but your user may not use it: run \`sudo usermod -aG docker $(id -un)\`, log out and back in, then run setup again"
          ;;
        *)
          add_missing 'Docker is installed but not running: start Docker Desktop (on Linux without it: sudo systemctl start docker), then run setup again'
          ;;
      esac
    elif ! docker compose version > /dev/null 2>&1; then
      add_missing 'Docker Compose v2: https://docs.docker.com/compose/install/'
    fi
  else
    # Run from the repository root, `dotnet --version` fails unless an SDK matching global.json is installed.
    if ! has dotnet || ! dotnet --version > /dev/null 2>&1; then
      sdk="$(sed -n 's/.*"version"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' global.json | head -n 1)"
      add_missing ".NET SDK $sdk or a later patch of it (see global.json): https://dot.net/download"
    fi
  fi

  if ! uses_agent claude && ! uses_agent codex; then
    warn "neither Claude Code nor Codex is installed. The viewer still runs; install one to use the MCP servers."
  fi

  if [ -n "$missing" ]; then
    printf '%sMissing prerequisites for %s mode:%s%s\n' "$red" "$mode" "$missing" "$err_reset" >&2
    exit 1
  fi
}

mcp_directory=''

# Running agents can hold the DLLs open. Point new configs to a fresh copy after publish succeeds.
publish_host_mcp() {
  local directory
  mkdir -p publish/mcp || return 1
  directory="$(mktemp -d publish/mcp/XXXXXXXX)" || return 1
  if ! dotnet publish src/Prospector.Mcp -c Release -o "$directory"; then
    rm -rf "$directory"
    return 1
  fi
  mcp_directory="$directory"
}

build() {
  if [ "$mode" = docker ]; then
    step "Building the Docker image (the first build takes a few minutes)"
    docker compose build || fail "the Docker build failed (output above)."
  else
    step "Publishing the MCP server and the config generator"
    publish_host_mcp || fail 'publishing the host MCP server failed (output above).'
    dotnet publish tools/Prospector.AgentSetup -c Release -o publish/setup || fail "publishing the config generator failed (output above)."
  fi
}

# Prints one config; $1 is agents, claude, claude-settings or codex. The claude-settings and codex configs read the
# shared tool approvals on stdin.
generate() {
  local target="$1"
  shift
  permissions=/dev/null
  case "$target" in
    claude-settings | codex)
      # The file is committed, so a missing one is a broken checkout. Stop: a config written without it would let
      # tools that spend credits run unasked.
      [ -f .agents/permissions.json ] ||
        fail ".agents/permissions.json is missing. Restore it: git restore .agents/permissions.json"
      permissions=.agents/permissions.json
      ;;
  esac
  if [ -n "$mcp_directory" ]; then
    set -- "$@" --mcp-dir "$mcp_directory"
  fi
  if [ "$mode" = docker ]; then
    docker compose run --rm -T setup "$target" --mode docker --repo "$repo_root" "$@" < "$permissions"
  else
    dotnet publish/setup/Prospector.AgentSetup.dll "$target" --mode local --repo "$repo_root" "$@" < "$permissions"
  fi
}

# Writes the file only after the generator succeeded, so a failure never leaves a half-written config.
write_config() {
  local target="$1" destination="$2"
  shift 2
  content="$(generate "$target" "$@")" || fail "generating $destination failed (output above)."
  mkdir -p "$(dirname "$destination")"
  printf '%s\n' "$content" > "$destination"
  printf '  wrote %s\n' "$destination"
}

# Marks the SKILL.md files setup writes, so a re-run can tell them from skills someone created in .claude/skills.
generated_skill_marker='<!-- Generated by scripts/setup.* from .agents/skills. Edit the skill there, not here. -->'

# Claude Code reads skills only from .claude/skills; Codex reads .agents/skills, the one source. For each skill, setup
# writes .claude/skills/<name>/SKILL.md with the source's frontmatter, which Claude Code needs to list the skill, and
# an @ reference that attaches the source SKILL.md when the skill runs. The body is never copied, so edits to it apply
# at once; re-run setup after adding or removing a skill or changing its frontmatter.
# The reference is relative to the stub through ${CLAUDE_SKILL_DIR}, which Claude Code substitutes before resolving @.
# A plain relative @ path resolves from the session's folder instead, so it breaks when Claude starts in a subfolder.
# Quoted because an unquoted @ path ends at the first space, and the substituted folder may contain one.
sync_claude_skills() {
  mkdir -p .claude/skills
  for entry in .claude/skills/* .claude/skills/.[!.]*; do
    if [ -L "$entry" ]; then
      rm "$entry" # a link from older setups: remove the link only, never rm -r it
    elif [ -f "$entry/SKILL.md" ] && grep -qF -- "$generated_skill_marker" "$entry/SKILL.md"; then
      rm -rf "$entry"
    elif [ -e "$entry" ]; then
      warn "$entry wasn't written by setup: left alone. Move it to .agents/skills so both agents get it."
    fi
  done

  for skill in .agents/skills/*/; do
    name="$(basename "$skill")"
    [ -f ".agents/skills/$name/SKILL.md" ] || continue
    [ -e ".claude/skills/$name" ] && continue
    mkdir ".claude/skills/$name"
    {
      # The frontmatter is the block between the first two --- lines, when the file starts with one. It is held back
      # until the closing line: a file that never closes the block has no frontmatter, and its body must not be copied.
      awk '{ sub(/\r$/, "") }
        NR == 1 && $0 != "---" { exit }
        { block = block $0 "\n" }
        NR > 1 && $0 == "---" { printf "%s", block; exit }' \
        ".agents/skills/$name/SKILL.md"
      printf '%s\n' "$generated_skill_marker"
      # Claude Code expands the variable, not this script.
      # shellcheck disable=SC2016
      printf '@"${CLAUDE_SKILL_DIR}/../../../.agents/skills/%s/SKILL.md"\n' "$name"
    } > ".claude/skills/$name/SKILL.md"
  done
  printf '  wrote .claude/skills entries that reference .agents/skills\n'
}

# Claude Code reads AGENTS.md by itself only from v2.1.277, and only while no CLAUDE.md or CLAUDE.local.md exists.
# An @AGENTS.md import works in every version and keeps working when someone adds a CLAUDE.local.md.
# Created only when missing: an existing CLAUDE.md may hold someone's own additions below the import.
write_claude_md() {
  if [ ! -e CLAUDE.md ]; then
    printf '@AGENTS.md\n' > CLAUDE.md
    printf '  wrote CLAUDE.md (imports AGENTS.md)\n'
  elif ! grep -qF '@AGENTS.md' CLAUDE.md; then
    warn "CLAUDE.md doesn't import AGENTS.md: left alone. Add the line @AGENTS.md so Claude Code reads the repository rules."
  fi
}

# The scout rubric is personal, so git ignores it and only its template is committed.
# Created only when missing: the copy is then filled in by hand.
copy_scout_rubric() {
  rubrics=.agents/skills/scout/rubrics
  if [ ! -e "$rubrics/default.md" ]; then
    cp "$rubrics/default.example.md" "$rubrics/default.md"
    printf '  wrote %s/default.md from default.example.md: fill in its TODO(you) lines before /scout\n' "$rubrics"
  fi
}

# .agents/skills and .agents/permissions.json are committed. .agents/mcp.json is written on every run, for the chosen mode; the agent-specific
# files only for installed agents.
write_agent_configs() {
  step "Writing agent configs ($mode mode)"
  write_config agents .agents/mcp.json
  copy_scout_rubric

  if uses_agent claude; then
    write_config claude .mcp.json
    write_config claude-settings .claude/settings.json
    sync_claude_skills
    write_claude_md
  else
    printf '  Claude Code not found (no claude on PATH, no ~/.claude): skipped .mcp.json, .claude/settings.json, .claude/skills and CLAUDE.md\n'
  fi

  if uses_agent codex; then
    if [ -z "$hosted_clay_option" ] && [ "$mode" = docker ]; then
      if has dotnet && dotnet --version > /dev/null 2>&1; then
        step 'Publishing the host Clay MCP bridge for Codex'
        if ! publish_host_mcp; then
          warn 'Using hosted Clay for Codex. The host MCP publish failed (see output above). Fix the publish error and rerun setup to use the bridge.'
          hosted_clay_option=--hosted-clay
        fi
      else
        warn 'Using hosted Clay for Codex. Install the .NET SDK from global.json on the host and rerun setup to use the bridge.'
        hosted_clay_option=--hosted-clay
      fi
    fi
    if [ -z "$hosted_clay_option" ] && [ "$(uname -s)" = Linux ] &&
       ! dotnet "$mcp_directory/Prospector.Mcp.dll" --check-clay-credential-store; then
      warn 'Using hosted Clay for Codex. The bridge needs libsecret and an unlocked default Secret Service keyring.'
      hosted_clay_option=--hosted-clay
    fi
    write_config codex .codex/config.toml ${hosted_clay_option:+"$hosted_clay_option"}
    # Codex reads .agents/skills itself. Older setups linked or copied skills here, which loads them twice.
    # Only a link is removed: a real folder can't be told from skills someone wrote there, and it is gitignored.
    if [ -L .codex/skills ]; then
      rm .codex/skills
      printf '  removed the old .codex/skills link\n'
    elif [ -e .codex/skills ]; then
      warn ".codex/skills exists and wasn't removed. If it is an old copy of .agents/skills, delete it; otherwise move its skills to .agents/skills."
    fi
  else
    printf '  Codex not found (no codex on PATH, no ~/.codex): skipped .codex/config.toml\n'
  fi
}

# Best effort: the summary already shows the URL, so a failed launch or a machine without a desktop isn't an error.
open_browser() {
  if is_windows; then
    start "$1"
  elif [ "$(uname -s)" = Darwin ]; then
    open "$1"
  elif [ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ] && has xdg-open; then
    # Only with a desktop session: over SSH, xdg-open falls back to a terminal browser that takes over the terminal.
    # In the background, because it can stay attached to the browser it starts.
    xdg-open "$1" &
  fi > /dev/null 2>&1 || true
}

# True on any HTTP answer, even an error page: that means the app is up, while the port itself opens before the app
# does. The proxy is skipped because http_proxy can point at a machine that can't reach this one's localhost.
viewer_answers() {
  if has curl; then
    curl -s -o /dev/null --max-time 2 --noproxy '*' "$1"
  else
    # wget exits with 8 when the server answered with an error status.
    no_proxy=127.0.0.1,localhost wget -q -O /dev/null -T 2 -t 1 "$1" || [ "$?" -eq 8 ]
  fi
}

wait_for_viewer() {
  if ! has curl && ! has wget; then
    warn "neither curl nor wget is installed, so setup can't tell when the viewer is up. Give it a few seconds."
    return 0
  fi
  printf '  waiting for %s ' "$1"
  attempt=0
  while [ "$attempt" -lt 60 ]; do
    if viewer_answers "$1"; then printf 'up\n'; return 0; fi
    printf '.'
    sleep 1
    attempt=$((attempt + 1))
  done
  printf '\n'
  fail "the viewer didn't answer within 60 s. Check its log: docker compose logs web"
}

# The backticks are printed as they are: they mark the commands to type.
# shellcheck disable=SC2016
print_summary() {
  printf '\n%sProspector is ready.%s\n' "$green" "$out_reset"
  printf '  Viewer       %s\n' "$1"
  if uses_agent claude; then
    printf '  Claude Code  run `claude` here, then log in to clay under /mcp\n'
  fi
  if uses_agent codex; then
    if [ -n "$hosted_clay_option" ]; then
      printf '  Codex        run `codex` here and trust the folder, then run `codex mcp login clay` to sign in\n'
    else
      printf '  Codex        run `codex` here, trust the folder, and approve Clay in your browser when prompted\n'
    fi
  fi
  printf '  Stop         %s\n' "$2"
}

start_viewer() {
  if [ "$mode" = docker ]; then
    step "Starting the viewer"
    docker compose up -d web || fail "starting the viewer failed (output above)."
    # One line for each address the port is published on; the first is enough.
    address="$(docker compose port web 8080 | head -n 1)" || address=''
    [ -n "$address" ] || fail "can't find the viewer's address. Check the container: docker compose ps"
    url="http://$address"
    wait_for_viewer "$url"
    print_summary "$url" "bash scripts/teardown/macos-linux.sh   (your data stays in the Docker volume)"
    open_browser "$url"
  else
    print_summary "http://localhost:5181 (opens by itself)" "Ctrl+C"
    step "Starting the viewer"
    exec dotnet run --project src/Prospector.Web --launch-profile http
  fi
}

requested_mode=''
hosted_clay_option=''
for argument in "$@"; do
  case "$argument" in
    -h | --help) show_help; exit 0 ;;
    --hosted-clay)
      [ -z "$hosted_clay_option" ] || usage_error 'expected --hosted-clay at most once'
      hosted_clay_option="$argument"
      ;;
    -* | '') usage_error "unknown argument '$argument'" ;;
    *)
      [ -z "$requested_mode" ] || usage_error 'expected one mode'
      requested_mode="$argument"
      ;;
  esac
done
refuse_sudo
choose_mode "$requested_mode"
check_prerequisites
build
write_agent_configs
start_viewer
