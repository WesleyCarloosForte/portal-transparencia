#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 1 ]]; then
  echo "Uso: ./tools/init-project.sh <NombreProyecto>"
  echo "Ejemplo: ./tools/init-project.sh InventarioPy"
  exit 1
fi

PROJECT_NAME="$1"

if ! [[ "$PROJECT_NAME" =~ ^[A-Z][A-Za-z0-9]+$ ]]; then
  echo "Error: <NombreProyecto> debe estar en PascalCase alfanumérico (ej. InventarioPy)."
  exit 1
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$ROOT_DIR"

# Generar slug en minúsculas con guiones entre cambios de palabra (ej. InventarioPy -> inventario-py)
PROJECT_SLUG="$(printf '%s' "$PROJECT_NAME" | sed -E 's/([a-z0-9])([A-Z])/\1-\2/g' | tr '[:upper:]' '[:lower:]')"
TODAY_UTC="$(date -u +%Y-%m-%d)"

echo "Inicializando proyecto:"
echo "  PROJECT_NAME   = $PROJECT_NAME"
echo "  PROJECT_SLUG   = $PROJECT_SLUG"
echo "  WORKSPACE_PATH = $ROOT_DIR"
echo "  DATE           = $TODAY_UTC"

# Renombrar carpetas en src/
for dir in 'src/{{PROJECT_NAME}}.'*; do
  if [[ -d "$dir" ]]; then
    new_dir="${dir//\{\{PROJECT_NAME\}\}/$PROJECT_NAME}"
    mv "$dir" "$new_dir"
    echo "  Renombrado: $dir -> $new_dir"
  fi
done

# Reemplazar placeholders en archivos de texto
TARGET_FILES=(
  "AGENTS.md"
  "PLAN_MAESTRO.md"
  "README.md"
  "docker-compose.yml"
  "docs/STATE.md"
  "docs/ARCHITECTURE_MAP.md"
  "docs/CHANGELOG.md"
)

replace_in_file() {
  local file="$1"
  [[ -f "$file" ]] || return 0
  if [[ "$(uname -s)" == "Darwin" ]]; then
    sed -i '' \
      -e "s|{{PROJECT_NAME}}|$PROJECT_NAME|g" \
      -e "s|{{PROJECT_SLUG}}|$PROJECT_SLUG|g" \
      -e "s|{{WORKSPACE_PATH}}|$ROOT_DIR|g" \
      -e "s|{{DATE}}|$TODAY_UTC|g" \
      "$file"
  else
    sed -i \
      -e "s|{{PROJECT_NAME}}|$PROJECT_NAME|g" \
      -e "s|{{PROJECT_SLUG}}|$PROJECT_SLUG|g" \
      -e "s|{{WORKSPACE_PATH}}|$ROOT_DIR|g" \
      -e "s|{{DATE}}|$TODAY_UTC|g" \
      "$file"
  fi
}

for f in "${TARGET_FILES[@]}"; do
  replace_in_file "$f"
done

echo ""
echo "Listo. Próximos pasos:"
echo "  1. Creá/cambiá a la rama integradora: git checkout -b develop"
echo "  2. Abrí una sesión con tu agente y pedile: \"Lee AGENTS.md y ejecutá docs/KICKOFF_GUIDE.md\""
