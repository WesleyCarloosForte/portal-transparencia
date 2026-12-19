# Backlog — `TransparenciaPuertoAdela`

Ordenado por las fases del plan detallado (§10) y las olas de `PLAN_MAESTRO.md` §4. Responsables según `AGENTS.md` §1.1. Toda tarea se asigna con la plantilla de `AGENTS.md` §2 y cierra con la evidencia de §6. Nada se marca hecho sin build/test reales.

**Leyenda de responsables:** `arch` = architect-reviewer (opus) · `secqa` = security-qa-reviewer (opus) · `be` = backend-implementer (sonnet) · `fe` = frontend-implementer (sonnet) · `imp` = importer-implementer (sonnet) · `qa` = qa-implementer (sonnet) · `docs` = docs-scribe (haiku) · `run` = test-runner (haiku).

**Estados:** Pendiente · En curso · Hecho (con evidencia en `docs/RESULTADOS_QA.md`).

---

## Orden 001 — Auditoría y spike de inventario (fase 0)

| ID | Historia | Resp. | Criterio de aceptación | Estado |
|---|---|---|---|---|
| OR1-01 | Como Jefe, quiero un inventario real del repo para decidir reutilizar/iniciar. | arch | `docs/ESTADO_INICIAL.md` con árbol, qué existe/no, skills/agentes, riesgos y decisión justificada. | En curso |
| OR1-02 | Como equipo, quiero backlog, matriz de cumplimiento, plan de importación y plantilla QA. | arch / docs | `docs/BACKLOG.md`, `docs/MATRIZ_CUMPLIMIENTO.md`, `docs/PLAN_DE_IMPORTACION.md`, `docs/RESULTADOS_QA.md` creados; sin obligaciones ni resultados inventados. | En curso |
| OR1-03 | Como Jefe, quiero el mapa de arquitectura con la herramienta de importación. | arch | `docs/ARCHITECTURE_MAP.md` con sección "Herramientas" (`tools/importer/`). | En curso |
| OR1-04 | Como equipo, quiero un spike de inventario de **una** página semilla que genere manifiesto JSONL/CSV. | imp | `tools/importer/` produce `manifest.jsonl` y `manifest.csv` con los campos de `docs/PLAN_DE_IMPORTACION.md` §4; solo HEAD/GET de metadatos; respeta allowlist, robots.txt, 1 petición concurrente y pausa ≥ 2 s. | Pendiente |
| OR1-05 | Como QA, quiero pruebas del spike: dominio, SSRF, duplicados y límite de peticiones. | qa | Pruebas automatizadas contra servidor HTTP local verifican: rechazo de dominio fuera de allowlist; rechazo de IP privada/loopback/link-local, también tras redirección; marca `duplicate_of`; pausa ≥ 2 s y concurrencia 1; timeout y tamaño máximo. | Pendiente |
| OR1-06 | Como Jefe, quiero comandos y resultados reales del spike. | run | Salida real de las pruebas en `docs/RESULTADOS_QA.md`; corrida contra el sitio real registrada solo si se hizo (máquina del dueño). | Pendiente |
| OR1-07 | Revisión de seguridad del spike. | secqa | Dictamen `APROBADO` / `OBSERVADO` sobre SSRF, allowlist y límites. | Pendiente |
| OR1-08 | Registrar cierre de Orden 001. | docs | `docs/STATE.md` y `docs/CHANGELOG.md` con actividad y siguiente paso exacto. | Pendiente |

---

## Ola 0 — Infraestructura y esqueleto verificable (fase 2, parte técnica)

