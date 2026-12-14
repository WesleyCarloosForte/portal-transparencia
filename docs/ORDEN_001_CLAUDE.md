# Orden 001 — Inicio seguro del proyecto

Leé `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` y `CLAUDE.md`, identificá qué existe en el repositorio y documentá un inventario real de arquitectura y funcionalidades. No hagas refactor masivo.

Creá `docs/ESTADO_INICIAL.md`, `docs/ARCHITECTURE_MAP.md`, `docs/BACKLOG.md`, `docs/MATRIZ_CUMPLIMIENTO.md` (obligaciones no verificadas como pendientes), `docs/PLAN_DE_IMPORTACION.md` y `docs/RESULTADOS_QA.md`. Verificá el estado de `.claude/skills` y `.claude/agents`.

Como prueba aislada y controlada, implementá solo el inventario de una página pública del portal anterior, sin descargar en masa ni publicar: manifest JSONL/CSV con enlaces, metadatos y errores. Probá las reglas de dominio, SSRF, duplicados y límites de peticiones. Mostrá comandos y resultados reales.

No tocar producción ni importar archivos de forma masiva hasta que el responsable institucional apruebe el método, el alcance y la revisión de privacidad.
