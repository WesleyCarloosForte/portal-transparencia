# Resultados de QA — `TransparenciaPuertoAdela`

Registro de evidencia **real** de build, pruebas, escaneos y revisiones. No se registran resultados que no se hayan ejecutado. Cada entrada distingue: verificación local/unitaria, integración con PostgreSQL real y pruebas contra servicios externos reales (`AGENTS.md` §6).

## Plantilla por tarea

```
## <ID de tarea> — <título>
- Fecha (UTC):
- Rama / commit:
- Entorno: (cloud / máquina del dueño; versiones de herramientas)
- Comandos ejecutados y resultado real:
  - `<comando>` → <resumen: N pasan / N fallan / error exacto>
- Unitarias:
- Integración (PostgreSQL real):
- Servicios externos reales (si aplica):
- Licencias (`trivy fs --scanners license .`):
- Dictamen security-qa-reviewer: APROBADO / OBSERVADO / PENDIENTE
- Pendientes / no verificado:
```

---

## OR1 — Orden 001 (auditoría y spike de inventario)

- **Herramienta:** `tools/importer` (consola .NET 10). Pruebas en `tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests`.
- **Fecha (UTC):** 2026-12-14
- **Rama / commit:** `feat/orden-001`
- **Entorno:** cloud, contenedor Docker `mcr.microsoft.com/dotnet/sdk:10.0`.
- **Comando:** `docker run --rm -v <repo>:/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests` (en el entorno cloud se agregó `--network host`, CA del proxy y variables de proxy solo para el restore NuGet).
- **Resultado final 2026-12-14:** Passed 175, Failed 0, Skipped 0, Total 175.
- **Unitarias / integración local:** tipo unitarias e integración local en loopback (servidores TCP/TLS propios). Sin PostgreSQL (no aplica a este módulo).
- **Servicios externos reales:** sin red externa. NO se ejecutó contra `puertoadela.gov.py`.
- **Historia:**
  - 1ª corrida: 107/107.
  - Revisión de seguridad 1 (`security-qa-reviewer`): APROBADO CON CAMBIOS, 12 hallazgos corregidos; corrida 157/157.
  - Revisión 2: APROBADO CON CAMBIOS, 6 hallazgos corregidos; corrida 174/175 (el test de regresión detectó que no se bloqueaba `::ffff:0:0/96`); corregido → 175/175.
- **Licencias (`trivy fs --scanners license .`):** no ejecutado (trivy no instalado en el entorno).
- **Corrida real del inventario:** no ejecutada.
- **Nota:** los tests de regex que expiran dependen de que el patrón supere 100 ms en la máquina (no medido).
- **Dictamen security-qa-reviewer:** APROBADO CON CAMBIOS en las dos revisiones; hallazgos corregidos (ver Historia). Dictamen final: PENDIENTE.
- **Pendiente:** el dueño ya descargó archivos del portal con Codex en su máquina; la siguiente corrida será inventario/hash de esa copia local, no descarga.
- **Actualización 2026-12-14:** la corrida real sobre el zip y el sitio se registra en OR1c.

---

## OR1b — Gobierno: delegación y hook de bloqueo

- **Fecha (UTC):** 2026-12-14
- **Rama / commit:** `feat/orden-001` (sin commit).
- **Entorno:** no informado.
- **Comandos ejecutados y resultado real:**
  - Auditoría de `model` en `.claude/agents/` → 8/8 agentes con el modelo correcto.
  - Hook `.claude/hooks/block-main-edits.sh`, casos manuales → 5/5 con el exit code esperado.
  - Bloqueo real de Edit/Write desde la sesión principal dentro del repo → verificado.
- **Unitarias:** no aplica.
- **Integración (PostgreSQL real):** no aplica.
- **Servicios externos reales:** no aplica.
- **Licencias (`trivy fs --scanners license .`):** no ejecutado.
- **Dictamen security-qa-reviewer:** PENDIENTE.
- **Pendientes / no verificado:** el hook no cubre escrituras vía Bash. Revisión de `security-qa-reviewer` pendiente.

---

## OR1c — Zip público, recuperación de metadatos y corrida acotada

- **Herramienta:** `tools/importer` (`zip-inventory`, `recover-metadata`), commit `da81e10`.
- **Fecha (UTC):** 2026-12-14
- **Rama / commit:** `feat/orden-001` (sin push).
- **Entorno:** no informado. Tests en Docker `mcr.microsoft.com/dotnet/sdk:10.0`.
- **Comandos ejecutados y resultado real:**
  - `zip-inventory` sobre "Puerto Adela - archivo publico.zip" (lectura en streaming, sin extraer) → 384 archivos + 7 manifiestos; 384/384 SHA-256 recalculados coinciden con el declarado; 0 discrepancias de tamaño; 375 contenidos únicos (8 grupos de duplicado, 17 filas); 62 filas sin título ni año (todas imágenes).
  - `recover-metadata` sobre las 62 → 22 páginas HTML consultadas (22×200, sin adjuntos); títulos recuperados 62 (61 heredados del encabezado de la entrada, 1 del texto del enlace); fecha de la entrada 61; período del documento 0.
  - Corrida acotada `https://puertoadela.gov.py/ley-5189-2014/` → 200, robots.txt respetado, 2 s entre peticiones; 47 documentos; 46 URLs coinciden con el zip; 1 solo en zip (banner png, no clasificado como documento); 27 solo en sitio (páginas/enlaces externos, ningún archivo).
  - `dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests` (Docker) → Passed 185, Failed 0 (antes 175/175). Bug corregido: nombres con ".." dentro del nombre de archivo daban falso "faltante"; con test de regresión.
- **Unitarias:** 185 pasados, 0 fallidos. Sin red.
- **Integración (PostgreSQL real):** no aplica a este módulo.
- **Servicios externos reales:** sí. Corrida acotada contra `puertoadela.gov.py` (ver arriba).
- **Licencias (`trivy fs --scanners license .`):** no ejecutado.
- **Dictamen security-qa-reviewer:** PENDIENTE.
- **Pendientes / no verificado:** User-Agent con contacto PENDIENTE. Nada publicado. Sin push. Las 62 filas se conservan y son publicables (decisión del dueño); año NULL; las de título heredado quedan `needs_review` (ajuste en curso). Corrida completa del sitio no realizada.