| ID | Historia | Resp. | Criterio de aceptación | Estado |
|---|---|---|---|---|
| W0-01 | Contratos de arquitectura de Ola 0 (dependencias entre los 6 proyectos, puertos, variables de entorno, health endpoints). | arch | ADR breve en `docs/` aprobado por el Jefe; sin proyectos vacíos sin propósito. | Pendiente |
| W0-02 | Solución `.sln` y `.csproj` (Api, Worker, Contracts, Domain, Persistence, Security) en `net10.0`. | be | `dotnet build` en verde (vía contenedor SDK .NET 10); referencias según W0-01. | Pendiente |
| W0-03 | Proyectos de prueba `tests/unit`, `tests/integration`, `tests/regression` (xUnit) referenciando la solución. | qa | `dotnet test` corre (aunque con pocas pruebas) y reporta resultado real. | Pendiente |
| W0-04 | `ApplicationDbContext` + migración inicial EF Core y `AplicarMigracionesAsync()` con `pg_advisory_lock` al arrancar la API. | be | Prueba de integración con PostgreSQL real: dos arranques concurrentes aplican la migración una sola vez; `__EFMigrationsHistory` correcto. | Pendiente |
| W0-05 | Health checks: `/health/live` y `/health/ready` (ready verifica PostgreSQL). | be | Prueba de integración: `ready` = 200 con BD arriba y ≠ 200 con BD caída. | Pendiente |
| W0-06 | Worker mínimo (BackgroundService) con health/log de arranque; Paramore.Brighter solo si W0-01 lo justifica. | be | Contenedor Worker arranca y queda `healthy`; licencia de Brighter y transitivas verificada con `trivy`. | Pendiente |
| W0-07 | Esqueleto Angular 22 en `web/` (standalone, `es-PY`, TS estricto, rutas lazy, `core/http`, `shared`, `features`). | fe | `ng build` en verde (vía contenedor Node); página de inicio neutra sin logo hasta tener material aprobado. | Pendiente |
| W0-08 | Docker Compose completo: `postgres` (5432), `api` (5080), `worker`, `web` (4200); Dockerfiles multi-stage; `depends_on` con `condition: service_healthy`. | be / fe | `docker compose up` deja los 4 servicios `healthy`; credenciales en `.env` ignorado + `.env.example` versionado; se retira la contraseña literal de `docker-compose.yml`. | Pendiente |
| W0-09 | Escaneo de licencias `trivy fs --scanners license .` (vía contenedor). | run | Sin licencias prohibidas; excepciones solo las de `AGENTS.md` §4. | Pendiente |
| W0-10 | Revisión y dictamen de Ola 0. | secqa | `APROBADO` antes del merge `--no-ff` a `develop`. | Pendiente |
| W0-11 | Registro de cierre de ola. | docs | `STATE`, `CHANGELOG`, `ARCHITECTURE_MAP`, `RESULTADOS_QA` actualizados. | Pendiente |

---

## Fase 1 — Gobierno y diseño (en paralelo con Ola 0, sin código)

| ID | Historia | Resp. | Criterio de aceptación | Estado |
|---|---|---|---|---|
| F1-01 | Matriz de cumplimiento verificada con UTA/legal. | docs (registro) + dueño/UTA | Cada fila con artículo, plazo y fuente oficial verificados; ninguna marcada "cumple" sin evidencia. | Pendiente (externo) |
| F1-02 | `docs/DESIGN_SYSTEM.md`: tokens del plan §3.2 marcados como propuesta, tipografía, componentes §3.4. | fe / arch | Contrastes WCAG AA medidos (no supuestos); aprobación de marca registrada. | Pendiente |
| F1-03 | Recibir escudo/logo oficial y validación de paleta. | dueño | Material aprobado en el repo; hasta entonces no se usa logo. | Bloqueado (externo) |
| F1-04 | Diseño de datos (modelo §5) y ADR de módulos backend. | arch | ADR aprobado; entidades del vertical de nómina definidas. | Pendiente |

---

## Ola 1 — Seguridad base, auditoría y catálogos (fase 2)

