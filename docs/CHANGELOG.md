# Changelog — `TransparenciaPuertoAdela`

Todos los cambios relevantes, cierres de ola y decisiones arquitectónicas (ADR) se registran en este archivo.

## [Unreleased] — 2026-12-14 — Fase 2 (planificación, pausada)
### Agregado
- `docs/PLAN_FASE_2.md`: objetivo y puerta de fase 2, stack, decisiones de seguridad del jefe (modificables por el dueño), contrato HTTP, tabla de tareas F2-BE/FE/QA/RUN/DOC/SEC en estado PENDIENTE, pendientes del dueño y cómo retomar.
### Decisiones
- Sin integración continua (CI) por decisión del dueño (kickoff); prevalece sobre el plan §10. No se crea `.github/workflows`.
- Rama `feat/fase-2-base` creada desde `feat/orden-001` (`develop` no tiene reglas ni candado).
- Seguridad (propuesta del jefe, modificable por el dueño): MFA TOTP obligatorio para superadministrador y administrador institucional; cookie HttpOnly/Secure/SameSite=Strict con sesión deslizante 30 min; CSRF con `XSRF-TOKEN`/`X-XSRF-TOKEN`; lockout 5 intentos/15 min; rate limit en login; contraseña mínima 12; seed del primer superadmin desde `ADMIN_EMAIL`/`ADMIN_PASSWORD`; `POSTGRES_PASSWORD` fuera de `docker-compose.yml` (a `.env` ignorado + `.env.example`).
### Pausado
- Fase 2 pausada antes de lanzar subagentes Sonnet (F2-BE y F2-FE se detuvieron antes de crear archivos; git limpio). Sin código de fase 2.
- Revisión `security-qa-reviewer` de `tools/importer`, del hook y de fase 2: pendiente para el final, SIN dictamen.
### Pendiente
- Siguiente paso exacto: esperar la orden del dueño y lanzar F2-BE y F2-FE en paralelo sobre `feat/fase-2-base`, según `docs/PLAN_FASE_2.md`.
- Pendientes: marca y paleta; `docs/DESIGN_SYSTEM.md`; matriz legal sin validar; User-Agent con contacto; licencias NuGet de tests sin verificar; actualizar `develop`; versiones exactas de SDK/Node/Angular; confirmar CQRS/Brighter.

## [Unreleased] — 2026-12-14 — Orden 001 (continuación)
### Agregado
- Regla permanente de delegación: `AGENTS.md` §1.1 y "Regla 0" al inicio de `CLAUDE.md` (lo simple a haiku; agente jefe opus no lee ni escribe código; prohibido `general-purpose`).
- Auditoría de `.claude/agents`: los 8 subagentes tienen el modelo correcto.
- Hook `PreToolUse` `.claude/hooks/block-main-edits.sh` (en `.claude/settings.json`): bloquea Edit/Write/NotebookEdit de la sesión principal dentro del repo (discrimina por `agent_id`). Límite conocido: no cubre escrituras vía Bash.
- `.gitignore`: `*.zip` y `/archivo-local/` (copia local del portal viejo, solo lectura, nunca commitear).
- `tools/importer`: comandos `zip-inventory` (hash, duplicados, cruce de URLs) y `recover-metadata` (solo HTML), commit `da81e10`.
### Corregido
- `tools/importer`: nombres con ".." dentro del nombre de archivo daban falso "faltante". Corregido con test de regresión.
### Verificado
- Hook: 5/5 casos manuales con el exit code esperado; bloqueo real verificado en la sesión principal.
- Zip "Puerto Adela - archivo publico.zip" (copia pública de puertoadela.gov.py al 2026-12-14, aportada por el dueño): 384 archivos + 7 manifiestos; 384/384 SHA-256 coinciden; 0 discrepancias de tamaño; 375 contenidos únicos (8 grupos de duplicado, 17 filas); 62 filas sin título ni año (todas imágenes). Lectura en streaming, sin extraer.
- Corrida acotada de `https://puertoadela.gov.py/ley-5189-2014/`: 47 documentos; 46 URLs coinciden con el zip; 1 solo en zip (banner png, no clasificado como documento); 27 solo en sitio (páginas/enlaces externos, ningún archivo).
- Recuperación de metadatos de las 62: 22 páginas HTML consultadas (22×200, sin adjuntos); títulos recuperados 62 (61 heredados del encabezado de la entrada, 1 del texto del enlace); fecha de la entrada 61; período del documento 0.
- Tests `tools/importer`: 175 → 185 pasados, 0 fallidos.
### Decisiones
- Las 62 filas se conservan y son publicables por haber estado públicas en el portal original. Año NULL, nunca inferido. Las 62 quedan marcadas `needs_review` (commit `0a4a07a`).
- Orden 001 cerrada y pusheada a `origin` (commit `0264b82`).
### Pendiente
- User-Agent de la herramienta con contacto PENDIENTE. Nada publicado. Sin push. Dictamen QA pendiente.
- Siguiente paso exacto: revisión `security-qa-reviewer` de los cambios de `tools/importer` y del hook; luego definir con el dueño la importación a staging de los 384 archivos con su manifiesto.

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