---

## F2-CLOSE — Fase 2 Base Técnica + Orden 001 (cierre de ola)

- **Fecha (UTC):** 2026-12-16
- **Rama / commit:** `feat/fase-2-base` → merge `--no-ff` a `develop`
- **Entorno:** macOS host + contenedores Docker (`mcr.microsoft.com/dotnet/sdk:10.0`, `postgres:17-alpine`, `node:24-alpine`, `nginx-unprivileged:1.28`, Playwright Chromium).
- **Comandos ejecutados y resultado real:**
  - `dotnet test TransparenciaPuertoAdela.slnx --nologo` (Docker `sdk:10.0` + `postgres:17` real):
    - `TransparenciaPuertoAdela.UnitTests`: **17/17** (`Passed: 17, Failed: 0, Skipped: 0`)
    - `TransparenciaPuertoAdela.IntegrationTests`: **60/60** (`Passed: 60, Failed: 0, Skipped: 0`)
    - `TransparenciaPuertoAdela.RegressionTests`: **4/4** (`Passed: 4, Failed: 0, Skipped: 0`)
  - `dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests/TransparenciaPuertoAdela.Importer.Tests.csproj` (Docker `sdk:10.0`): **185/185** (`Passed: 185, Failed: 0, Skipped: 0`)
  - `npm run build` (`ng build` en `node:24-alpine` aislado): **0 errores** (`Initial total: 282.51 kB`, `2.436 s`)
  - `npm test -- --watch=false` (Vitest en `node:24-alpine` aislado): **4/4 archivos, 21/21 tests en verde** (`fecha-py.pipe.spec.ts`: 2, `guards.spec.ts`: 6, `auth.service.spec.ts`: 6, `interceptors.spec.ts`: 7)
  - `tests/e2e/run-e2e.sh` (Playwright Chromium contra stack completo `postgres` + `api` + `web` con puertos efímeros aislados `15432`/`15080`/`14200` y `ASPNETCORE_ENVIRONMENT=Development`): **2/2 corridas idempotentes en verde** (Corrida 1: `1 passed`; Corrida 2 sobre mismo volumen: `1 passed (1.9s)`).
- **Unitarias:** `17/17` (.NET) + `185/185` (`Importer.Tests`) + `21/21` (Vitest Angular).
- **Integración (PostgreSQL 17 real):** `60/60` (`IntegrationTests`) + `4/4` (`RegressionTests`).
- **E2E navegador (stack real):** `2/2` corridas idempotentes en Chromium (login, activación MFA TOTP, re-login con MFA, alta de usuario y visualización de auditoría).
- **Licencias (`trivy fs --scanners license .`):** Exit `0` (`UNKNOWN: 0, MEDIUM: 0, HIGH: 0, CRITICAL: 0`). Auditoría `.nuspec` NuGet: `100 %` `MIT`/`Apache-2.0` + `Npgsql` (`PostgreSQL`).
- **Dictamen `security-qa-reviewer` (`F2-SEC`):** **APROBADO** (Orden 001 + Fase 2). Observación informativa: `web/package-lock.json` contiene `45` paquetes `devDependencies` de build de Angular CLI (`MPL-2.0` `lightningcss`, `ISC`, `BSD-*`, `CC-BY-4.0`, `BlueOak-1.0.0`) que **no entran al runtime de Nginx**; pendiente de eventual registro informativo en `AGENTS.md` §4 si el dueño lo requiere.

---

## F3-PAUSA — Fase 3 vertical de nómina (corrida al pausar; NO cerrada)

- **Fecha:** 2026-12-16 (hora de Paraguay).
- **Rama / commit:** `feat/fase-3-nomina`, último commit de código `e691755` (wip). No hay merge.
- **Entorno:** Docker `mcr.microsoft.com/dotnet/sdk:10.0`, `postgres:17` propio en red de Docker, `node:24-alpine`.
- **Comandos ejecutados y resultado real:**
  - `dotnet test TransparenciaPuertoAdela.slnx --nologo` (Docker `sdk:10.0` + `postgres:17`): unitarias **130/130**; regresión **5/5**; integración **113/115**, **2 fallan**.
  - `npm run build` y `npm test -- --watch=false` (Docker `node:24-alpine`): build sin errores; Vitest **73/73**.
- **Unitarias:** `130/130`.
- **Integración (PostgreSQL 17 real):** `113/115`. Fallas en `EndpointsFase3Tests`:
  1. `Modulos_slug_repetido_ciclo_y_token_viejo...`: PUT de módulo con ciclo responde **500** en lugar de **409**.
  2. `Conflictos_409_version_vieja...`: PUT de ficha con `versionEsperada` vieja responde **500** en lugar de **409**.
  - Las 2 pasan cuando se corren aisladas; en la clase o en la suite completa fallan. Resultados no del todo consistentes.
  - Causa **sin confirmar**. Hipótesis: excepción no capturada en el PUT que `UseExceptionHandler` no registra en el log.
- **Regresión:** `5/5`.
- **Angular contra API real:** no probado.
- **Servicios externos reales:** no ejecutado.
- **Licencias (`trivy fs --scanners license .`):** no ejecutado en esta fase.
- **Dictamen `security-qa-reviewer`:** **PENDIENTE**. No es APROBADO.
- **Pendientes / no verificado:**
  - Arreglar las 2 fallas y confirmar la causa con la excepción real.
  - No ejecutado: E2E, `trivy`, accesibilidad, compose completo, nóminas reales del zip, dictamen de seguridad.
  - Siguiente paso exacto: ver `docs/STATE.md`, sección "Cómo retomar".

---

## F3-CLOSE — Fase 3 vertical de nómina (cierre de ola; supera F3-PAUSA)

