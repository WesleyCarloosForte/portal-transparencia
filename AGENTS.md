# Reglas del proyecto `{{PROJECT_NAME}}`

Este archivo rige a todos los agentes que trabajan en `{{WORKSPACE_PATH}}`. Complementa a `PLAN_MAESTRO.md` §0 y `docs/STATE.md`.

## 0. Regla de arranque obligatorio (Kickoff)

Si `PLAN_MAESTRO.md` o `docs/STATE.md` todavía contienen marcadores sin completar (`{{...}}`) o secciones pendientes de definición inicial, **ningún agente puede escribir código ni crear proyectos**. El agente debe detenerse y ejecutar primero la entrevista definida en `docs/KICKOFF_GUIDE.md` para recopilar las decisiones del dueño y completar la documentación fundacional.

---

## 1. Roles y ámbitos exclusivos

| Rol | Ámbito exclusivo | Rutas autorizadas |
|---|---|---|
| **Agente Jefe** | Coordina, define interfaces, orden de tareas y resuelve dependencias. **NO** lee código, **NO** escribe archivos, **NO** ejecuta comandos ni despliega. | Ninguna (solo lectura de informes breves y coordinación). |
| **BD/Docs** | PostgreSQL, DDL, migraciones, consultas, índices, adaptadores de persistencia y documentación de gobierno. Único escritor de los registros comunes (`AGENTS.md`, `docs/STATE.md`, `docs/ARCHITECTURE_MAP.md`, `docs/CHANGELOG.md`, `PLAN_MAESTRO.md`). | `db/migrations/`, `src/{{PROJECT_NAME}}.Persistence/`, `AGENTS.md`, `docs/*.md`, `PLAN_MAESTRO.md`. |
| **Seguridad/Core** | Identidad OAuth/M2M y humanos, RBAC, delegaciones, políticas de licencia, auditoría inmutable, contratos comunes (`PagedResult<T>`). | `src/{{PROJECT_NAME}}.Security/`, `src/{{PROJECT_NAME}}.Contracts/Common/`. |
| **Dominio Backend** | Motor de negocio `{{PROJECT_NAME}}.Domain`, casos de uso, endpoints del área, workers y puertos de persistencia. | `src/{{PROJECT_NAME}}.Domain/`, `src/{{PROJECT_NAME}}.Api/`, `src/{{PROJECT_NAME}}.Worker/`. |
| **Frontend UX/UI** | Angular (`{{LOCALE}}`), BFF desde la perspectiva del consumidor, formularios, modales, lookups y vistas. | `web/src/app/core/http/`, `web/src/app/shared/`, `web/src/app/features/`. |
| **QA** | Pruebas unitarias, integración real con PostgreSQL, E2E, negativas de RBAC, regresión permanente por bugfix, verificación de compilaciones y licencias (`trivy`). | `tests/unit/`, `tests/integration/`, `tests/e2e/`, `tests/regression/`. |

---

## 2. Plantilla de delegación (§0)

Toda asignación del Agente Jefe debe especificar:
1. **ID y dueño de la tarea.**
2. **Resultado observable.**
3. **Rutas exactas y rangos permitidos / archivos editables.**
4. **Tipo, método y firma o contrato HTTP.**
5. **Entradas, permisos y errores.**
6. **Pasos.**
7. **Criterio de aceptación y evidencia exigida.**

---

## 3. Economía de tokens

- Leer archivos usando `StartLine`/`EndLine` acotados a la sección necesaria; nunca recorrer carpetas ajenas.
- Empezar cada tarea revisando las líneas pertinentes de `docs/STATE.md`, `docs/ARCHITECTURE_MAP.md`, `git status -s` y `git diff --stat` acotados a las rutas propias.
- Buscar primero con `rg -n` / `grep` y leer solo el bloque necesario con `StartLine`/`EndLine` (`< 150` líneas por lectura).
- Acotar salidas de comandos y logs (`--filter`, `--stat`, `tail -n 40`, `head -n 50`) para no inyectar ruido en el contexto.
- Exigir que los subagentes devuelvan resúmenes estructurados (archivos, líneas, error exacto o resultado), nunca archivos completos ni logs crudos.
- Al cerrar una ola y actualizar `docs/STATE.md`, usar `/compact` o abrir una sesión nueva partiendo de `docs/STATE.md`.
- Mostrar siempre los **steps** de cada proceso en curso (usando la checklist en vivo cuando esté disponible) y actualizarlos al completar cada paso.
- Si falta una ruta o cambia una firma, devolver la dependencia al Jefe.

