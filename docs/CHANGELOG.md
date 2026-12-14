# Changelog — `TransparenciaPuertoAdela`

Todos los cambios relevantes, cierres de ola y decisiones arquitectónicas (ADR) se registran en este archivo.

## [0.2.0] — 2026-12-14 — Orden 001 (parcial)
### Agregado
- Docs iniciales: `ESTADO_INICIAL`, `BACKLOG`, `MATRIZ_CUMPLIMIENTO`, `PLAN_DE_IMPORTACION`, `RESULTADOS_QA`.
- Herramienta de inventario `tools/importer` con allowlist, protección SSRF (IPv4/IPv6, incluido DNS rebinding), lectura de `robots.txt`, límites, dedupe y manifiesto JSONL/CSV neutralizado.
- 175 tests (`tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests`), todos en verde.

## [0.1.0] — 2026-12-14 — Kickoff
### Agregado
- Kit de Claude incorporado: skills (`.claude/skills/`), subagentes por rol, plan del portal y Orden 001 (`docs/ORDEN_001_CLAUDE.md`).
- Plantilla inicializada como `TransparenciaPuertoAdela`.
- Reparto de subagentes por modelo (`AGENTS.md` §1.1).
### Decisiones
- Repo destino: repo nuevo privado "Portal de transparencia" (nombre exacto en GitHub pendiente de confirmar).
- CQRS/mensajería: Paramore.Brighter (MIT).
- Versiones: .NET 10, Angular 22, PostgreSQL 17.
- Puertos locales: PostgreSQL 5432, API 5080, Angular 4200.
- Sin integración continua por ahora.
- Documento de estado único: `docs/STATE.md` (no se crea `docs/ESTADO_DEL_PROYECTO.md`).
- Todo dockerizado con Docker Compose (PostgreSQL, API, Worker y Angular); implementación en Ola 0.
- Primer trabajo: Orden 001 (`docs/ORDEN_001_CLAUDE.md`) antes de la Ola 0.

## [0.0.0] — Inicialización desde template
### Agregado
- Estructura base del repositorio (`src/`, `tests/`, `web/`, `docs/`, `tools/`).
- Documentación de gobierno: `AGENTS.md`, `PLAN_MAESTRO.md`, `docs/KICKOFF_GUIDE.md`, `docs/STATE.md`, `docs/ARCHITECTURE_MAP.md`.
- Pendiente: ejecutar entrevista de Kickoff para definir el alcance de la Ola 0.