- **Fecha (UTC):** 2026-12-16
- **Rama / commit:** `feat/fase-3-nomina` (cierre verificado; pendiente de merge `--no-ff` a `develop` tras orden explícita de Dalvi). Supera el registro `F3-PAUSA`.
- **Entorno:** macOS host + contenedores Docker (`mcr.microsoft.com/dotnet/sdk:10.0`, `postgres:17-alpine`, `node:24-alpine`, `nginx-unprivileged:1.28`, `mcr.microsoft.com/playwright:v1.52.0-noble`, `aquasec/trivy:latest`).
- **Comandos ejecutados y resultado real:**
  - `dotnet test TransparenciaPuertoAdela.slnx --nologo` (Docker `sdk:10.0` en `/tmp/w` + `postgres:17-alpine` real + montaje `:ro` `/nominas.zip` con `NOMINAS_ZIP_PATH=/nominas.zip`):
    - `TransparenciaPuertoAdela.UnitTests`: **133/133** (`Passed: 133, Failed: 0, Skipped: 0`, `209 ms`)
    - `TransparenciaPuertoAdela.IntegrationTests`: **119/119** (`Passed: 119, Failed: 0, Skipped: 0`, `35 s` — incluye `NominasRealesZipTests` **3/3** con **374/374** archivos reales del ZIP autorizado admitidos con `201 Created` y `0` rechazados: **28/28** CSV reales `*SICCA*.csv` confirmados `windows-1252` con `vista-previa` `200 OK`, XLS/XLSX Ley 5189, imágenes y los 2 PDF de `41,4 MB` [`ORDENANZA-TRIBUTARIA-2022.pdf`] y `175,9 MB` [`ORDENANZA-PRESUPUESTARIA-2022-2.pdf`], publicación y descarga SHA-256 idéntica byte a byte)
    - `TransparenciaPuertoAdela.RegressionTests`: **6/6** (`Passed: 6, Failed: 0, Skipped: 0`, `8 s` — incluye `BrighterInstanciasMultiplesRegressionTests`)
  - `dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests/TransparenciaPuertoAdela.Importer.Tests.csproj --nologo` (Docker `sdk:10.0` en `/tmp/w`): **185/185** (`Passed: 185, Failed: 0, Skipped: 0`, `1 s`)
  - Total `.NET`: **443/443** (`0` fallas, `0` omitidos).
  - `npm ci --no-audit --no-fund && npm run build && npm test -- --watch=false` (`node:24-alpine` en `/tmp/web`, montaje `:ro` de `web`):
    - `ng build`: **0 errores**
    - Vitest: **17/17 archivos, 84/84 tests en verde** (`0` fallas, `0` omitidos, `2.16 s`)
  - `./tests/e2e/run-e2e.sh` (Compose `portal-transparencia-e2e` + `playwright:v1.52.0-noble` con `/nominas.zip:ro` y credenciales aleatorias en `/tmp/portal-transparencia-e2e.env` eliminadas en `--down`):
    - Corrida 1 (volumen limpio): **8/8 en verde** (`27.0 s`) — 1 flujo de Fase 2 + 7 casos de Fase 3 (`*SICCA*.csv` real del ZIP en módulo `Personal`, Windows-1252, búsqueda sin acentos y descarga SHA-256; CSV `windows-1252` sintético sin confirmar + auto-selección; conflicto `409 version_desactualizada` conservando formulario; `Nueva versión` manteniendo v1 pública hasta publicar v2 + auditoría `publicaciones.reemplazada`/`publicaciones.publicada`; retiro D5/D9 sin motivo ni descargas; PDF real `ORDENANZA-TRIBUTARIA-2022.pdf` ~`39,5 MiB` por Nginx `201` + `413` `>200 MB`/`>205m` + persistencia tras recrear `api`; WCAG 2.2 AA y viewport `360x800`).
    - Corrida 2 (idempotente tras `docker compose ... up -d --force-recreate api`, conservando volumen `portal_archivos`): **8/8 en verde** (`25.0 s`).
    - `./tests/e2e/run-e2e.sh --down`: contenedores, volúmenes, red y archivo efímero `/tmp/portal-transparencia-e2e.env` eliminados.
  - Accesibilidad WCAG 2.2 AA y responsive `360px` (`fase3-nomina.spec.ts` + `web/src/styles.css`): contraste `>= 4.5:1` en textos, botones, alertas y badges; `:focus-visible` nítido por teclado (`--color-foco`); asociaciones `<label for>` y `role="alert"`; `360x800` sin desborde horizontal (`scrollWidth <= clientWidth`) en portada, listado público, ficha pública y formulario admin.
  - `docker run --rm -v "$PWD":/src:ro -w /src aquasec/trivy:latest fs --scanners license .`: **0 hallazgos prohibidos** (`Total: 10 (UNKNOWN: 0, LOW: 10, MEDIUM: 0, HIGH: 0, CRITICAL: 0)` — `MIT`, `Apache-2.0` y `0BSD` en `tslib`).
- **Unitarias:** `133/133` (.NET) + `185/185` (`Importer.Tests`) + `84/84` (Vitest Angular en `17` archivos).
- **Integración (PostgreSQL 17 real):** `119/119` (`IntegrationTests`, incluye `374/374` archivos reales del ZIP) + `6/6` (`RegressionTests`).
- **E2E navegador (stack real):** `2/2` corridas idempotentes (`8/8` casos en cada corrida) + verificación de persistencia de `portal_archivos` tras recrear `api`.
- **Servicios externos reales:** no aplica en Fase 3 (sin corrida nueva contra `puertoadela.gov.py`; ZIP autorizado montado en `:ro`).
- **Licencias (`trivy fs --scanners license .`):** `0` hallazgos prohibidos (`MIT`, `Apache-2.0`, `0BSD`).
- **Dictamen `security-reviewer` (`F3-SEC`):** **APROBADO** (0 bloqueantes). Observaciones informativas (no bloquean merge):
  1. Regla de 1 tipo por archivo (`AGENTS.md` §5): `ResolucionRelaciones.cs` define `RelacionesResueltas` + `ResolucionRelaciones`, y en `web/src/app/features/admin/publicaciones/` tres archivos (`archivos-admin.service.ts`, `progreso-publicar-ahora.ts`, `publicaciones-admin.service.ts`) exportan un tipo/interfaz auxiliar junto al tipo principal.
  2. `GET /api/admin/archivos/{id}/vista-previa` (`AdminArchivosEndpoints.cs:104-106`) copia el CSV a `MemoryStream` (`ms.ToArray()`): aceptable para planillas habituales, aunque un CSV cercano a `200 MB` consumiría memoria equivalente en el request.
  3. `ActualizarModuloHandler.cs:60` y `ArchivarModuloHandler.cs:40` mapean `ConflictoConcurrenciaException` a `codigo: "conflicto"` (HTTP 409) en lugar de `"version_desactualizada"` (el frontend contempla ambos códigos).
