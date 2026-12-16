# Plan de Fase 2 — Base técnica — `TransparenciaPuertoAdela`

- **Fecha:** 2026-12-14
- **Estado:** PARCIAL. F2-BE y F2-FE hechos (sin commits de fase 2). Cerrada en punto estable por pedido del dueño; **PAUSA** hasta su orden. Pendientes: F2-QA, F2-RUN, F2-SEC.
- **Rama de trabajo:** `feat/fase-2-base` (creada desde `feat/orden-001`, no desde `develop`).
- **Fuente:** `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` §10 (fase 2).

---

## 1. Objetivo y puerta

- **Objetivo (plan maestro §10, fase 2):** API, Angular, PostgreSQL, migraciones, login, roles, contenedores. (El plan menciona también CI; ver §7, sin CI por decisión del dueño.)
- **Entregable medible:** aplicación local con login y migraciones; pruebas de permisos. Estado: aplicación local levantada con `docker compose up` (api, web y postgres healthy, migración aplicada, superadmin sembrado). Pruebas de permisos: unitarias e integración en verde; E2E pendiente (F2-QA).
- **Puerta para continuar a fase 3:** Usuarios/permisos verificados. Estado: NO cumplida todavía (falta F2-QA y F2-SEC).

## 2. Stack

- .NET 10 LTS (SDK 10.0, imagen `sdk:10.0` para pruebas; `aspnet:10.0-alpine` para la API).
- EF Core 10.0.16; Npgsql 10.0.4; Brighter 10.8.2 (MIT).
- Angular 22.3.3; TypeScript 6.0.3; Node 24 (`node:24-alpine`); Vitest 5.1.2.
- PostgreSQL 17 (`postgres:17-alpine` en `docker-compose.yml`).
- Nginx: `nginx-unprivileged` 1.28 para `web/`.
- Todo dockerizado (Docker Compose). Puertos locales: PostgreSQL 5432, API 5080, Angular 4200 (según `docs/CHANGELOG.md` 0.1.0). Publicados solo en `127.0.0.1`.

## 3. Decisiones de seguridad y arquitectura

Tomadas por el jefe donde el plan maestro no decía nada. **Modificables por el dueño.**

| Tema | Decisión |
|---|---|
| MFA | TOTP obligatorio para `superadministrador_tecnico` y `administrador_institucional` |
| Cookie de sesión | HttpOnly, Secure, SameSite=Strict. Nombre PENDIENTE de unificar: `portal.sid` (constante en `Security/Identidad/SeguridadServiceCollectionExtensions.cs`) vs `portal.af` (`Api/Program.cs` y `docs/API_FASE2.md`) |
| Sesión | Deslizante, 30 min |
| CSRF | Cookie `XSRF-TOKEN` + header `X-XSRF-TOKEN` |
| Lockout | 5 intentos fallidos, bloqueo 15 min |
| Rate limit | En el endpoint de login (429) |
| Contraseña | Mínimo 12 caracteres |
| Primer superadmin | Seed desde variables de entorno `ADMIN_EMAIL` / `ADMIN_PASSWORD` |
| Secretos en compose | `POSTGRES_PASSWORD` fuera de `docker-compose.yml`; en `.env` ignorado por git + `.env.example` (HECHO) |
| CQRS / Paramore.Brighter | IMPLEMENTADO: Brighter 10.8.2 (MIT) como command processor en proceso para comandos de Security (login, logout, configurar/activar MFA, crear usuario). Lecturas sin Brighter. Contradice la decisión inicial de este plan (sin Brighter). **PENDIENTE confirmación del dueño.** `docs/CHANGELOG.md` 0.1.0 ya lo registraba como decisión previa |
| Worker | No creado. `src/TransparenciaPuertoAdela.Worker/` solo con `.gitkeep`; no hace falta aún |
| Identidad | ASP.NET Core Identity; claves de Data Protection en BD; migración `20261214185415_Inicial` (Identity snake_case, `auditoria_eventos`, `claves_proteccion_datos`, trigger de inmutabilidad) |
| Auditoría | Append-only (`auditoria_eventos`); lectura restringida a `audit.view` |

### Roles y permisos

