# Plan de Fase 2 — Base técnica — `TransparenciaPuertoAdela`

- **Fecha:** 2026-12-14
- **Estado:** PAUSADA en planificación. Sin código de fase 2.
- **Rama de trabajo:** `feat/fase-2-base` (creada desde `feat/orden-001`, no desde `develop`).
- **Fuente:** `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` §10 (fase 2).

---

## 1. Objetivo y puerta

- **Objetivo (plan maestro §10, fase 2):** API, Angular, PostgreSQL, migraciones, login, roles, contenedores. (El plan menciona también CI; ver §7, sin CI por decisión del dueño.)
- **Entregable medible:** aplicación local con login y migraciones; pruebas de permisos.
- **Puerta para continuar a fase 3:** Usuarios/permisos verificados.

## 2. Stack

- .NET 10 LTS.
- Angular 22.
- PostgreSQL 17 (`postgres:17-alpine` ya definido en `docker-compose.yml`).
- Versiones exactas de SDK .NET, Node y minor de Angular: **PENDIENTE**, verificar al retomar.
- Todo dockerizado (Docker Compose). Puertos locales: PostgreSQL 5432, API 5080, Angular 4200 (según `docs/CHANGELOG.md` 0.1.0).

## 3. Decisiones de seguridad y arquitectura

Tomadas por el jefe donde el plan maestro no decía nada. **Modificables por el dueño.**

| Tema | Decisión |
|---|---|
| MFA | TOTP obligatorio para `superadministrador_tecnico` y `administrador_institucional` |
| Cookie de sesión | HttpOnly, Secure, SameSite=Strict |
| Sesión | Deslizante, 30 min |
| CSRF | Cookie `XSRF-TOKEN` + header `X-XSRF-TOKEN` |
| Lockout | 5 intentos fallidos, bloqueo 15 min |
| Rate limit | En el endpoint de login |
| Contraseña | Mínimo 12 caracteres |
| Primer superadmin | Seed desde variables de entorno `ADMIN_EMAIL` / `ADMIN_PASSWORD` |
| Secretos en compose | Quitar `POSTGRES_PASSWORD` hardcodeado de `docker-compose.yml`; mover a `.env` ignorado por git + `.env.example` |
| CQRS / Paramore.Brighter | Sin CQRS ni Brighter por ahora (evitar capas vacías). **PENDIENTE confirmar.** Conflicto a resolver: `docs/CHANGELOG.md` 0.1.0 registra "CQRS/mensajería: Paramore.Brighter (MIT)" como decisión previa |
| Worker | Solo si hace falta (PENDIENTE de justificación en esta fase) |

### Roles y permisos

- Roles: `superadministrador_tecnico`, `administrador_institucional`, `editor_publicador`, `responsable_area`, `auditor_uta`.
- Visitante = anónimo (sin rol).
- Permisos: `modules.*`, `publications.*`, `imports.*`, `audit.view`, `users.manage`.

## 4. Contrato HTTP (prefijo `/api`, camelCase, errores ProblemDetails)

| Método | Ruta | Entrada | Respuesta | Permiso |
|---|---|---|---|---|
| GET | `/api/health` | — | estado de la API | anónimo |
| GET | `/api/auth/csrf` | — | 204 + cookie `XSRF-TOKEN` | anónimo |
| POST | `/api/auth/login` | `{email, password, codigoMfa?}` | `{requiereMfa, requiereConfigurarMfa, usuario}` · 401 · 423 (bloqueado) | anónimo |
| POST | `/api/auth/logout` | — | 204 | autenticado |
| GET | `/api/auth/me` | — | `{id, email, nombre, roles[], permisos[], mfaHabilitado}` · 401 | autenticado |
| POST | `/api/auth/mfa/configurar` | — | `{claveCompartida, uriAutenticador}` | autenticado |
| POST | `/api/auth/mfa/activar` | `{codigo}` | 204 · 400 | autenticado |
| GET | `/api/admin/usuarios` | paginación | `PagedResult {items, total, pagina, tamano}` | `users.manage` |
| POST | `/api/admin/usuarios` | PENDIENTE (campos del alta) | PENDIENTE | `users.manage` |
| GET | `/api/auditoria` | paginación / filtros PENDIENTE | `PagedResult` | `audit.view` |

## 5. Tareas pendientes