- **Pendientes / no verificado:**
  - Pausa antes de merge por decisión de Dalvi: definir tratamiento de los `10` archivos no admitidos del ZIP y luego ejecutar merge `--no-ff` a `develop` tras orden explícita de Dalvi.
  - Decisiones de gobierno pendientes fuera de Fase 3: escáner antimalware previo a producción (D7/P9), marca/paleta definitiva (`docs/DESIGN_SYSTEM.md`), validación de `docs/MATRIZ_CUMPLIMIENTO.md`, User-Agent del importador y corrida completa del sitio histórico.

### Conciliación 1 a 1 del archivo público (`Puerto Adela - archivo publico.zip`)

Verificación matemática y HTTP real contra el stack local activo (`docker compose` con `transparencia-puerto-adela-postgres`, API en `http://127.0.0.1:5081` y Nginx en `http://127.0.0.1:4202`):

- **Totales del ZIP en `archivos/`:** **384** archivos físicos (**957,527,475** bytes exactos = `resumen.json` `bytes_descargados`; **375** SHA-256 únicos).
- **Conciliación física por extensión:**

| Extensión | En `archivos/` ZIP | En BD `archivos` / `published` | Descargables `200 OK` (`/api/publico/...`) | `faltantes_fisicos` | Estado |
|---|---:|---:|---:|---:|---|
| `.pdf` | 196 | 196 | 196 | **0** | Admitido |
| `.jpg` | 80 | 80 | 80 | **0** | Admitido (BD `jpeg`) |
| `.jpeg` | 49 | 49 | 49 | **0** | Admitido (BD `jpeg`) |
| `.csv` | 28 | 28 | 28 | **0** | Admitido |
| `.png` | 12 | 12 | 12 | **0** | Admitido |
| `.xls` | 6 | 6 | 6 | **0** | Admitido |
| `.xlsx` | 3 | 3 | 3 | **0** | Admitido |
| **Subtotal admitidos** | **374** | **374** | **374** (`816,662,433` B, `365` SHA-256) | **0** | **100 % probado (`NominasRealesZipTests`), publicado y verificado `200 OK` byte a byte** |
| `.mp4` | 8 | 0 | 0 | **8** | Rechazado por API (`400 archivo_invalido`) |
| `.svg` | 1 | 0 | 0 | **1** | Rechazado por API (`400 archivo_invalido`) |
| `.pptx` | 1 | 0 | 0 | **1** | Rechazado por API (`400 archivo_invalido`) |
| **TOTAL ZIP `archivos/`** | **384** | **374** | **374** | **10** (`0` admitidos / `10` no admitidos) | `140,865,042` B pendientes de decisión |

- **Conciliación de `inventario.json`, `paginas.json` y referencias publicadas:**
  - `paginas.json`: **60** páginas (todas presentes en `inventario.json`).
  - `inventario.json` (y `inventario.csv`): **384** filas (`384` `ruta` distintas, `375` `ruta_canonica` / SHA-256 únicos; `8` grupos con `ruta_canonica` compartida suman `17` filas = `9` copias adicionales; **0** filas con `error != vacío`).
  - Registros auxiliares del crawler: `4` enlaces externos (`fbcdn`) en `enlaces-externos.json` y `1` incidencia `404 Not Found` en `/resumen-anual` (`incidencias-de-cobertura.json`).
  - Descarga pública real (`GET /api/publico/publicaciones/{id}/archivos/{archivoId}/descargar`): **374/374** archivos descargados con `200 OK`, `816,662,433` bytes exactos, `0` fallos, `0` diferencias en los `365` SHA-256 únicos admitidos (incluyendo las `17` filas de los `8` grupos de `ruta_canonica` compartida) y **0** faltantes físicos ni de referencias en formatos admitidos.
  - Se completaron **2** referencias temáticas cruzadas en `publicaciones_modulos` vía API autenticada (`nueva-version` -> `PUT` -> `enviar-revision` -> `aprobar` -> `publicar`, ahora en `version = 2`):
    1. `resoluciones-de-intendencia-municipal-rim-2019-405ecb7c` (`RESOLUCIONES-MUNICIPALES..pdf`): agregado módulo `documentos-institucionales` (queda en `contrataciones-y-resoluciones`, `documentos-institucionales`, `ley-5282-2014`).
    2. `uta-patip-plan-anticorrupci-n-y-seguimiento-2025-ce4305e3` (`RIMNo46_2025-DESIGNACION-RESP.-OAIF-MPA.pdf`): agregado módulo `ley-5282-2014` (queda en `control-interno-mecip-uta`, `ley-5282-2014`).
  - Conteos finales en el portal local activo: **11** módulos públicos activos/visibles, **132** publicaciones `published` (`0` en otros estados), **374** `publicaciones_archivos` (`0` huérfanos en `archivos`) y **254** `publicaciones_modulos` (`252` + `2` referencias temáticas agregadas).

- **Actualización `F3-VISOR` (2026-12-16):** la causa del rechazo de estos `10` archivos ya está resuelta en código (validadores de `.pptx`, `.mp4` y `.svg`). La carga en el portal local sigue **PENDIENTE**: el portal sigue en `374/384` hasta cargarlos, con sesión del dueño y MFA.
- **Detalle de los `10` archivos físicos rechazados (`140,865,042` bytes; `POST /api/admin/archivos` -> `400 archivo_invalido`) para decisión al retomar:**
  1. **`.pptx` (`1` archivo, `21,560,541` B):** `archivos/7a3d295a1fd31caa/RENDICION-DE-CUENTA-INVERSIONES-2022.pptx` (`application/vnd.openxmlformats-officedocument.presentationml.presentation`, firma `PK\x03\x04`; rendición de cuentas 2022; la API actual rechaza `.pptx` por extensión no habilitada y firma detectada como `xlsx`).
  2. **`.mp4` (`8` archivos, `video/mp4`, firma `ftypmp42`, entre `663,114` B y `33,754,078` B):**
     - `archivos/4628da52d56f05ab/VID-20250617-WA0007.mp4` (`26,856,357` B)
     - `archivos/5b37188343cbc7d6/Video-de-WhatsApp-2025-06-17-a-las-10.54.10_9c370a45.mp4` (`21,472,878` B)
     - `archivos/8dc6b2a393e20c0b/WhatsApp-Video-2023-11-17-at-19.33.29.mp4` (`5,512,071` B)
     - `archivos/903a4dfdf7a40449/Video-de-WhatsApp-2025-06-17-a-las-10.52.09_96dcb949.mp4` (`33,754,078` B)
     - `archivos/99367bdddb58c937/Video-de-WhatsApp-2025-06-17-a-las-10.52.09_a29dc114.mp4` (`9,794,472` B)
     - `archivos/9f8cb5ecaadd41d6/Video-de-WhatsApp-2025-06-17-a-las-10.52.11_514b6df7.mp4` (`16,531,192` B)
     - `archivos/aef1fbfc22d826ad/VID-20250617-WA0005.mp4` (`4,719,830` B)
     - `archivos/eeddd7e10bc41e05/WhatsApp-Video-2023-11-17-at-19.33.30.mp4` (`663,114` B)
  3. **`.svg` (`1` archivo, `509` B):** `archivos/48d9aee10b504f95/submit-spin.svg` (`image/svg+xml`, spinner UI de `/buzon-de-quejas-y-sugerencias/`).

