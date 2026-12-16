#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
EPHEMERAL_ENV="/tmp/portal-transparencia-e2e.env"

COMPOSE_ARGS=(
  -p portal-transparencia-e2e
  -f "$REPO_ROOT/docker-compose.yml"
  -f "$SCRIPT_DIR/docker-compose.e2e.yml"
)

if [[ "${1:-}" == "--down" ]]; then
  # compose exige POSTGRES_PASSWORD para interpolar; el valor no importa al bajar.
  export POSTGRES_PASSWORD="${POSTGRES_PASSWORD:-down-placeholder}"
  docker compose "${COMPOSE_ARGS[@]}" down -v
  rm -f "$EPHEMERAL_ENV" "$SCRIPT_DIR"/.admin-totp*
  exit 0
fi

if [[ -f "$REPO_ROOT/.env" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "$REPO_ROOT/.env"
  set +a
fi

generar_clave() {
  if command -v openssl >/dev/null 2>&1; then
    openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 24
  else
    python3 -c 'import secrets, string; a = string.ascii_letters + string.digits; print("".join(secrets.choice(a) for _ in range(24)))'
  fi
}

if ! docker volume inspect portal-transparencia-e2e_transparencia-puerto-adela_pgdata >/dev/null 2>&1; then
  rm -f "$EPHEMERAL_ENV" "$SCRIPT_DIR"/.admin-totp*
elif [[ -f "$EPHEMERAL_ENV" ]]; then
  set -a
  # shellcheck disable=SC1090
  source "$EPHEMERAL_ENV"
  set +a
fi

if [[ -z "${POSTGRES_PASSWORD:-}" ]]; then
  POSTGRES_PASSWORD="$(generar_clave)"
fi
if [[ -z "${ADMIN_PASSWORD:-}" ]]; then
  ADMIN_PASSWORD="$(generar_clave)"
fi
ADMIN_EMAIL="${ADMIN_EMAIL:-admin@puertoadela.gov.py}"

umask 077
cat > "$EPHEMERAL_ENV" <<EOF
POSTGRES_PASSWORD=${POSTGRES_PASSWORD}
ADMIN_EMAIL=${ADMIN_EMAIL}
ADMIN_PASSWORD=${ADMIN_PASSWORD}
EOF

# El stack efimero debe exigir MFA aunque el .env local lo desactive.
export MFA_OBLIGATORIO=true
export POSTGRES_PASSWORD ADMIN_EMAIL ADMIN_PASSWORD
export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}"

docker compose "${COMPOSE_ARGS[@]}" up -d --build postgres api web

for i in $(seq 1 45); do
  if curl -sf "http://127.0.0.1:15080/api/health" >/dev/null && \
     curl -sf "http://127.0.0.1:14200/" >/dev/null; then
    break
  fi
  if [[ "$i" -eq 45 ]]; then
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

ZIP_HOST="${NOMINAS_ZIP_PATH:-${REPO_ROOT}/Puerto Adela - archivo publico.zip}"
DOCKER_EXTRA_ARGS=()
if [[ -f "$ZIP_HOST" ]]; then
  DOCKER_EXTRA_ARGS+=(-v "${ZIP_HOST}:/nominas.zip:ro" -e NOMINAS_ZIP_PATH="/nominas.zip")
fi
if [[ -n "${E2E_SCREENSHOTS_DIR:-}" ]]; then
  mkdir -p "$E2E_SCREENSHOTS_DIR"
  DOCKER_EXTRA_ARGS+=(-v "${E2E_SCREENSHOTS_DIR}:/screenshots" -e E2E_SCREENSHOTS_DIR="/screenshots")
fi

docker run --rm \
  --network "container:${WEB_CONTAINER}" \
  -e E2E_BASE_URL="http://localhost:8080" \
  -e ADMIN_EMAIL="${ADMIN_EMAIL}" \
  -e ADMIN_PASSWORD="${ADMIN_PASSWORD}" \
  -v "${SCRIPT_DIR}:/work" \
  "${DOCKER_EXTRA_ARGS[@]}" \
  -w /work \
  mcr.microsoft.com/playwright:v1.52.0-noble \
  npx playwright test "$@"
