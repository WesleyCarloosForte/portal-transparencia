#!/bin/bash
# Candado: bloquea Edit/Write/NotebookEdit de la sesion principal dentro del repo.
# Los subagentes (entrada con agent_id) pasan. Falla cerrada si el JSON no parsea.
MSG="Bloqueado por la Regla 0: la sesión principal no edita archivos del repo. Delegá a un subagente de .claude/agents/."
INPUT="$(cat)"

if command -v jq >/dev/null 2>&1; then
  AGENT_ID="$(printf '%s' "$INPUT" | jq -r '.agent_id // ""' 2>/dev/null)" || { echo "$MSG" >&2; exit 2; }
  FILE_PATH="$(printf '%s' "$INPUT" | jq -r '.tool_input.file_path // .tool_input.notebook_path // ""' 2>/dev/null)" || { echo "$MSG" >&2; exit 2; }
else
  OUT="$(printf '%s' "$INPUT" | python3 -I -c '
import json,sys
d=json.load(sys.stdin)
ti=d.get("tool_input") or {}
print(d.get("agent_id") or "")
print(ti.get("file_path") or ti.get("notebook_path") or "")
' 2>/dev/null)" || { echo "$MSG" >&2; exit 2; }
  AGENT_ID="$(printf '%s\n' "$OUT" | sed -n '1p')"
  FILE_PATH="$(printf '%s\n' "$OUT" | sed -n '2p')"
fi

[ -n "$AGENT_ID" ] && exit 0

ROOT="${CLAUDE_PROJECT_DIR:-$(pwd)}"
ROOT="${ROOT%/}"
case "$FILE_PATH" in
  /*) P="$FILE_PATH" ;;
  *)  P="$ROOT/$FILE_PATH" ;;
esac
case "$P" in
  "$ROOT"|"$ROOT"/*) echo "$MSG" >&2; exit 2 ;;
esac
exit 0