## F3-VISOR — Visor de documentos y formatos pptx, mp4 y svg

- **Fecha:** 2026-12-16. **Rama:** `feat/fase-3-nomina`; cambios sin commit al cierre de esta anotación.
- **Alcance:**
  - Visor modal responsivo para todo documento publicado (ver y descargar). Lectores diferidos: PDF (`pdfjs-dist`), CSV en tabla, imagen y video. Controles solo de icono pequeño, sin texto visible.
  - `GET .../archivos/{archivoId}/descargar?disposicion=attachment|inline`: por defecto `attachment`; `inline` solo para pdf, png, jpeg, svg, mp4 y csv; Range `206`; `X-Frame-Options: DENY`.
  - `GET .../csv?pagina&tamano`: 1 a 200, por defecto 50. Celdas de más de 10.000 caracteres se recortan solo en la vista.
  - Errores CSV: `413 csv_demasiado_grande` (más de 20 MB), `422 csv_demasiadas_columnas` (más de 500), `503 csv_ocupado` con `Retry-After`, `429` por IP.
  - Formatos nuevos: `.pptx` (OOXML, sin macros; solo descarga, sin librería de vista previa), `.mp4` (ftyp) y `.svg` (sin contenido activo, máx. 5 MB, profundidad 256, 100.000 elementos).
  - Migración `20261216180000_ArchivosPptxMp4Svg`: solo amplía el CHECK `ck_archivos_tipo_validado`.
  - Configuración: `VistaCsv:TamanoMaximoBytes` `20971520`, `MaxCaracteresCelda` `10000`, `MaxColumnas` `500`, `ConcurrenciaMaxima` `4`, `ReintentarDespuesSegundos` `2`, `CacheMaxEntradas` `500`; `RateLimit:Csv:PermitLimit` `60`, `VentanaSegundos` `60`.
  - Dependencias: `pdfjs-dist` 6.5.438 (Apache-2.0); `@napi-rs/canvas` transitiva opcional (MIT).
- **Comandos y resultado real (Docker, PostgreSQL real, ZIP real):**
  - Unitarias `181/181`; integración `135/135`; regresión `12/12`; importer `185/185` (`513` .NET en total); Vitest `140/140`; Playwright `17/17` en dos corridas; `trivy` sin licencias prohibidas.
  - El entorno E2E efímero usa `RateLimit__Login__PermitLimit=60`, porque la suite agotaba el límite de inicios de sesión.
- **Revisión `F3-VISOR-SEC`** (`security-qa-reviewer` en `sonnet`, por decisión del dueño; `AGENTS.md` §1.1 lo asigna a `opus`: registro pendiente de actualizar): **APROBADO** sin bloqueantes.
  - I1 (costo de CSV grandes) e I2 (celdas gigantes): corregidos, con regresión permanente.
  - M1 (escapes CSS en SVG), M2 (profundidad) y M4 (`DENY`): corregidos.
  - M3: no aplica; `pdfjs-dist` 6.5.438 ya no tiene la opción `isEvalSupported`.
  - M5 (objetos embebidos y enlaces externos en pptx): riesgo residual.
  - M6: la ruta `/descargar` no lleva `Permissions-Policy` ni COOP (impacto bajo); HSTS pendiente de definir en producción.
  - Las correcciones posteriores al dictamen se verificaron con pruebas, sin una segunda revisión.
- **Entorno local:** api y web reconstruidos; `374` archivos y `132` publicaciones conservados; respaldo de la base en `archivo-local/respaldos/` (no incluye los archivos físicos).
- **Conciliación:** en pruebas automáticas la subida acepta `384/384`; en el portal local siguen `374/384`. La carga de los `10` está **PENDIENTE** del inicio de sesión del dueño con MFA.
- **No comprobado:** Safari, Firefox, celular físico y reproducción de un MP4 real en navegador. PDF con imágenes JBIG2 o JPEG 2000 podrían no verse (los `196` PDF actuales no muestran esos filtros en una búsqueda de texto). El modal no está en administración: faltan sus endpoints.
- **Siguiente paso exacto:** ver `docs/STATE.md` ("Cómo retomar").

## F3-CIERRE — Cierre de Fase 3: carga de 10 archivos y opción MFA local

- **Fecha:** 2026-12-16. **Rama:** `feat/fase-3-nomina`. Sin merge a `develop` ni PR; pendiente de autorización expresa de Dalvi.
- **Carga de los 10 archivos pendientes (portal local, no producción):** `374/384` a `384/384` archivos y `132` a `136` publicaciones publicadas, sin borradores, duplicados ni huérfanos.
  - `1` pptx (`RENDICION-DE-CUENTA-INVERSIONES-2022.pptx`) en la ficha existente de rendición de cuentas 2022.
  - `4` mp4 en la ficha del 7.º aniversario; `1` mp4 en la de SENEPA; `3` mp4 sin página de origen; `1` svg (`submit-spin.svg`) en `4` fichas nuevas del módulo `noticias-y-actividades`, sin fecha ni año.
  - SHA-256 de los `10` idéntico al original, comprobado por la ruta pública.
  - Verificado en el navegador integrado (Chromium de la app): video H.264 real, SVG, aviso y descarga del PPTX, un CSV y un PDF reales.
