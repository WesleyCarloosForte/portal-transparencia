# Estado del proyecto — `TransparenciaPuertoAdela`

- **Última actualización:** `2026-12-16` (hora de Paraguay)
- **Rama integradora:** `develop`
- **Estado general:** `FASE 3 EN CURSO — PAUSADA por Dalvi en punto estable; 2 pruebas fallando`
- **Ola actual:** Fase 3 (vertical completo de una nómina). Plan: `docs/PLAN_FASE_3.md` (APROBADO por Dalvi con cambios; D1-D9 decididas el 2026-12-15). Rama de trabajo: `feat/fase-3-nomina` desde `develop` `4e5ad8a`; último commit de código `e691755` (wip). Detalle para retomar: sección "Cómo retomar" al final.
- **Fase 2:** `CERRADA E INTEGRADA` en `develop` (merge `--no-ff` `4e5ad8a`), dictamen `F2-SEC` APROBADO (`docs/RESULTADOS_QA.md`, sección F2-CLOSE). La pausa anterior queda superada.

---

## Resumen de avance por ola

| Ola | Descripción | Estado | Rama / Merge |
|---|---|---|---|
| Kickoff | Entrevista inicial y definición de `PLAN_MAESTRO.md` | Completado (2026-12-14) | — |
| Orden 001 | Auditoría, docs iniciales y spike de inventario | Cerrada con dictamen F2-SEC APROBADO (`docs/RESULTADOS_QA.md`, F2-CLOSE). Detalle de cada tarea OR1-01 a OR1-08 en `docs/BACKLOG.md`: sin cambios en esta actualización | `feat/orden-001`; integrada en `develop` vía Fase 2 |
| Fase 2 | Base técnica: API, Angular, PostgreSQL, migraciones, login, roles, contenedores | **Completada, aprobada e integrada en `develop`** (`F2-BE`, `F2-FE`, `F2-QA`, `F2-RUN`, `F2-DOC`, `F2-SEC: APROBADO`). `.NET` `17/17` unit + `60/60` int + `4/4` reg + `185/185` importer; `web` build 0 err + `21/21` Vitest; E2E Playwright `2/2` idempotentes; `trivy` 0 hallazgos prohibidos | `feat/fase-2-base` → merge `--no-ff` `4e5ad8a` en `develop` |
| Fase 3 | Vertical completo de una nómina (admin -> aprobación -> publicación -> búsqueda/descarga) | **EN CURSO, PAUSADA por Dalvi**. Hecho: permisos, contratos, dominio, persistencia y migración `Fase3Nomina`, siembra de módulos, pantallas públicas y admin, validación de archivos, endpoints admin/públicos, almacén privado, nginx y compose. Pruebas: unitarias 130/130, regresión 5/5, integración 113/115 (2 fallan), Angular build OK y 73/73. Pendiente: arreglar 2 pruebas, E2E, accesibilidad, trivy, compose completo, nóminas reales y dictamen. No cerrada | `feat/fase-3-nomina` (desde `develop` `4e5ad8a`); último commit `e691755` |
| Ola 0 | Infraestructura base, solución, BD PostgreSQL y validación inicial | Absorbida por Fase 2 según plan (solución, PostgreSQL y compose ya creados) | — |

---

## Bloqueos / Decisiones abiertas

- **Decisiones de Dalvi (Fase 3, 2026-12-15):** D1-D9 tomadas en `docs/PLAN_FASE_3.md` §11. Preguntas con valor PROVISORIO — revisar: P2, P3, P5, P6, P7, P9, P10, P11. Cerradas: P1, P4, P8.
- Corrida acotada contra puertoadela.gov.py realizada el 2026-12-14 (`ley-5189-2014`, 200, robots.txt respetado, 2 s entre peticiones); la corrida completa del sitio no está hecha.
- User-Agent de `tools/importer` con contacto PENDIENTE; no usar datos de contacto sin autorización expresa del dueño.
- Nada publicado.
- Sin integración continua (CI) por decisión del dueño; no crear `.github/workflows` (prevalece sobre el plan §10).
- Matriz legal (`docs/MATRIZ_CUMPLIMIENTO.md`) sin validar con asesoría ni UTA.
- Marca y paleta definitiva PENDIENTE del dueño; la fase 2 usa paleta neutral provisional sin logo. `docs/DESIGN_SYSTEM.md` inexistente (puerta de fase 1 no cerrada).
- Mapa rol→permisos (`Security/Autorizacion/MapaPermisos.cs`) PROVISIONAL: validar por el dueño. Fase 3 agrega `publications.publish` y `publications.retire`, otorgados con `publications.write` (D2, D3, D9).
- CQRS / Paramore.Brighter: IMPLEMENTADO en fase 2 (Brighter 10.8.2, MIT) para comandos de Security (login, logout, configurar/activar MFA, crear usuario); lecturas sin Brighter. Contradice el plan §3 de fase 2 (que decía sin Brighter). PROVISORIO — revisar; pendiente confirmación del dueño.
- `develop` integra la fase 2 (merge `4e5ad8a`). El commit `b8c5f71` que figuraba como inicial ya no es el estado de `develop`.
- Versiones: resueltas en fase 2 (.NET SDK 10.0, EF Core 10.0.16, Npgsql 10.0.4, Angular 22.3.3, TypeScript 6.0.3, Node 24, Vitest 5.1.2). Ver `docs/PLAN_FASE_2.md` §2.
- Campos de `POST /api/admin/usuarios` resueltos (`{email, nombre, password, roles[]}`, password inicial provisional). Filtros de `GET /api/auditoria` definidos en `docs/API_FASE2.md`.
- Discrepancia de cookies resuelta en `docs/API_FASE2.md` (`portal.sid` sesión, `portal.af` secreto Antiforgery, `XSRF-TOKEN` solicitud) y `TimeProvider` cableado en `portal.sid` y `SecurityStampValidator`.