- Roles: `superadministrador_tecnico`, `administrador_institucional`, `editor_publicador`, `responsable_area`, `auditor_uta`.
- Visitante = anónimo (sin rol).
- Permisos (claims): `modules.read/write`, `publications.read/write/approve`, `imports.read/write/approve`, `audit.view`, `users.manage`. Mapa en `Security/Autorizacion/MapaPermisos.cs`: **PROVISIONAL, validar por el dueño**.

## 4. Contrato HTTP (prefijo `/api`, camelCase, errores ProblemDetails)

Detalle completo en `docs/API_FASE2.md`. Resumen:

| Método | Ruta | Entrada | Respuesta | Permiso |
|---|---|---|---|---|
| GET | `/api/health` | — | 200 `{estado, baseDatos, version, horaUtc}` · 503 | anónimo |
| GET | `/api/auth/csrf` | — | 204 + cookies (`XSRF-TOKEN` legible; cookie de sesión HttpOnly) | anónimo |
| POST | `/api/auth/login` | `{email, password, codigoMfa?}` | 200 `{requiereMfa, requiereConfigurarMfa, usuario}` · 400 · 401 · 423 (bloqueado) · 429 (rate limit) | anónimo |
| POST | `/api/auth/logout` | — | 204 | autenticado |
| GET | `/api/auth/me` | — | 200 `{id, email, nombre, roles[], permisos[], mfaHabilitado}` · 401 | autenticado |
| POST | `/api/auth/mfa/configurar` | — | 200 `{claveCompartida, uriAutenticador}` · 409 si MFA ya activo | autenticado |
| POST | `/api/auth/mfa/activar` | `{codigo}` | 204 · 400 | autenticado |
| GET | `/api/admin/usuarios?pagina=1&tamano=20` | — | `PagedResult<UsuarioDto>` | `users.manage` |
| POST | `/api/admin/usuarios` | `{email, nombre, password, roles[]}` (password inicial provisional) | 201 `UsuarioDto` · 400 · 403 · 409 | `users.manage` |
| GET | `/api/auditoria?pagina&tamano&accion&actor&resultado&desde&hasta` | filtros opcionales | `PagedResult<AuditoriaEventoDto>` (más reciente primero) | `audit.view` |

Semántica de login: credenciales válidas con MFA activo y sin `codigoMfa` → 200 `requiereMfa=true`, `usuario=null`, sin sesión. Rol con MFA obligatorio sin MFA → sesión limitada (`requiereConfigurarMfa=true`): sin permisos hasta `mfa/activar`.

## 5. Tareas

Dependencias: F2-BE y F2-FE en paralelo (archivos separados); F2-QA después de F2-BE; F2-RUN, F2-DOC y F2-SEC al final, en ese orden. **Orden del dueño pendiente: no lanzar F2-QA ni posteriores hasta recibirla.**

