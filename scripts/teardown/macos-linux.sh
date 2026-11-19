#!/usr/bin/env bash
# Stops what scripts/setup/ started in Docker mode: the viewer and any MCP server containers agents left behind.
# Usage: scripts/teardown/macos-linux.sh            Docs: docs/guide/setup.md
# Your data stays in the Docker volume, and the agent configs setup wrote stay in place.
# Local mode has nothing to tear down: stop its viewer with Ctrl+C. Works with bash 3.2 and Git Bash on Windows.
set -euo pipefail

cd "$(dirname "$0")/../.."

if ! command -v docker > /dev/null 2>&1; then
  printf 'Docker is not installed: nothing to stop.\n'
  exit 0
fi

printf "\n==> Stopping Prospector's containers (your data stays in the Docker volume)\n"

# The project name comes from compose.yaml's `name:`, so it is defined in one place.
project="$(docker compose config | sed -n 's/^name: //p')"

# `docker compose down` skips one-off containers from `docker compose run`, which is how agents start the MCP
# server, so remove those by label first. Close your agents before this: it ends their MCP server.
if ! one_off="$(docker ps -aq --filter "label=com.docker.compose.project=$project" --filter label=com.docker.compose.oneoff=True)"; then
  printf 'error: Docker is installed but not answering. Start Docker Desktop and run teardown again.\n' >&2
  exit 1
fi
if [ -n "$one_off" ]; then
  # Unquoted on purpose: one container id per word.
  # shellcheck disable=SC2086
  docker rm -f $one_off > /dev/null
  printf '  removed %s MCP server container(s)\n' "$(printf '%s\n' "$one_off" | wc -l | tr -d ' ')"
fi

docker compose down --remove-orphans
printf '\nProspector is stopped. Start it again with: bash scripts/setup/macos-linux.sh docker\n'