### Pendientes provisorios (para Fase 3 y registros)

- `docs/PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` (línea 60) y `docs/PLAN_FASE_2.md` (línea 40): marcar Brighter como PROVISORIO (L31). No aplicado en esta actualización.
- `docs/BACKLOG.md` W2-04 y W2-05 usan `/api/v1/...` y `PATCH`; el plan usa `/api/admin/...` y `/api/publico/...` con `PUT` (D6 decidida: se mantiene `/api` y `PUT`). BACKLOG sin cambiar: tarea aparte.
- `docs/BACKLOG.md` W2-04 exige `publications.publish`; D3 decidida: el permiso existe.
- Fecha de cierre de Fase 2: `docs/RESULTADOS_QA.md` (F2-CLOSE) y `docs/CHANGELOG.md` 0.2.0 registran `2026-12-16` (UTC). Esta actualización usa `2026-12-15` (hora de Paraguay). Revisar la coherencia de fechas.
- `docs/RESULTADOS_QA.md` secciones OR1, OR1b y OR1c dicen "Dictamen PENDIENTE" en algún punto; el dictamen F2-SEC (F2-CLOSE) cubre Orden 001 y Fase 2. Revisar la contradicción.
- Observación informativa de F2-SEC: 45 paquetes `devDependencies` de build de Angular CLI con licencias MPL-2.0, ISC, BSD, CC-BY-4.0 y BlueOak-1.0.0, fuera del runtime de Nginx. Registro en `AGENTS.md` §4 pendiente si el dueño lo requiere.
- Nómina real: D8 decidida (pruebas con zip local en solo lectura). Permiso para publicar declarado por Dalvi (2026-12-15). Autorización escrita del municipio: no consta en el repo (PMP:271; BACKLOG W2-10).

### Riesgos conocidos de fase 2 (no bloquean)

- Tests de integración intermitentes en paralelo (posible estado estático de Brighter, no verificado; mitigado con `DisableTestParallelization`).
- Sin recuperación de MFA (códigos de respaldo ni reinicio).
- Sin protección de replay TOTP; clave del autenticador sin cifrar.
- `ForwardedHeaders` confía en redes privadas: no publicar el puerto de la API en producción.
- Mensajes de Identity en inglés.
- Sin endpoints para desactivar ni editar usuarios.
- Migración inicial con SQL de trigger de inmutabilidad agregado a mano.
- Contraste de colores y accesibilidad (WCAG 2.2 AA) no medidos con herramienta.
- CSP con `style-src 'unsafe-inline'` (necesario por Angular).

---

## Decisiones de Dalvi — Fase 3 (2026-12-15)

- **D1:** publicar nóminas tal cual, con cédula y correo (permiso declarado por Dalvi); sin versión pública derivada; descarga del original byte a byte; advertencia de fórmulas solo en la vista previa.
- **D2:** sin regla de dos personas; `publications.write` otorga `publications.approve`, `publications.publish` y `publications.retire`; el mismo usuario completa el flujo (prueba obligatoria).
- **D3:** `publications.publish` es constante propia, otorgada junto con `publications.write` en un único mapa de permisos.
- **D4:** responsable de área limitado a lo propio; el rol global ve todo (recomendación, no objetada).
- **D5:** retirar, corregir o publicar sin motivo obligatorio; ficha retirada con aviso "retirada", sin descarga y sin mostrar motivo; la auditoría registra quién, qué y cuándo.
- **D6:** se mantiene `/api` y los verbos `PUT` (recomendación, no objetada).
- **D7:** `scan_status` ahora y escáner antes de producción (recomendación, no objetada).
- **D8:** pruebas de integración y E2E con nóminas reales leídas de una ruta local configurable `NOMINAS_ZIP_PATH` (nombre PROVISORIO), en solo lectura; se omiten si la ruta no existe; unitarias con fixtures sintéticas; nunca se commitean datos reales.
- **D9:** (a) `archived` terminal, sin desarchivado; (b) al archivar, la versión de trabajo queda congelada (PROVISORIO, revisar); (c) un solo retiro: `archivar` con `publications.retire`, sin motivo obligatorio.

## Cómo retomar (Fase 3, pausada 2026-12-16)