| ID | Dueño (subagente) | Modelo | Rutas | Resultado | Criterio de cierre | Estado |
|---|---|---|---|---|---|---|
| F2-BE | `backend-implementer` | sonnet | solución `.slnx`; `src/` Contracts, Domain, Persistence, Security, Api; `Dockerfile` de Api; `docker-compose.yml`; `.env.example` | EF Core + Npgsql; migración inicial (Identity + auditoría) aplicada al arrancar con `pg_advisory_lock`; Identity, roles, permisos, MFA; auditoría append-only; servicios compose `api` (5080→8080) y `web` (4200→8080) | Build OK; `docker compose up` con health OK y migración aplicada | HECHO (sin commit). Unitarios 17/17, integración 57/57 (PostgreSQL real, contenedor sdk:10.0); `docker compose up` real OK. Sin CI |
| F2-FE | `frontend-implementer` | sonnet | `web/` (Angular 22, standalone, signals, OnPush, es-PY, America/Asuncion); `web/Dockerfile` | Login + MFA; `/admin` con guards por permiso; `/admin/usuarios`; `/admin/auditoria`; inicio público "Portal en construcción"; paleta neutral provisional (sin logo oficial); nginx unprivileged en 8080 con proxy `/api` → `api:8080` y CSP | `npm run build` y tests en contenedor; WCAG 2.2 AA básico | HECHO parcial (sin commit). Build de producción OK y 21 tests OK en contenedor. Accesibilidad WCAG 2.2 AA NO medida con herramienta |
| F2-QA | `qa-implementer` | sonnet | `tests/integration/`, `tests/regression/`, `tests/unit/` | Integración con PostgreSQL real: migración y arranques concurrentes; login ok/falla; lockout; CSRF; MFA obligatorio para admin; negativas RBAC; auditoría registra login. `tools/importer` sigue en 185/185. Pendiente además: E2E front+API en navegador (login, MFA, alta de usuario, auditoría); expiración de sesión de 30 min; filtro desde/hasta de auditoría; regresión; resolver nombre de cookie (`portal.sid` / `portal.af`) | Tests en verde contra PostgreSQL real | PENDIENTE (no iniciada; esperando orden del dueño) |
| F2-RUN | `test-runner` | haiku | — (solo lectura) | Build, tests, `docker compose up`, `trivy fs --scanners license .` (incluye transitivas de Brighter: Polly, Newtonsoft.Json, NJsonSchema, OpenTelemetry; y NuGet de tests) | Resumen con resultados reales | PENDIENTE |
| F2-DOC | `docs-scribe` | haiku | `docs/API_FASE2.md`, `docs/ARCHITECTURE_MAP.md`, `docs/STATE.md`, `docs/CHANGELOG.md`, `docs/RESULTADOS_QA.md` | Documentación de API y registros de cierre | Registros actualizados con datos reales | PARCIAL. `docs/API_FASE2.md` existe; `STATE`, `CHANGELOG`, `ARCHITECTURE_MAP` y este plan actualizados el 2026-12-14. `docs/RESULTADOS_QA.md` NO actualizado (falta resultados de F2-QA y F2-RUN) |
| F2-SEC | `security-qa-reviewer` | opus | revisión de `tools/importer`, hook `.claude/hooks/block-main-edits.sh` y fase 2 | Dictamen | Dictamen `APROBADO` requerido antes de merge a `develop` | PENDIENTE (sin dictamen) |

## 6. Pendientes del dueño

1. Marca y paleta definitiva (la fase 2 usa paleta neutral provisional, sin logo oficial).
2. `docs/DESIGN_SYSTEM.md` inexistente (puerta de fase 1 no cerrada).
3. Matriz legal (`docs/MATRIZ_CUMPLIMIENTO.md`) sin validar con asesoría ni UTA.
4. User-Agent de `tools/importer` con contacto: PENDIENTE (no usar datos de contacto sin autorización).
5. Licencias de paquetes NuGet de tests sin verificar por `trivy` (F2-RUN).
6. Actualizar `develop` (está en el commit inicial `b8c5f71`, sin reglas de gobierno ni hook de candado). Cuándo hacerlo: PENDIENTE.
7. Confirmar o descartar CQRS / Paramore.Brighter en fase 2 (ver §3): ya implementado en comandos de Security.
8. Validar mapa rol→permisos (`MapaPermisos.cs`, PROVISIONAL).
9. Orden de retomar fase 2 (ver §8).

Resueltos en esta fase: versiones exactas de SDK, Node y Angular (§2); campos de `POST /api/admin/usuarios` (§4). Filtros de `GET /api/auditoria` definidos en `docs/API_FASE2.md`.

## 7. Decisiones de proceso

- **Sin integración continua (CI).** Decisión del dueño en el kickoff; prevalece sobre el plan §10, que menciona CI. No crear `.github/workflows`.
- Rama `feat/fase-2-base` creada desde `feat/orden-001` (no desde `develop`). Sin commits de fase 2 todavía.
- Flujo Git según `AGENTS.md` §7: commits atómicos, `git push` a `origin` tras cada commit validado, merge `--no-ff` a `develop` solo con tests en verde, `trivy` sin hallazgos prohibidos y dictamen `APROBADO`.

## 8. Cómo retomar

1. Esperar la orden del dueño.
2. Continuar con F2-QA (E2E y huecos de test), luego F2-RUN (trivy, build, tests), F2-DOC (`RESULTADOS_QA`) y F2-SEC.
3. Merge a `develop` solo tras dictamen `APROBADO`.
