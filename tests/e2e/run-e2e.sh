#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"

if [[ -f "$REPO_ROOT/.env" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "$REPO_ROOT/.env"
  set +a
fi

export POSTGRES_PASSWORD="${POSTGRES_PASSWORD:-PortalPg2026Segura}"
export ADMIN_EMAIL="${ADMIN_EMAIL:-admin@puertoadela.gov.py}"
export ADMIN_PASSWORD="${ADMIN_PASSWORD:-Admin-PuertoAdela-2026!}"
export ASPNETCORE_ENVIRONMENT="Development"

COMPOSE_ARGS=(
  -p portal-transparencia-e2e
  -f "$REPO_ROOT/docker-compose.yml"
  -f "$SCRIPT_DIR/docker-compose.e2e.yml"
)

docker compose "${COMPOSE_ARGS[@]}" up -d --build postgres api web

for i in $(seq 1 30); do
  if curl -sf "http://127.0.0.1:15080/api/health" >/dev/null && \
     curl -sf "http://127.0.0.1:14200/" >/dev/null; then
    break
  fi
  if [[ "$i" -eq 30 ]]; then
    echo "Error: timeout esperando health de api (15080) y web (14200)." >&2
    exit 1
  fi
  sleep 2
done

WEB_CONTAINER="$(docker compose "${COMPOSE_ARGS[@]}" ps -q web)"
if [[ -z "$WEB_CONTAINER" ]]; then
  echo "Error: el contenedor 'web' de portal-transparencia-e2e no está corriendo." >&2
  exit 1
fi

docker run --rm \
  --network "container:${WEB_CONTAINER}" \
  -e E2E_BASE_URL="http://localhost:8080" \
  -e ADMIN_EMAIL="${ADMIN_EMAIL}" \
  -e ADMIN_PASSWORD="${ADMIN_PASSWORD}" \
  -v "${SCRIPT_DIR}:/work" \
  -w /work \
  mcr.microsoft.com/playwright:v1.52.0-noble \
  npx playwright test