| ID | Historia | Resp. | Criterio de aceptación | Estado |
|---|---|---|---|---|
| W1-01 | ASP.NET Core Identity con cookies HTTP-only, CSRF, bloqueo por intentos y caducidad de sesión. | be | Pruebas de integración de login/logout/CSRF con PostgreSQL real. | En curso (F2-CLOSE: login y MFA en E2E 2/2; prueba explícita de CSRF y bloqueo no consta) |
| W1-02 | MFA obligatorio para administradores (configurable por entorno). | be | Prueba: admin sin MFA no accede al panel en modo producción. | En curso (F2-CLOSE: activación y re-login MFA en E2E 2/2; prueba admin sin MFA no consta) |
| W1-03 | Roles y permisos finos (`modules.*`, `publications.*`, `imports.*`, `audit.view`, `users.manage`) verificados en la API. | be | Pruebas negativas de RBAC por endpoint. | En curso (F2-CLOSE: permisos como claims y guards Vitest; pruebas negativas por endpoint no constan) |
| W1-04 | `audit_events` append-only sin secretos ni payloads. | be | Prueba: la aplicación no puede actualizar/borrar eventos; no se registran contraseñas/tokens. | En curso (F2-CLOSE: trigger de inmutabilidad en migración; prueba de UPDATE/DELETE no consta) |
| W1-05 | Catálogo `modules` configurable (jerarquía sin ciclos, slug único, ocultar ≠ borrar). | be | Pruebas unitarias de ciclos/slug e integración de persistencia. | Pendiente — sumado a Fase 3 (W1-05 en la tabla de Fase 3; `docs/PLAN_FASE_3.md` §7) |
| W1-06 | Catálogo `legal_requirements` (solo datos verificados; `verified_at` NULL si no). | be | Ningún registro sembrado con datos no verificados. | Pendiente |
| W1-07 | Login y shell del panel `/admin` en Angular. | fe | E2E de login; rutas admin protegidas también por la API. | En curso (F2-CLOSE: E2E de login 2/2 y guards Vitest; protección por API no consta explícitamente) |
| W1-08 | Revisión y cierre. | secqa / docs | `APROBADO` + docs actualizados. | Pendiente |

---

## Ola 2 — Núcleo de negocio (fases 3 y 4)

### Vertical de nómina (fase 3) — primer hito funcional

| ID | Historia | Resp. | Criterio de aceptación | Estado |
|---|---|---|---|---|
| W1-05 | Catálogo `modules` configurable (jerarquía sin ciclos, slug único, ocultar ≠ borrar). Reasignado desde Ola 1 (L30). | be | Pruebas unitarias de ciclos/slug e integración de persistencia; token de concurrencia en `PUT` y archivar (C14). | Pendiente |
| W2-01 | Modelo `publications`, `files` (SHA-256, fuera del webroot), `publication_files`, `publication_modules`, `publication_revisions`; migración. | be | Integración: archivo duplicado por hash no se duplica; fechas desconocidas = NULL. | Pendiente |
| W2-02 | Carga de archivo: whitelist por firma real, tamaño máximo, nombre de almacenamiento aleatorio, `original_name` conservado. | be | Pruebas: archivo con extensión falsa rechazado; bytes guardados = bytes recibidos (hash). | Pendiente |
| W2-03 | Máquina de estados `draft → in_review → approved → published → archived` + rechazo/corrección. | be | Unitarias de transiciones válidas/ inválidas; cada cambio crea revisión y evento de auditoría. | Pendiente |
| W2-04 | Endpoints admin: `POST/PATCH /api/v1/admin/publications`, `POST /api/v1/admin/publications/{id}/publish`. | be | Negativas: editor sin `publications.publish` recibe 403. | Pendiente |
| W2-05 | Endpoints públicos: `GET /api/v1/public/publications`, `/{id}`, `GET /api/v1/public/files/{id}/download`. | be | Anónimo no ve borradores ni descarga archivos de publicaciones no publicadas (incluido por ID directo / IDOR). | Pendiente |
| W2-06 | Búsqueda inicial (PostgreSQL full-text / trigram sobre título y resumen) con filtros año/período/módulo y paginación `PagedResult<T>`. | be | Integración con datos reales de prueba en PostgreSQL. | Pendiente |
| W2-07 | Panel: plantilla "Nómina" (mes/ejercicio separados de fecha de publicación), vista previa, enviar a revisión, aprobar, publicar con confirmación. | fe | E2E del recorrido admin completo. | Pendiente |
| W2-08 | Público: `/nominas`, ficha `/publicaciones/{slug}-{id}`, botones Ver/Descargar, tabla escritorio / tarjetas móvil 360 px. | fe | E2E: la misma ficha aparece en Nóminas y en los apartados legales vinculados (prueba institucional 2). | Pendiente |
| W2-09 | Pruebas E2E + accesibilidad (teclado, foco, contraste) del vertical. | qa | Playwright en verde; resultados reales en `RESULTADOS_QA.md`. | Pendiente |
| W2-10 | Revisión de seguridad del vertical y cierre. | secqa / docs | `APROBADO`; nómina real **autorizada** visible (requiere material del municipio). | Pendiente |

