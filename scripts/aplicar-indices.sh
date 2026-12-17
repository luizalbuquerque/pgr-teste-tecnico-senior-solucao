#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
COMPOSE="$ROOT/docker-compose.yml"

command -v docker >/dev/null 2>&1 || { echo "Docker não encontrado" >&2; exit 1; }

docker compose -f "$COMPOSE" exec -T pgr-postgres psql -v ON_ERROR_STOP=1 -U pgr_dev -d pgr_teste < "$ROOT/sql/indices.sql"

echo "Índices aplicados"
