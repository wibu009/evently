#!/usr/bin/env bash
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$REPO_ROOT"

REMOVE_ALL=false
if [[ "${1:-}" == "--all" ]]; then
  REMOVE_ALL=true
fi

echo "Stopping Docker Compose stack..."
docker compose down --remove-orphans

if [[ -d "$REPO_ROOT/.containers" ]]; then
  echo "Removing ./.containers..."
  rm -rf "$REPO_ROOT/.containers"
fi

echo "Removing evently-keycloak-data volume..."
docker volume rm evently-keycloak-data >/dev/null 2>&1 || true

if [[ "$REMOVE_ALL" == "true" ]]; then
  echo "Removing Aspire/Docker data volumes matching 'evently*'..."
  for vol in $(docker volume ls --format '{{.Name}}' | grep '^evently' || true); do
    docker volume rm "$vol" >/dev/null 2>&1 || true
  done
fi

echo "Done. Next run will recreate databases and re-import the Keycloak realm."