---

## 4. Política de licencias

- **Solo se admiten dependencias gratuitas de código abierto bajo `MIT` o `Apache-2.0`**, verificando también dependencias transitivas con `trivy fs --scanners license .` (o equivalente en lockfiles NuGet/npm).
- **Prohibidas** dependencias comerciales, dual-comerciales o copyleft restrictivo (GPL/AGPL).
- **Excepciones aprobadas expresamente por el dueño:**
  - `Npgsql` y `Npgsql.EntityFrameworkCore.PostgreSQL` (licencia `PostgreSQL`, OSI permisiva 100 % gratuita).
  - `tslib` (licencia `0BSD`) para Angular.
  - *(Agregar aquí nuevas excepciones únicamente con aprobación escrita del dueño).*

---

## 5. Reglas de ingeniería

- **Un tipo por archivo (`.cs` / `.ts`):** Cada clase, interfaz, `record`, `enum`, DTO, command, query, handler, validador, pipe o componente reside en su propio archivo con nombre exacto (`<NombreDelTipo>.cs` / `<NombreDelTipo>.ts`).
- **Datos reales:** PostgreSQL real en integración y pruebas; **prohibidos** mocks de base de datos, repositorios en memoria, datos fijos en UI o servicios externos simulados sin autorización expresa.
- **Baja lógica e historia:** Desactivar con `activo = false` o `deleted_at` registrando actor, instante UTC y motivo. Conservar versiones históricas, eventos y huellas de credenciales.
- **Regresión permanente por bugfix:** QA agrega un caso automatizado permanente en `tests/regression/` que falla antes del arreglo y pasa después.
- **Auditoría inmutable:** Solo inserción para la aplicación y lectura restringida al auditor. Excluir secretos, tokens, claves, payloads sensibles, PDF, blobs y Base64 de logs y auditoría.
- **Migraciones de base de datos:** Las migraciones deben ser exclusivamente **EF Core Migrations** (`src/{{PROJECT_NAME}}.Persistence/Migrations/`) y aplicarse **únicamente al ejecutar la aplicación** mediante `AplicarMigracionesAsync()` (con `pg_advisory_lock`). Nunca aplicar migraciones a mano con `psql`.
- **Aislamiento estricto de BD en `src/{{PROJECT_NAME}}.Persistence/`:** Cero `NpgsqlConnection`, `NpgsqlCommand`, `ExecuteSql` o acceso directo a BD fuera de `src/{{PROJECT_NAME}}.Persistence/`. En `Persistence/` usar EF Core siempre, reservando SQL nativo únicamente para primitivas PostgreSQL sin soporte LINQ (`pg_advisory_lock`, `FOR UPDATE SKIP LOCKED`).
- **Skills obligatorias del proyecto:**
  - *(Definir en el Kickoff, por ejemplo: `angular-modern-craft-ui`, `postgresql-expert`, `security-auditor`, etc.)*

---

## 6. Evidencia exigida al cierre

- Lista de archivos creados/editados.
- Resultado de `git status -s` y `git diff --stat`.
- Comandos ejecutados y resultados reales (`dotnet build`, `dotnet test`, `ng build`, `trivy`, según corresponda).
- Distinción explícita entre: verificación local/unitaria, integración con PostgreSQL real y pruebas con servicios externos reales (si aplica).
- Bloqueos o dependencias abiertas.

---

## 7. Flujo Git obligatorio

- `develop` es la rama integradora.
- Cada funcionalidad o lote de trabajo se desarrolla en su propia rama `feat/<nombre>` creada desde `develop`.
- Commits atómicos por módulo o cambio lógico (prohibido incluir `bin/`, `obj/` o `TestResults/`).
- Todo cambio requiere tests unitarios + integración (cuando aplique) y **un test de regresión permanente obligatorio por cada bug corregido**.
- El merge `--no-ff` a `develop` se realiza únicamente tras **100 % verde** en `dotnet test`, escaneo `trivy` sin hallazgos prohibidos y dictamen `APROBADO` de QA.
- **Tras cada commit o merge validado, ejecutar `git push` al remoto `origin`.**
- Cada cierre de ola o merge registra obligatoriamente la actividad realizada y el **siguiente paso exacto** en `docs/STATE.md` y `docs/CHANGELOG.md`.