- **Rama:** `feat/fase-3-nomina`. Último commit de código: `e691755` (wip: pruebas de endpoints; 2 fallan).
- **Commits de Fase 3:** `9020cb1` permisos; `cd2556d` contratos; `676cc85` dominio; `cab0239` persistencia y migración `20261216025831_Fase3Nomina`; `37138ab` fix de siembra concurrente bajo advisory lock + regresión; `e5d37a0`, `bc143f6`, `9cd6d59` pantallas públicas y admin (`web/src`); `785bbf0` validación de archivos y handlers Brighter; `5a8e2c4` endpoints admin/públicos, almacén, nginx y compose; `e691755` wip pruebas de endpoints.
- **Archivos clave (`src/TransparenciaPuertoAdela.*`):** `Api/Almacenamiento/AlmacenArchivosLocal.cs`; `Api/Endpoints/{AdminArchivos,AdminModulos,AdminPublicaciones,Publico}Endpoints.cs`; `Api/Infraestructura/Respuestas.cs`; `Domain/Archivos/Validacion/` y `Domain/Archivos/Csv/`; `Domain/Casos/{SubirArchivo,TransicionPublicacion,EditarPublicacion,ActualizarModulo}Handler.cs`; `Persistence/Siembra/SembradorModulos.cs`; `tests/integration/.../Fase3/EndpointsFase3Tests.cs`; `web/src/app/features/publico/`; `web/nginx.conf`; `docker-compose.yml`.
- **Variables nuevas:** `ARCHIVO_TAMANO_MAXIMO_BYTES`, `LIMITE_PUBLICO_PETICIONES` (120), `LIMITE_PUBLICO_VENTANA_SEGUNDOS` (60).
- **Contrato:** `versionEsperada` = `tokenConcurrencia`. Errores en `extensions.codigo` del ProblemDetails: 400 `validacion`, `archivo_invalido`, `codificacion_no_confirmada`, `csrf_invalido`; 401 `no_autenticado`; 403 `prohibido`; 404 `no_encontrado`; 409 `version_desactualizada`, `transicion_invalida`, `estado_terminal`, `trabajo_abierto`, `ciclo_modulos`, `ya_archivado`, `slug_duplicado`, `conflicto`; 413 `archivo_demasiado_grande`; 429 `limite_peticiones`.
- **Pruebas (última corrida, Docker, PostgreSQL 17):** unitarias 130/130; regresión 5/5; integración 113/115 con 2 fallas en `EndpointsFase3Tests` (ver `docs/RESULTADOS_QA.md`, F3-PAUSA). Angular build sin errores y 73/73 (no probado contra la API real).
- **Causa de las 2 fallas:** sin confirmar. Hipótesis: excepción no capturada en el PUT que `UseExceptionHandler` no registra en el log. Aisladas pasan; en clase o suite completa fallan.
- **Comandos:**
  - Backend: `docker run --rm --network <red> -e TEST_POSTGRES="Host=<pg>;Username=postgres;Password=<clave>;Database=postgres" -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet test TransparenciaPuertoAdela.slnx --nologo` (requiere un contenedor `postgres:17` propio en esa red; para lo pendiente agregar `--filter EndpointsFase3Tests`).
  - Web: `docker run --rm -v "$PWD/web":/app -w /app node:24-alpine sh -c "npm ci --no-audit --no-fund && npm run build && npm test -- --watch=false"`.
  - Stack: `cp .env.example .env`, completar `POSTGRES_PASSWORD`, `ADMIN_EMAIL` y `ADMIN_PASSWORD`; `docker compose up -d --build`; MFA en el primer login.
- **Decisiones vigentes:** D1-D9 (sección "Decisiones de Dalvi — Fase 3"; detalle en `docs/PLAN_FASE_3.md` §11). No cambian.
- **Reparto:** Opus solo planifica y delega. Haiku redacta y corre pruebas. Sonnet programa.
- **Siguiente paso exacto:** `backend-implementer` (sonnet) corre la clase `EndpointsFase3Tests` completa, captura la excepción real de las 2 fallas y las corrige; después se sigue con el orden de abajo.
- **Próximos pasos, en orden:**
  1. Arreglar las 2 pruebas fallando (`backend-implementer`, sonnet). Regresión permanente si es bugfix.
  2. Unir pantallas y API con compose en un proyecto aislado: mensajes por `codigo` (Windows-1252 sin confirmar y 409), descargas, archivo de casi 25 MB por nginx, recrear la API sin perder archivos.
  3. Auditar `publicacion_reemplazada` como evento propio (hoy va en el detalle de `publicaciones.publicada`).
  4. Probar con nóminas reales del zip local, solo lectura, ruta configurable, sin commitear datos (`qa-implementer`, sonnet).
  5. E2E, accesibilidad y `trivy`.
  6. Revisión final de un Sonnet sobre un resumen; Opus solo ante un problema serio de seguridad. Dictamen antes del merge.
  7. Merge a `develop` solo con todo en verde y orden de Dalvi.