### Documentos y navegación (fase 4)

| ID | Historia | Resp. | Criterio de aceptación | Estado |
|---|---|---|---|---|
| W2-11 | Índice de transparencia por ley y por tema; rutas `/transparencia/ley-5189`, `/transparencia/ley-5282` desde datos en BD. | be / fe | Slugs configurables, sin condicionales por ley en código. | Pendiente |
| W2-12 | FONACIDE y CGR con filtros año/período (cuatrimestre). | be / fe | Prueba institucional 3 (FONACIDE 2024, 1.er cuatrimestre). | Pendiente |
| W2-13 | Documentos/ordenanzas/resoluciones, MECIP, UTA. | be / fe | Plantillas y filtros con pruebas de consulta ciudadana. | Pendiente |
| W2-14 | Noticias/avisos con archivo histórico por año. | be / fe | Contenido histórico distinguido visualmente. | Pendiente |
| W2-15 | Crear módulo "Obras municipales" desde el panel sin deploy. | be / fe | Prueba institucional 1. | Pendiente |
| W2-16 | SEO básico, sitemap y enlaces estables. | fe | Verificación de rutas y metadatos. | Pendiente |

---

## Ola 3 — Rescate histórico, preproducción y producción (fases 5–8)

| ID | Historia | Resp. | Criterio de aceptación | Estado |
|---|---|---|---|---|
| W3-01 | Extender el spike a todas las semillas del plan §6.1 (solo inventario). | imp | Requiere aprobación de `docs/PLAN_DE_IMPORTACION.md` §7. Reportes `INVENTARIO.csv`, `FALLIDOS.csv`, `ENLACES_HISTORICOS.csv`. | Bloqueado (aprobación) |
| W3-02 | Descarga por streaming, verificación de MIME/firma y SHA-256, staging inmutable `imports/raw/…`. | imp | Reportes `DESCARGAS_EXITOSAS.csv`, `DUPLICADOS.csv`, `hashes.txt`, `RECONCILIACION.md`. | Bloqueado (aprobación) |
| W3-03 | Clasificación configurable (ley, sección, período) con `needs_review`. | imp | Inferencias marcadas; `CLASIFICACION_PENDIENTE.csv`. | Pendiente |
| W3-04 | `import_batches`/`import_items`/`legacy_sources`/`redirect_mappings`; endpoints `import-batches` (crear, validar, aprobar); dry-run idempotente. | be | Prueba institucional 4 (reejecución sin duplicados) y 5 (fallo sin detener lote). | Pendiente |
| W3-05 | Panel de importaciones y revisión humana. | fe | Estados del plan §3.3.7 visibles. | Pendiente |
| W3-06 | Importación aprobada y redirecciones 301 verificadas (fase 6). | imp / be | Control UTA/legal; prueba institucional 6. | Bloqueado (aprobación) |
| W3-07 | Preproducción: seguridad (ASVS), rendimiento medido, accesibilidad, backup y restauración ensayada (fase 7). | secqa / qa / run | Pruebas institucionales 7–10 con evidencia; acta de aprobación institucional. | Pendiente |
| W3-08 | Producción (fase 8): solo con autorización expresa del dueño sobre dominio, DNS y hosting. | dueño + Jefe | Autorización escrita; plan de rollback y responsables documentados. | Bloqueado (autorización) |

---

## Ideas (no aprobadas, no empezadas)

| ID | Idea | Resp. | Criterio de aceptación | Estado |
|---|---|---|---|---|
| IDEA-01 | Pantalla de administrador para exportar e importar una copia completa del sistema, con progreso en tiempo real y reconexión. | dueño (a definir) | Requiere diseño y aprobación del dueño antes de planificarse. | Idea (no aprobada) |