- **Opción `Seguridad:MfaObligatorio`** (compose `MFA_OBLIGATORIO`, por defecto `true`): `false` solo en el `.env` local ignorado por git. Con `false` se avisa en el log y la auditoría registra `sin_mfa`; al volver a `true`, las sesiones sin MFA pierden acceso administrativo. Los secretos MFA no se tocaron.
  - Pruebas: unitarias `181/181`, integración `139/139` (incluye `MfaOpcionalTests.cs`), regresión `12/12`.
  - **No pasó por revisión de seguridad independiente.** Excepción a la regla 8 de `CLAUDE.md`, limitada al entorno local y decidida por Dalvi.
- **Riesgo pendiente:** no hay respaldo automático conjunto de la base y del volumen `portal_archivos`; los respaldos hechos cubren solo la base.
- **Totales de cierre de la ola:** `.NET` `517/517` (unitarias `181`, integración `139`, regresión `12`, importer `185`), Vitest `140/140`, Playwright `17/17` en dos corridas.
- **Siguiente paso exacto:** merge `--no-ff` a `develop` y `git push origin develop`, solo con autorización expresa de Dalvi.

## F3-MERGE — Dictamen F3-LOGIN-SEC e integración de la Fase 3 a develop

- **Dictamen `F3-LOGIN-SEC`: APROBADO** (`security-qa-reviewer`, sonnet, por lectura de código; también cubrió las correcciones posteriores a `F3-VISOR-SEC`).
- **Pruebas sobre `8601970`** (informadas por el agente principal): .NET `517/517` (181, 139, 12, importer 185), Vitest `140/140`, E2E `17/17`, trivy sin prohibidas.
- **Corrección de `tests/e2e/run-e2e.sh`:** E2E completo con `.env` local presente (`MFA_OBLIGATORIO=false`): `17 passed`, `Seguridad__MfaObligatorio=true` dentro de la API efímera; `--down` sin `POSTGRES_PASSWORD` previa termina con código 0 y deja sin contenedores ni volúmenes del stack.
- **Integración:** Fase 3 a `develop` por autorización de Dalvi del 2026-12-16.
- **Mejoras de severidad baja pendientes:** (a) `ValidadorSvg`/nodos de texto de `<style>`; (b) `LectorCsv` y comillas escapadas; (c) cupo de concurrencia de `/csv` ante cancelación del cliente.

## FRONT-CIERRE — Cierre corto del front público (feat/front-publico)

- **Fecha:** 2026-12-16. **Rama:** `feat/front-publico`. Commits: `8ea576d` (E4 Transparencia), `5f6eab6` (E6 parte API), `3464b63` (`fix(front): correcciones de la revisión en pantalla`).
- **Verificación local (lo ejecutado antes de este cierre):** Vitest 33 archivos, 210 pruebas en verde; `ng build` OK; revisión en pantalla a 1280 y 360 px.
- **Pruebas de API:** 29 de contenidos y 181 unitarias (`5f6eab6`).
- **Correcciones en pantalla:** altura de fotos en noticias; columnas de la tabla desalineadas; título vacío en `/transparencia/:slug` (regresión en `listado-publico-page.spec.ts`); tipo de documento sin etiqueta en la ficha.
- **Portal local:** 136 publicaciones (110 documentos, 26 noticias). Respaldo: `archivo-local/respaldos/portal-dev-antes-front-publico-20261216-135647.dump`.
- **No corrido (pendiente en E8):** integración completa, regresión completa, Playwright, trivy, revisión de seguridad.
- **No medido:** contraste del título sobre la foto.

### Archivos repetidos en fichas publicadas (solo lectura, no se borró nada)

Consulta sobre `publicaciones` (estado `published`, activo) join `publicaciones_archivos` join `archivos`, agrupando por ficha y `sha256` con más de una copia en la versión vigente. Resultado real: 136 publicadas activas; 7 fichas con archivos repetidos; 8 copias sobrantes.

| Ficha (título) | sha256 (12) | Copias |
|---|---|---|
| Detalle de Personal Comisionado – 2025 | 923c4fe76712 | 2 |
| Detalle de Personal Comisionado – Octubre 2025 | 627d2e3e2945 | 2 |
| Detalle de Personal Comisionado – Setiembre 2025 | 8908c29931b4 | 2 |
| Marco Legal de Creación (Ley N° 6098) y Cuentas Institucionales | 2c6dd944762a | 2 |
| Nómina de Funcionarios (SICCA) – Enero 2026 | 5bdf843a525a | 2 |
| Nómina de Funcionarios (SICCA) – Setiembre 2026 | 9110bbd07bfa | 2 |
| UTA / PATIP – Plan Anticorrupción y Seguimiento (2025) | 11926c1c86ce | 3 |

- Pendiente: decidir con Dalvi si se conserva una sola copia por ficha (sin borrar nada histórico por defecto).

---

## FRONT-E8 — Cierre del front público con E2E pendientes

- **Fecha:** 2026-12-16. **Rama:** `feat/front-publico`. Commits de front: `4b7a208`, `ca5a56e`, `670c786`, `8d1055c`.
- **Origen de los resultados:** reportados por el agente principal en esta sesión; no se ejecutaron de nuevo en esta tarea (solo se editaron docs y se commitearon los `tests/e2e`).
- **Seguridad:** `8d1055c` (MFA obligatorio fuera de Development/Local; módulos ocultos fuera del sitio público). Dictamen APROBADO.
- **Unitarias y de integración (PostgreSQL real):** .NET unitarias 191/191; integración 189/189.
- **Regresión:** 16/16.
- **Angular:** 244/244.
- **Licencias y secretos (`trivy`):** sin HIGH/CRITICAL ni secretos.
- **Portal local:** 136 publicaciones.
- **Playwright E2E: NO está en verde.**
  - (a) `tests/e2e/fase3-nomina.spec.ts`, "flujo completo con CSV real del ZIP": agota 60 s; causa desconocida.
  - (b) `tests/e2e/front-publico.spec.ts:553`: foco visible en `/noticias` a 360 px falla en 4 enlaces. Las tarjetas marcan el foco en el article con `:has(a:focus-visible)`; sin confirmar si es defecto del sitio o de la prueba.
  - Por (b) no corrieron foco/desborde de `/servicios`, `/autoridades`, `/ciudad`, `/contacto` ni contraste sobre la foto.
  - Commit `test(front): selectores exactos en recorridos`: cambios `exact: true` en selectores de ambos archivos; sin verificar en corrida.