Todas en estado **PENDIENTE**. Dependencias: F2-BE y F2-FE en paralelo (archivos separados); F2-QA después de F2-BE; F2-RUN, F2-DOC y F2-SEC al final, en ese orden.

| ID | Dueño (subagente) | Modelo | Rutas | Resultado | Criterio de cierre | Estado |
|---|---|---|---|---|---|---|
| F2-BE | `backend-implementer` | sonnet | solución `.slnx`; `src/` Contracts, Domain, Persistence, Security, Api; `Dockerfile` de Api; `docker-compose.yml`; `.env.example` | EF Core + Npgsql; migración inicial (Identity + auditoría) aplicada al arrancar con `pg_advisory_lock`; Identity, roles, permisos, MFA; auditoría append-only; servicios compose `api` (5080→8080) y `web` (4200→8080) | Build OK; `docker compose up` con health OK y migración aplicada | PENDIENTE |
| F2-FE | `frontend-implementer` | sonnet | `web/` (Angular 22, standalone, signals, OnPush, es-PY, America/Asuncion); `web/Dockerfile` | Login + MFA; `/admin` con guards por permiso; `/admin/usuarios`; `/admin/auditoria`; inicio público "Portal en construcción"; paleta neutral provisional (sin logo oficial); nginx unprivileged en 8080 con proxy `/api` → `api:8080` y CSP | Cierre: `npm run build` y tests en contenedor; WCAG 2.2 AA básico | PENDIENTE |
| F2-QA | `qa-implementer` | sonnet | `tests/integration/`, `tests/regression/`, `tests/unit/` | Integración con PostgreSQL real: migración y arranques concurrentes; login ok/falla; lockout; CSRF; MFA obligatorio para admin; negativas RBAC; auditoría registra login. `tools/importer` sigue en 185/185 | Tests en verde contra PostgreSQL real | PENDIENTE |
| F2-RUN | `test-runner` | haiku | — (solo lectura) | Build, tests, `docker compose up`, `trivy fs --scanners license .` | Resumen con resultados reales | PENDIENTE |
| F2-DOC | `docs-scribe` | haiku | `docs/API_FASE2.md`, `docs/ARCHITECTURE_MAP.md`, `docs/STATE.md`, `docs/CHANGELOG.md`, `docs/RESULTADOS_QA.md` | Documentación de API y registros de cierre | Registros actualizados con datos reales | PENDIENTE |
| F2-SEC | `security-qa-reviewer` | opus | revisión de `tools/importer`, hook `.claude/hooks/block-main-edits.sh` y fase 2 | Dictamen | Dictamen `APROBADO` requerido antes de merge a `develop` | PENDIENTE |

## 6. Pendientes del dueño

1. Marca y paleta definitiva (la fase 2 usa paleta neutral provisional, sin logo oficial).
2. `docs/DESIGN_SYSTEM.md` inexistente (puerta de fase 1 no cerrada).
3. Matriz legal (`docs/MATRIZ_CUMPLIMIENTO.md`) sin validar con asesoría ni UTA.
4. User-Agent de `tools/importer` con contacto: PENDIENTE (no usar datos de contacto sin autorización).
5. Licencias de paquetes NuGet de tests sin verificar por `trivy`.
6. Actualizar `develop` (está en el commit inicial `b8c5f71`, sin reglas de gobierno ni hook de candado). Cuándo hacerlo: PENDIENTE.
7. Confirmar o descartar CQRS / Paramore.Brighter en fase 2 (ver §3).
8. Versiones exactas de SDK .NET, Node y Angular minor (ver §2).
9. Campos y paginación de `POST /api/admin/usuarios` y `GET /api/auditoria` (ver §4).

## 7. Decisiones de proceso

- **Sin integración continua (CI).** Decisión del dueño en el kickoff; prevalece sobre el plan §10, que menciona CI. No crear `.github/workflows`.
- Rama `feat/fase-2-base` creada desde `feat/orden-001` (no desde `develop`).
- Flujo Git según `AGENTS.md` §7: commits atómicos, `git push` a `origin` tras cada commit validado, merge `--no-ff` a `develop` solo con tests en verde, `trivy` sin hallazgos prohibidos y dictamen `APROBADO`.

## 8. Cómo retomar

1. Esperar la orden del dueño.
2. Lanzar F2-BE y F2-FE en paralelo sobre `feat/fase-2-base`.
3. Continuar con F2-QA, luego F2-RUN, F2-DOC y F2-SEC.
