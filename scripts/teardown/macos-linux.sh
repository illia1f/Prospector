#!/usr/bin/env bash
# Stops what scripts/setup/ started in Docker mode: the viewer and any MCP server containers agents left behind.
# Your data stays in the Docker volume, and the agent configs setup wrote stay in place.
# Local mode has nothing to tear down: stop its viewer with Ctrl+C.
#
# Usage: bash scripts/teardown/macos-linux.sh
# Docs: docs/guide/using/getting-started.md
# Works with the bash 3.2 that macOS ships, and with Git Bash on Windows.

# `sh macos-linux.sh` runs dash on Debian and Ubuntu, which fails on this script's bash syntax without naming the fix.
if [ -z "${BASH_VERSION:-}" ]; then
  echo 'error: this script needs bash. Run: bash scripts/teardown/macos-linux.sh' >&2
  exit 2
fi
set -euo pipefail

# CDPATH would let a relative cd land in another folder, and make it print that folder.
script_dir="$(CDPATH='' cd -- "$(dirname -- "$0")" && pwd)"
self="$script_dir/$(basename -- "$0")"
cd "$script_dir/../.."

# Colors only on a terminal, and never when NO_COLOR is set (https://no-color.org). $1 is the file descriptor.
has_color() { [ -t "$1" ] && [ -z "${NO_COLOR:-}" ] && [ "${TERM:-dumb}" != dumb ]; }
if has_color 1; then cyan=$'\033[36m' green=$'\033[32m' out_reset=$'\033[0m'; else cyan='' green='' out_reset=''; fi
if has_color 2; then red=$'\033[31m' err_reset=$'\033[0m'; else red='' err_reset=''; fi

fail() { printf '%serror: %s%s\n' "$red" "$*" "$err_reset" >&2; exit 1; }

# The comment block at the top of this file is the help text, so the usage line has one home.
show_help() { awk 'NR == 1 { next } !/^#/ { exit } { sub(/^# ?/, ""); print }' "$self"; }

case "${1:-}" in -h | --help) show_help; exit 0 ;; esac
if [ "$#" -gt 0 ]; then
  printf '%serror: teardown takes no arguments, got: %s%s\n\n' "$red" "$*" "$err_reset" >&2
  show_help >&2
  exit 2
fi

if ! command -v docker > /dev/null 2>&1; then
  printf 'Docker is not installed: nothing to stop.\n'
  exit 0
fi

printf "\n%s==> Stopping Prospector's containers (your data stays in the Docker volume)%s\n" "$cyan" "$out_reset"

# The project name comes from compose.yaml's `name:`, so it is defined in one place.
project="$(docker compose config | sed -n 's/^name: //p')" || fail 'reading compose.yaml failed (output above).'
# An empty name would make the label filter below match nothing, and teardown would report success.
[ -n "$project" ] || fail "can't find the project name in the output of: docker compose config"

# `docker compose down` skips one-off containers from `docker compose run`, which is how agents start the MCP
# server, so remove those by label first. Close your agents before this: it ends their MCP server.
if ! one_off="$(docker ps -aq --filter "label=com.docker.compose.project=$project" --filter label=com.docker.compose.oneoff=True)"; then
  fail 'Docker is installed but not answering (its error is above). Start Docker Desktop (on Linux without it: sudo systemctl start docker) and run teardown again.'
fi
if [ -n "$one_off" ]; then
  # Unquoted on purpose: one container id per word.
  # shellcheck disable=SC2086
  docker rm -f $one_off > /dev/null || fail 'removing the MCP server containers failed (output above).'
  printf '  removed %s MCP server container(s)\n' "$(printf '%s\n' "$one_off" | wc -l | tr -d ' ')"
fi

docker compose down --remove-orphans || fail 'docker compose down failed (output above).'
printf '\n%sProspector is stopped.%s Start it again with: bash scripts/setup/macos-linux.sh docker\n' "$green" "$out_reset"