- **Dictamen security-qa-reviewer:** PENDIENTE para el cierre E2E (la seguridad del código tiene dictamen APROBADO según lo reportado).
- **Pendientes / no verificado:** resolver (a) y (b); correr solo esos dos archivos E2E; contraste sobre la foto; permiso de Dalvi para integrar a `develop`. Pendiente de Dalvi: escudo; dirección, correo, teléfono y horario.

## CIERRE-SUBMENUS — Submenú, categorías y medios (feat/submenus-categorias)

- **Fecha:** 2026-12-18. **Rama:** `feat/submenus-categorias`. Commits: `e52179c` (grupos de categorías), `1ac1278` (portada), `3cf1f8d` (submenú), `a2e5aa8` (carrusel, videos y fotos), `ebef9ba` (recorridos del submenú), `9155c30` (E2E actualizados a filtros por botones, video directo y submenú).
- **Migración:** `20261218120000_GruposDeModulos` (tres grupos guardados en la base). Su Down desagrupa también los hijos que el administrador haya movido a esos grupos (observación menor, pendiente).
- **Unitarias y de integración:** Vitest 291; .NET unitarias 191; integración 194. La integración con el ZIP real de nóminas probablemente no se ejecutó porque el archivo no estaba montado.
- **Regresión:** 16/16. Incluye: foto de portada que tapaba buscador y accesos; fotos repetidas por miniaturas de WordPress; respuesta vieja que pisaba a la nueva al navegar rápido.
- **Importador:** 185.
- **Playwright E2E:** 37/37.
- **Revisión de código:** APROBADO (revisor en sonnet).
- **Licencias, secretos y vulnerabilidades (`trivy`):** sin licencias prohibidas, secretos ni HIGH/CRITICAL.
- **Datos:** 21 publicaciones con miniaturas de WordPress, unas 60 imágenes de más; se ocultan en pantalla y no se borró nada.
- **Sin probar:** iPhone/Safari real; deslizar con el dedo; reproducir un video real.
- **Pendientes:** requisitos antes de producción (`docs/STATE.md`, sección `REQUISITOS ANTES DE PRODUCCIÓN`); siguiente paso exacto en `docs/STATE.md`.

## OLA1-REDISENO-PUBLICO — Cierre de `feat/rediseno-publico`
- Fecha (UTC): 2026-12-19
- Rama / commit: `feat/rediseno-publico` (`3027439`)
- Entorno: Docker / PostgreSQL real (`TEST_POSTGRES`)
- Comandos ejecutados y resultado real:
  - `docker build --no-cache --target test --progress=plain -t portal-web-test web/` → `48/48` archivos, `297/297` tests pasados (`cabecera-publica.spec.ts` `11/11`, `0` fallos).
  - `dotnet test` (con `TEST_POSTGRES` real) → `401/401` pasados (`0` fallos, `0` omitidos).
  - `tests/e2e/run-e2e.sh` + `--down` → `37/37` pasados, stack efímero bajado.
  - `trivy fs --scanners license --quiet .` → exit `0`, `0` hallazgos prohibidos.
- Unitarias: `191/191` (.NET) + `297/297` (Angular Vitest)
- Integración (PostgreSQL real): `194/194` (.NET) + `16/16` (regresión) + `37/37` (Playwright E2E)
- Servicios externos reales (si aplica): N/A
- Licencias (`trivy fs --scanners license .`): `0` hallazgos prohibidos (solo `MIT`, `Apache-2.0`, `PostgreSQL`, `0BSD`).
- Dictamen security-qa-reviewer: **APROBADO** para merge `--no-ff` de `feat/rediseno-publico` (`3027439`) a `develop`.
- Pendientes / no verificado: merge `--no-ff` a `develop` y `git push` (pendiente de orden expresa).

## OLA2-IMPORTER-FILTER — Cierre de `feat/importer-miniaturas`
- Fecha (UTC): 2026-12-19
- Rama / commit: `feat/importer-miniaturas` (desde `develop` `828a267`)
- Entorno: Docker / .NET 10
- Comandos ejecutados y resultado real:
  - `dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests/TransparenciaPuertoAdela.Importer.Tests.csproj --verbosity minimal` → `203/203` pasadas (`0` fallos, `0` omitidos).
  - `trivy fs --scanners license --quiet .` → exit `0`, sin licencias prohibidas.
- Unitarias: `203/203` (`TransparenciaPuertoAdela.Importer.Tests`, incluye `17` casos en `WpAssetFilterTests` y regresión `Regresion_omits_wp_thumbnails_and_plugin_assets_without_polluting_outside`).
- Integración (PostgreSQL real): N/A
- Servicios externos reales (si aplica): N/A
- Licencias (`trivy fs --scanners license .`): `0` hallazgos prohibidos.
- Dictamen security-qa-reviewer: **APROBADO** para commit y merge `--no-ff` de `feat/importer-miniaturas` a `develop`.
- Pendientes / no verificado: commit, merge `--no-ff` a `develop` y `git push` (pendiente de orden expresa).

## OLA4-LETRAS-LEYES — Cierre de `feat/letras-leyes`
- Fecha (UTC): 2026-12-19
- Rama / commit: `feat/letras-leyes` (desde `develop` `559f688`)
- Entorno: Docker / PostgreSQL real (`TEST_POSTGRES`) / stack local (`api:5081`, `web:4202`)
- Comandos ejecutados y resultado real:
  - `docker build --target test --progress=plain -t portal-web-test web/` → `48/48` archivos, `298/298` tests pasados.
  - `dotnet test` (con `TEST_POSTGRES` real) → `401/401` pasados (`191` unitarias, `194` integración, `16` regresión).
  - `tests/e2e/run-e2e.sh` + `--down` → `37/37` pasados, stack efímero bajado.
  - `trivy fs --scanners license --quiet .` → exit `0`, sin licencias prohibidas.
  - `docker compose up -d --build api web` → `api` healthy, `web` HTTP `200`, `ley-5189-2014` (`C:19, D:8, E:3, G:3, H:2, I:3`) y `ley-5282-2014` (`C:29, E:19, I:3, J:13, Q:1`).
- Unitarias: `191/191` (.NET) + `298/298` (Angular Vitest)
- Integración (PostgreSQL real): `194/194` (.NET) + `16/16` (regresión) + `37/37` (Playwright E2E)
- Servicios externos reales (si aplica): N/A
- Licencias (`trivy fs --scanners license .`): `0` hallazgos prohibidos.
- Dictamen security-qa-reviewer: **APROBADO** para commit y merge `--no-ff` de `feat/letras-leyes` a `develop`.
- Pendientes / no verificado: commit, merge `--no-ff` a `develop` y `git push` (pendiente de orden expresa).

## OLA5-INICIO-REDES — Cierre de `feat/inicio-y-redes-sociales`
- Fecha (UTC): 2026-12-19
- Rama / commit: `feat/inicio-y-redes-sociales` (desde `develop` `c66ff5e`)
- Entorno: Docker / PostgreSQL real (`TEST_POSTGRES`) / stack local (`api:5081`, `web:4202`)
- Comandos ejecutados y resultado real:
  - `docker build --target test --progress=plain -t portal-web-test web/` → `49/49` archivos, `301/301` tests pasados.
  - `dotnet test` (con `TEST_POSTGRES` real) → `409/409` pasados (`199` unitarias, `194` integración, `16` regresión).
  - `tests/e2e/run-e2e.sh` + `--down` → `37/37` pasados, stack efímero bajado.
  - `trivy fs --scanners license --quiet .` → exit `0`, sin licencias prohibidas.
  - `docker compose up -d --build api web` → `api` healthy, `web` HTTP `200`, `GET /api/publico/redes-sociales` HTTP `200`.
- Unitarias: `199/199` (.NET) + `301/301` (Angular Vitest)
- Integración (PostgreSQL real): `194/194` (.NET) + `16/16` (regresión) + `37/37` (Playwright E2E)
- Servicios externos reales (si aplica): N/A
- Licencias (`trivy fs --scanners license .`): `0` hallazgos prohibidos.
- Dictamen security-qa-reviewer: **APROBADO** para commit y merge `--no-ff` de `feat/inicio-y-redes-sociales` a `develop`.
- Pendientes / no verificado: commits atómicos, merge `--no-ff` a `develop` y `git push` (pendiente de orden expresa).

## OLA6-FIX-COOKIE-SAFARI — Cierre de `feat/fix-safari-cookie-local`
- Fecha (UTC): 2026-12-19
- Rama / commit: `feat/fix-safari-cookie-local` (desde `develop` `6a0fde8`)
- Entorno: Docker / PostgreSQL real / stack local (`api`)
- Comandos ejecutados y resultado real:
  - `dotnet test tests/regression/` → `18/18` pasadas (incluye `SafariCookieLocalTests.cs`: `SameAsRequest` en `Development`, `Always` en `Production`).
  - `trivy fs --scanners license --quiet .` → exit `0`, sin licencias prohibidas.
  - `docker compose up -d --build api` → `ASPNETCORE_ENVIRONMENT=Development` confirmado en `portal-transparencia-api-1`.
- Dictamen security-qa-reviewer: **APROBADO** para commit y merge `--no-ff` de `feat/fix-safari-cookie-local` a `develop`.
- Pendientes / no verificado: commit, merge `--no-ff` a `develop` y `git push` (pendiente de orden expresa).

## OLA7-FIX-ADJUNTO-PUBLICACION — Archivo no subido en fichas de publicación
- Fecha (UTC): 2026-12-19
- Rama / commit: `feat/fix-adjunto-publicacion` (sin commit)
- Entorno: Angular local (Vitest y build de producción)
- Comandos ejecutados y resultado real:
  - `ng test` → `306/306` pasadas (`49` archivos). Incluye 5 casos nuevos de regresión en `publicacion-form-page.spec.ts` (fallan contra el código original, pasan con el arreglo).
  - `ng build` (producción) → OK.
- No ejecutado: suite .NET (no cambió), E2E, prueba manual en navegador, revisión `security-qa-reviewer`.
- Pendientes / no verificado: prueba de subida por el dueño, commit, revisión, merge `--no-ff` a `develop` y `git push`.

## Buscador de Inicio y redes sociales — ajustes en feat/fix-adjunto-publicacion
- Fecha (UTC): 2026-12-19
- Rama / commit: `feat/fix-adjunto-publicacion` (sin commit)
- Comandos ejecutados y resultado real:
  - Vitest `home-page.spec.ts` → `8/8` pasadas. Sin el arreglo del buscador falla `1` caso.
  - `dotnet test` solo `RedesSocialesNoSeActualizabanRegressionTests` → `1/1` pasada con el arreglo; sin el arreglo falla.
- Confirmación del dueño: buscador del inicio solucionado.
- No ejecutado: suite .NET completa, E2E, revisión `security-qa-reviewer`.
- Pendientes / no verificado: prueba del dueño de redes sociales, commit, revisión, merge `--no-ff` a `develop` y `git push`. Detectados sin tocar: el PUT de redes sociales no audita, no es atómico y omite errores de dominio.

## FRONT-PORTADA-01 — Rediseño de portada y cabecera
- Fecha (UTC): 2026-12-19
- Rama / commit: `feat/fix-adjunto-publicacion` (sin commit)
- Entorno: Angular local (Vitest y build de producción); E2E contra el portal local; revisión visual en 375, 768 y 1440 px
- Comandos ejecutados y resultado real:
  - Vitest completo → `325/325` pasadas (`54` archivos). Corrido ANTES del último ajuste de intensidad del follaje.
  - `ng build` → OK.
  - E2E `front-portada.spec.ts` → `2/2` pasadas contra el portal local.
- Revisión visual en 375, 768 y 1440 px: aprobada visualmente por el dueño.
- No ejecutado: `front-publico.spec.ts` (escribe datos; no corrido contra la base real), contraste AA del texto sobre la foto, Safari/iPhone real, LCP y red lenta, equipos lentos, revisión `security-qa-reviewer`.
- Pendientes / no verificado: los puntos de "No ejecutado", commit, merge `--no-ff` a `develop` y `git push`.
