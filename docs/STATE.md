# Estado del proyecto — `TransparenciaPuertoAdela`

- **Última actualización:** `2026-12-18` (hora de Paraguay)
- **Rama integradora:** `develop`
- **Traspaso (2026-12-18):** ver `docs/PENDIENTES.md` para el siguiente paso exacto (cerrar el rediseño visual aprobado, letras de las leyes, detalles y requisitos antes de producción).
- **Estado general:** `CIERRE DE SUBMENÚS, CATEGORÍAS Y MEDIOS (2026-12-18) — feat/submenus-categorias integrada a develop con las pruebas E2E 37/37; front público y Fase 3 integrados. NO EN PRODUCCIÓN: quedan los REQUISITOS ANTES DE PRODUCCIÓN (sección visible abajo)`
- **Cierre 2026-12-18 (`feat/submenus-categorias`):** menú Transparencia desplegable con tres grupos guardados en la base (migración `20261218120000_GruposDeModulos`: Rendición y control, Leyes de transparencia, Normativa y documentos); API de módulos con `totalPublicaciones`; carrusel de fotos, videos en reproductor directo y "Procedencia" quitada de la pantalla. Bugs corregidos con regresión: foto de portada que tapaba buscador y accesos; fotos repetidas por miniaturas de WordPress (21 publicaciones, unas 60 imágenes de más, ocultas en pantalla, no borradas); respuesta vieja que pisaba a la nueva al navegar rápido.
  - **Resultados:** Vitest 291; .NET unitarias 191; integración 194; regresión 16; importador 185; E2E 37/37; `trivy` sin licencias prohibidas, secretos ni HIGH/CRITICAL. Revisión de código APROBADO (revisor en sonnet).
  - **Sin probar:** iPhone/Safari real, deslizar con el dedo, reproducir un video real. La prueba de integración con el ZIP real de nóminas probablemente no se ejecutó porque el archivo no estaba montado.
  - **Siguiente paso exacto:** recuperar las secciones con letra de las leyes 5189 (A-I) y 5282 (A-Q) leyendo de nuevo las dos páginas del portal viejo; hoy solo se recuperan 37 de 52 de la 5189 y no hay registro propio de la 5282; no deducir por nombre de archivo. Después: que el importador omita miniaturas (`tools/importer` `ZipInventoryRunner.cs:31`), quitar el ícono de carga `submit-spin.svg` del Buzón y unificar el escudo repetido en Identidad Visual. Observación menor: el Down de la migración `GruposDeModulos` desagrupa también los hijos que el administrador haya movido a esos grupos.
- **Fase 3 (`feat/fase-3-nomina`):** `INTEGRADA EN develop` (F3-MERGE). Los 384 archivos del ZIP están publicados en el portal local (no en producción).
- **Ola actual:** Fase 3 (vertical completo de una nómina). Plan: `docs/PLAN_FASE_3.md` (APROBADO por Dalvi con cambios; D1-D9 el 2026-12-15, D10 el 2026-12-16). Rama de trabajo: `feat/fase-3-nomina` desde `develop` `4e5ad8a`; verificación integral en `docs/RESULTADOS_QA.md` (sección `F3-CLOSE`), dictamen **`F3-SEC: APROBADO`**. La pausa anterior queda superada.
- **Front público (`feat/front-publico`): PAUSADO EN CIERRE CORTO el 2026-12-16 por pedido de Dalvi.** Plan: `docs/PLAN_FRONT_PUBLICO.md`.
  - **HECHO:** E0; E1 base visual (`75798f0`); E2 orden por período, filtros y archivos en la API (`12359bd`, migración `PublicacionesOrdenPeriodo`); E3 portada y E5 noticias (`e13df8c`); E4 Transparencia (`8ea576d` más las correcciones visuales `3464b63`); E6 parte API: textos institucionales y `excluirModuloSlug` (`5f6eab6`, migración `ContenidosInstitucionales`, 29 pruebas de contenidos y 181 unitarias).
  - **Revisión en pantalla a 1280 y 360 px.** Corregidos: altura de fotos en noticias, columnas de la tabla desalineadas, título vacío en `/transparencia/:slug` (con regresión), tipo de documento sin etiqueta en la ficha.
  - **Verificación:** Vitest 33 archivos, 210 pruebas en verde; build OK.
  - **Portal local:** actualizado, 136 publicaciones (110 documentos, 26 noticias). Respaldo: `archivo-local/respaldos/portal-dev-antes-front-publico-20261216-135647.dump`.
  - **NO se corrió:** integración completa, regresión completa, Playwright, trivy, revisión de seguridad. Contraste del título sobre la foto sin medir.
  - **FALTA:** páginas `/servicios`, `/autoridades`, `/ciudad` y `/contacto` y sus bloques en la portada; edición de textos en el panel; E8 (pruebas completas, seguridad con sonnet, actualizar `tests/e2e/fase3-nomina.spec.ts`).
  - **Detalles menores:** 401 de `/api/auth/me` en consola en páginas públicas; slugs cortados en las tildes ("vi-ticos"); año de 2 dígitos en "Publicada"; archivos repetidos en fichas publicadas: 7 fichas con 8 copias sobrantes (detalle en `docs/RESULTADOS_QA.md`, `FRONT-CIERRE`).
  - **PENDIENTE DE DALVI:** escudo; dirección, correo, teléfono y horario.
  - **PRÓXIMO PASO EXACTO:** sonnet frontend hace las 4 páginas y la edición en el panel con `GET /api/publico/contenidos` y `/api/admin/contenidos`; después E8; integrar a `develop` solo con permiso de Dalvi. Retomar con: "seguí con el front".
- **Front público — cierre (2026-12-16, `feat/front-publico`):** front público completo: portada, servicios, noticias, transparencia, autoridades, ciudad, contacto y "Textos del sitio" en el panel (`4b7a208`, `ca5a56e`, `670c786`). Seguridad (`8d1055c`): MFA obligatorio fuera de Development/Local y módulos ocultos fuera del sitio público. Dictamen de seguridad **APROBADO**. Portal local actualizado: 136 publicaciones.
  - **Resultados:** .NET unitarias 191/191, integración 189/189, regresión 16/16; Angular 244/244; trivy sin HIGH/CRITICAL ni secretos.
  - **E2E NO está en verde:** (a) `fase3-nomina.spec.ts` "flujo completo con CSV real del ZIP" agota 60 s, causa desconocida; (b) `front-publico.spec.ts:553` foco visible en `/noticias` a 360 px falla en 4 enlaces (las tarjetas marcan el foco con `:has(a:focus-visible)`; sin confirmar si es defecto del sitio o de la prueba). Por eso no corrieron foco/desborde de `/servicios`, `/autoridades`, `/ciudad`, `/contacto` ni contraste sobre la foto.
  - **PRÓXIMO PASO EXACTO:** resolver (a) y (b), correr solo esos dos archivos E2E, y pedir permiso a Dalvi para integrar a `develop`. Pendiente de Dalvi: escudo; dirección, correo, teléfono y horario.
- **Fase 2:** `CERRADA E INTEGRADA` en `develop` (merge `--no-ff` `4e5ad8a`), dictamen `F2-SEC` APROBADO (`docs/RESULTADOS_QA.md`, sección F2-CLOSE). La pausa anterior queda superada.

---

## REQUISITOS ANTES DE PRODUCCIÓN

Decisión del dueño (2026-12-18): estos puntos se dejan para antes de publicar. No bloquean el merge a `develop`.

- **(a) Servidor y carga:** revisar y corregir lo que pueda tirar el servidor, con prueba de carga de memoria, CPU, conexiones y descargas simultáneas. Revisar también la caché de `/publico/modulos` y de los filtros, que hoy hacen varias consultas por petición.
- **(b) Límite de consultas por visitante:** debe no bloquear a varias personas que salen tras una misma conexión (en pruebas se vio 429) y funcionar bien detrás del proxy.
- **(c) MFA obligatorio para administradores:** hoy está apagado solo en local.
- **(d) "Procedencia":** quitarla de la API pública, o avisar al editor de que es un dato público.
- **(e) Infraestructura:** definir hosting, CDN, HTTPS y copias de seguridad, con autorización expresa del dueño.

## Resumen de avance por ola

| Ola | Descripción | Estado | Rama / Merge |
|---|---|---|---|
| Kickoff | Entrevista inicial y definición de `PLAN_MAESTRO.md` | Completado (2026-12-14) | — |
| Orden 001 | Auditoría, docs iniciales y spike de inventario | Cerrada con dictamen F2-SEC APROBADO (`docs/RESULTADOS_QA.md`, F2-CLOSE). Detalle de cada tarea OR1-01 a OR1-08 en `docs/BACKLOG.md`: sin cambios en esta actualización | `feat/orden-001`; integrada en `develop` vía Fase 2 |
| Fase 2 | Base técnica: API, Angular, PostgreSQL, migraciones, login, roles, contenedores | **Completada, aprobada e integrada en `develop`** (`F2-BE`, `F2-FE`, `F2-QA`, `F2-RUN`, `F2-DOC`, `F2-SEC: APROBADO`). `.NET` `17/17` unit + `60/60` int + `4/4` reg + `185/185` importer; `web` build 0 err + `21/21` Vitest; E2E Playwright `2/2` idempotentes; `trivy` 0 hallazgos prohibidos | `feat/fase-2-base` → merge `--no-ff` `4e5ad8a` en `develop` |
| Fase 3 | Vertical completo de una nómina (admin -> aprobación -> publicación -> búsqueda/descarga) | **100 % completada, verificada y con dictamen `F3-SEC: APROBADO`** (pendiente de merge `--no-ff` a `develop` tras orden explícita de Dalvi). `.NET` `517/517` (unit `181/181`, int `139/139`, reg `12/12`, importer `185/185`); `web` build 0 err + Vitest `140/140`; E2E Playwright `17/17` en dos corridas (confirmado); WCAG 2.2 AA / `360px` OK; `trivy` 0 hallazgos prohibidos (`docs/RESULTADOS_QA.md`, `F3-CLOSE` y `F3-CIERRE`) | `feat/fase-3-nomina` (desde `develop` `4e5ad8a`; lista para merge) |
| Ola 0 | Infraestructura base, solución, BD PostgreSQL y validación inicial | Absorbida por Fase 2 según plan (solución, PostgreSQL y compose ya creados) | — |

---

## Bloqueos / Decisiones abiertas

- **Decisiones de Dalvi (Fase 3, 2026-12-15 / 2026-12-16):** D1-D9 tomadas el 2026-12-15 (`docs/PLAN_FASE_3.md` §11) y **D10** el 2026-12-16 (tope por defecto de archivo a `200 MB` = `209_715_200` bytes en API/Nginx/Compose/Web, cerrando el supuesto provisorio de `25 MB` de `PLAN_FASE_3.md` §9). Preguntas con valor `PROVISORIO — revisar`: P2, P3, P5 (`LIMITE_PUBLICO_PETICIONES=120` / `60 s` por defecto en código, `60 req/min` propuesto en plan), P6, P7, P9, P10, P11. Cerradas: P1, P4, P8 y tope de archivo (D10).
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

- Tests de integración intermitentes en paralelo por estado estático de Brighter: **resuelto en Fase 3** (`LoggerFactoryBrighterEstable` + `BrighterInstanciasMultiplesRegressionTests`).
- Sin recuperación de MFA (códigos de respaldo ni reinicio).
- Sin protección de replay TOTP; clave del autenticador sin cifrar.
- `ForwardedHeaders` confía en redes privadas: no publicar el puerto de la API en producción.
- Mensajes de Identity en inglés.
- Sin endpoints para desactivar ni editar usuarios.
- Migración inicial con SQL de trigger de inmutabilidad agregado a mano.
- Contraste de colores y accesibilidad (WCAG 2.2 AA): **verificado en Fase 3** (`>= 4.5:1`, `:focus-visible`, labels/`role="alert"` y `360px` en vistas de portal y nómina). Pendiente definir marca/paleta definitiva (`docs/DESIGN_SYSTEM.md`).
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
- **D10 (2026-12-16):** el límite máximo por defecto de archivo pasa de `25 MB` (`PLAN_FASE_3.md` §9, provisorio) a **200 MB** (`209_715_200` bytes = `200 * 1024 * 1024`) en API (`OpcionesAlmacenamiento.TamanoMaximoBytes`, `Program.cs` con `FormOptions.BufferBody = false` y `MemoryBufferThreshold = 64 * 1024`), `docker-compose.yml` / `.env.example` (`ARCHIVO_TAMANO_MAXIMO_BYTES`), Nginx (`web/nginx.conf`: `client_max_body_size 205m;`, timeouts `300s`) y Angular (`archivos-admin.service.ts` `TOPE_BYTES`), para admitir los `374/374` archivos reales de `/nominas.zip` (incluidos `ORDENANZA-TRIBUTARIA-2022.pdf` de `41,4 MB` y `ORDENANZA-PRESUPUESTARIA-2022-2.pdf` de `175,9 MB`). En `P5` (`PLAN_FASE_3.md` §11.2, límite de peticiones público), `LIMITE_PUBLICO_PETICIONES` / `LIMITE_PUBLICO_VENTANA_SEGUNDOS` quedan por defecto en `120` peticiones / `60 s` (`PROVISORIO — revisar`).
- **D11 (2026-12-16), visor y formatos:** todo documento publicado se puede ver y descargar; visor en modal responsivo con controles solo de icono pequeño (sin texto visible); CSV en tabla; se aceptan `.pptx`, `.mp4` y `.svg` (`.pptx` solo descarga, sin vista previa); los `10` archivos restantes del ZIP se cargan como originales y se publican directamente en el portal local, sin borrador. Ningún subagente en Opus, tampoco para revisar (`AGENTS.md` §1.1 aún asigna `opus` a `architect-reviewer` y `security-qa-reviewer`: registro pendiente de actualizar).

## Cierre de Fase 3 y siguiente paso exacto (2026-12-16)

- **Rama:** `feat/fase-3-nomina` (pusheada a `origin/feat/fase-3-nomina`, **100 % completada, verificada y con dictamen `F3-SEC: APROBADO`**; la pausa anterior queda superada).
- **Entregables de cierre tras `4e87cf3`:**
  - Fix de ciclo de vida de `ApplicationLogging.LoggerFactory` de Brighter (`LoggerFactoryBrighterEstable`, `LoggerEstableBrighter`, `CicloVidaLoggerBrighter`, `ProveedorServiciosBrighter`) + test de regresión `BrighterInstanciasMultiplesRegressionTests.cs`.
  - Auditoría propia `publicaciones.reemplazada` en `TransicionPublicacionHandler` dentro de la misma transacción EF Core (`GuardarConAuditoriasAsync`), con unitarias (`TransicionPublicacionHandlerTests.cs`) e integración (`EndpointsFase3Tests.cs`).
  - Decisión **D10** (`200 MB` = `209_715_200` bytes) aplicada en API, Compose, `.env.example`, Nginx (`205m`, `300s`) y Angular (`TOPE_BYTES`).
  - Frontend: `codigoDeError` / `mensajeDeError` para 400/409/413/429, preselección `windows-1252` ante `codificacion_no_confirmada`, `recargarConservando` en 409, WCAG 2.2 AA (`>= 4.5:1`, `:focus-visible`, `role="alert"`) y responsive `360px` sin desborde (`17/17` archivos Vitest, `84/84` tests).
  - QA real y E2E: `NominasRealesZipTests.cs` verificó **374/374** archivos reales del ZIP autorizado (`0` rechazados, incluidos `28/28` CSV `*SICCA*.csv` en `windows-1252` y los 2 PDF de `41,4 MB` y `175,9 MB`); `tests/e2e/run-e2e.sh` higienizado y `tests/e2e/fase3-nomina.spec.ts` en verde (`8/8` en 2 corridas idempotentes + `--force-recreate api`); `trivy` con `0` hallazgos prohibidos.
  - Dictamen **`F3-SEC: APROBADO`** (0 bloqueantes; 3 observaciones informativas menores registradas en `docs/RESULTADOS_QA.md`, sección `F3-CLOSE`).
- **Variables de entorno vigentes:** `ARCHIVO_TAMANO_MAXIMO_BYTES` (`209715200`), `LIMITE_PUBLICO_PETICIONES` (`120`), `LIMITE_PUBLICO_VENTANA_SEGUNDOS` (`60`).
- **Conciliación 1 a 1 del archivo público (`Puerto Adela - archivo publico.zip`):**
  - Total físico en `archivos/`: **384** archivos (`957,527,475` B = `resumen.json` `bytes_descargados`; `375` SHA-256 únicos), **60** páginas en `paginas.json`, **384** filas en `inventario.json` (`0` con `error`, `4` enlaces externos `fbcdn`, `1` incidencia `404` en `/resumen-anual`).
  - **374/374** archivos de formatos admitidos (`.pdf` 196, `.jpg` 80, `.jpeg` 49, `.csv` 28, `.png` 12, `.xls` 6, `.xlsx` 3; `816,662,433` B, `365` SHA-256 únicos): **100 % probados en `NominasRealesZipTests` y 100 % cargados, publicados y verificados `200 OK` byte a byte** en el stack local (`11` módulos públicos, `132` publicaciones `published`, `374` `publicaciones_archivos`, `254` `publicaciones_modulos` tras completar `2` referencias temáticas cruzadas, `0` faltantes físicos ni de referencias en formatos admitidos).
  - **10/384** archivos físicos (`140,865,042` B) rechazados por `POST /api/admin/archivos` con `400 archivo_invalido` por extensión no habilitada en Fase 3: `1` `.pptx` (`RENDICION-DE-CUENTA-INVERSIONES-2022.pptx`, `21,560,541` B), `8` `.mp4` municipales (`video/mp4`, entre `663,114` B y `33,754,078` B) y `1` `.svg` (`submit-spin.svg`, `509` B). Detalle completo en `docs/RESULTADOS_QA.md` (`F3-CLOSE`). Decisión D11 (2026-12-16): se cargan y publican como originales; la causa del rechazo ya está resuelta en código y la carga sigue pendiente.

## Cómo retomar

- **Estado de rama y calidad:** `feat/fase-3-nomina` (sin integrar en `develop`), con `.NET` `517/517` (unitarias `181`, integración `139`, regresión `12`, importer `185`), `web` build `0` errores + Vitest `140/140`, Playwright E2E `17/17` en dos corridas, `trivy` `0` hallazgos prohibidos y dictamen **`F3-SEC: APROBADO`**. Los commits de cierre (`feat(fase-3)` con MFA configurable y `docs(fase-3)`) se registran en `docs/CHANGELOG.md` (`F3-CIERRE`).
- **Opción MFA local (`F3-CIERRE`):** `Seguridad:MfaObligatorio` (compose: `MFA_OBLIGATORIO`, por defecto `true`). Solo en el `.env` local con `false` se permite login con contraseña sin MFA; el log avisa y la auditoría registra `sin_mfa`. Al volver a `true`, las sesiones iniciadas sin MFA pierden acceso administrativo. Decisión expresa de Dalvi, excepción a la regla 8 de `CLAUDE.md` limitada al entorno local. **No pasó por revisión de seguridad independiente.** Los secretos MFA no se tocaron.
- **Riesgo pendiente:** no hay respaldo automático conjunto de la base y del volumen `portal_archivos`; los respaldos hechos cubren solo la base (`archivo-local/respaldos/`).
- **Stack local activo:** `docker compose` corriendo (`WEB_PORT=4202`, `API_PORT=5081`, Postgres `5432`, configurado en `.env` local no trackeado; `FacturacionPy` usa `4200`/`4201`/`5080`) con `11` módulos, `132` publicaciones `published` y `374/374` archivos admitidos del ZIP cargados. Carpeta local `/Puerto Adela - archivo publico/` ignorada en `.gitignore`.
- **Visor de documentos (`F3-VISOR`, 2026-12-16):** implementado y verificado (ver `docs/RESULTADOS_QA.md`).
- **Carga de los 10 archivos (`F3-CIERRE`, 2026-12-16):** hecha en el portal local. De `374` a `384` archivos y de `132` a `136` publicaciones publicadas, sin borradores, duplicados ni huérfanos. SHA-256 de los 10 idéntico por la ruta pública. Ubicación: `1` pptx en la ficha existente de rendición de cuentas 2022; `4` mp4 en la del 7.º aniversario; `1` mp4 en la de SENEPA; `3` mp4 sin página de origen y el svg en `4` fichas nuevas del módulo `noticias-y-actividades`, sin fecha ni año. Verificado en el navegador integrado: video H.264 real, SVG, aviso y descarga del PPTX, un CSV y un PDF reales. No se hizo en producción.
- **Siguiente paso exacto:** merge `--no-ff` de `feat/fase-3-nomina` a `develop` y `git push origin develop`, **solo con autorización expresa de Dalvi**. No se ha hecho ningún merge ni PR.

## F3-MERGE — Fase 3 integrada a develop (2026-12-16)

- Fase 3 integrada a `develop` por autorización de Dalvi del 2026-12-16. Dictamen `F3-LOGIN-SEC` APROBADO (`security-qa-reviewer`, sonnet, por lectura de código), que cubrió también las correcciones posteriores a `F3-VISOR-SEC`.
- `tests/e2e/run-e2e.sh` corregido: fuerza `MFA_OBLIGATORIO=true` en el stack efímero y `--down` funciona sin variables previas.
- Mejoras de severidad baja pendientes: (a) `ValidadorSvg` y nodos de texto de `<style>` (evasión de `url(`/`@import`, mitigado por CSP sandbox); (b) `LectorCsv` sin tope de celda en comillas escapadas (hasta 20 MB por lectura); (c) cupo de concurrencia de `/csv` liberado antes de terminar el hilo si el cliente cancela.
- **Siguiente paso exacto:** corregir esas tres con regresión y definir con Dalvi la Fase 4 o el respaldo automático de base y documentos.

## OLA1-REDISENO-PUBLICO — Cierre de feat/rediseno-publico (2026-12-19)

- **Rama / commit:** `feat/rediseno-publico` (`3027439`), con dictamen **`APROBADO`** de `security-qa-reviewer` para merge `--no-ff` a `develop`.
- **Verificación real (100 % verde):**
  - Angular Vitest (`docker build --no-cache --target test --progress=plain -t portal-web-test web/`): `48/48` archivos, `297/297` tests pasados (`cabecera-publica.spec.ts` `11/11`, `0` fallos).
  - `.NET` (`dotnet test` con `TEST_POSTGRES` real): `401/401` pasados (`191` unitarias, `194` integración, `16` regresión, `0` fallos, `0` omitidos).
  - Playwright E2E (`tests/e2e/run-e2e.sh` + `--down`): `37/37` pasados, stack efímero bajado.
  - Licencias (`trivy fs --scanners license --quiet .`): `0` hallazgos prohibidos (solo `MIT`, `Apache-2.0`, `PostgreSQL` y `0BSD` para `tslib`).
- **Siguiente paso exacto:** ejecutar merge `--no-ff` de `feat/rediseno-publico` a `develop` y `git push origin develop` tras orden expresa de `@coordinator` / dueño.

## OLA2-IMPORTER-FILTER — Cierre de `feat/importer-miniaturas` (2026-12-19)

- **Rama:** `feat/importer-miniaturas` (desde `develop` `828a267`), con dictamen **`APROBADO`** de `security-qa-reviewer`.
- **Implementación:** `WpAssetFilter.cs` (`GeneratedRegex` con timeout `100 ms` para miniaturas WP `-\d+x\d+(?=\.[^./]+$)` y `/wp-content/plugins/`), `ZipInventoryRunner.cs` (omite antes de hashear y filtra `EntradasFueraDeInventario`) y `ZipInventorySummary.cs` (`Omitidos`).
- **Verificación real (100 % verde):**
  - `dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests/TransparenciaPuertoAdela.Importer.Tests.csproj --verbosity minimal` → `203/203` pasadas (`0` fallos, `0` omitidos; incluye `17` casos en `WpAssetFilterTests` y regresión `Regresion_omits_wp_thumbnails_and_plugin_assets_without_polluting_outside`).
  - `trivy fs --scanners license --quiet .` → exit `0`, sin licencias prohibidas.
- **Siguiente paso exacto:** commit y merge `--no-ff` de `feat/importer-miniaturas` a `develop` y `git push origin develop` tras orden expresa de `@coordinator`.

## OLA3-ARCHIVAR-BUZON — Baja lógica de Buzón en stack local (2026-12-19)

- **Publicación:** `e26708ac-44f7-4b2d-83cd-4e74c8e67c20` ("Buzón de Quejas y Sugerencias", único adjunto `submit-spin.svg`).
- **Operación vía API oficial (`http://localhost:5081`, sin `psql`):**
  - `GET /api/publico/publicaciones/e26708ac-44f7-4b2d-83cd-4e74c8e67c20` inicial: `200` (`version: 1`, `tokenConcurrencia: 4`).
  - `POST /api/admin/publicaciones/e26708ac-44f7-4b2d-83cd-4e74c8e67c20/archivar` (`versionEsperada: 4`, motivo: decisión del dueño de no tener Buzón en el portal v1): `200`.
  - `GET /api/publico/publicaciones/e26708ac-44f7-4b2d-83cd-4e74c8e67c20` posterior inmediato: `200` (probable caché de respuesta pública).
- **Verificación listado público:** `GET /api/publico/publicaciones?busqueda=Buzon` ya NO incluye `e26708ac-44f7-4b2d-83cd-4e74c8e67c20` (solo devuelve `f4acef19-...`). El detalle por ID (`?v=2`) sigue devolviendo `200` al quedar `archived` (estado histórico/terminal).
- **Decisión Letras de Leyes 5189/5282:** las publicaciones con 2 letras (`G+H`, `C+J`, `C+Q`) se mantienen en **ambas** secciones.

## OLA4-LETRAS-LEYES e IDENTIDAD-VISUAL — Cierre de `feat/letras-leyes` (2026-12-19)

- **Rama:** `feat/letras-leyes` (desde `develop` `559f688`), con dictamen **`APROBADO`** de `security-qa-reviewer`.
- **Backend / BD:** entidades `ModuloLetra` y `PublicacionLetra`, migración EF Core `20261219184407_AgregarModulosLetras` (aplicada vía `AplicarMigracionesAsync()`, siembra A–I para `ley-5189-2014`, A–Q para `ley-5282-2014` y 103 vínculos `cruzado` con `WHERE EXISTS` + `ON CONFLICT DO NOTHING`), DTOs y endpoints públicos con `letras`.
- **Frontend / Logos oficiales:**
  - `listado-publico-page.ts`: agrupación por incisos con publicaciones arriba, duplicación de fichas con 2 letras en ambas secciones, bloque `"Otros documentos de la ley"` y `<details class="incisos-vacios">` plegado accesible.
  - `web/public/escudo-puerto-adela.png` (`512x512`, fondo negro exterior removido) y `web/public/logo-administracion-2026-2031.png` integrados en `cabecera-publica.ts` y `pie-publico.ts`.
  - Stack local (`OLA4-IDENTIDAD-VISUAL`): publicación `6b2e9976-7a40-479a-b6d0-0c4cebea4897` actualizada vía flujo oficial versionado (`nueva-version` → `PUT` → `enviar-revision` → `aprobar` → `publicar`, `version: 3`) con los 2 logos oficiales vigentes.
- **Verificación real (100 % verde):**
  - Vitest Angular: `48/48` archivos, `298/298` tests pasados.
  - `.NET` (`TEST_POSTGRES` real): `401/401` (`191` unitarias, `194` integración, `16` regresión).
  - Playwright E2E (`tests/e2e/run-e2e.sh` + `--down`): `37/37` pasados.
  - Licencias (`trivy fs --scanners license --quiet .`): exit `0`, sin licencias prohibidas.
  - Stack local (`docker compose up -d --build api web`): `api` healthy, `web` HTTP `200`, `ley-5189-2014` (`C:19, D:8, E:3, G:3, H:2, I:3`) y `ley-5282-2014` (`C:29, E:19, I:3, J:13, Q:1`).
- **Siguiente paso exacto:** commit y merge `--no-ff` de `feat/letras-leyes` a `develop` y `git push origin develop` tras orden expresa de `@coordinator`.

## OLA5-INICIO-REDES — Cierre de `feat/inicio-y-redes-sociales` (2026-12-19)

- **Rama:** `feat/inicio-y-redes-sociales` (desde `develop` `c66ff5e`), con dictamen **`APROBADO`** de `security-qa-reviewer`.
- **Backend / RBAC:** reutiliza `ContenidoInstitucional` (`grupo = 'redes'`, sin nueva migración ni permisos huérfanos); `GET /api/publico/redes-sociales` (anónimo), `GET /api/admin/redes-sociales` (`Permisos.ContenidosRead`) y `PUT /api/admin/redes-sociales` (`Permisos.ContenidosWrite`, `ValidadorRedesSociales.cs` con `https://` y hosts permitidos FB/IG, `/p/` o `/reel/` máx. 6, concurrencia por `versionEsperada`).
- **Frontend / CSP:**
  - `web/nginx-security-headers.conf`: `frame-src https://www.facebook.com https://web.facebook.com https://www.instagram.com;`.
  - `home-page.ts`: eliminado el bloque redundante `<nav class="accesos-zona">`; agregado `<app-portada-redes />` debajo de Noticias.
  - `noticias-page.ts`: agregado `<app-portada-redes [respetarVisibilidadInicio]="false" />` al pie.
  - `contenidos-page.ts`: integrado formulario `redes-sociales-form.ts`.
- **Verificación real (100 % verde):**
  - Vitest Angular: `49/49` archivos, `301/301` tests pasados.
  - `.NET` (`TEST_POSTGRES` real): `409/409` (`199` unitarias, `194` integración, `16` regresión).
  - Playwright E2E (`tests/e2e/run-e2e.sh` + `--down`): `37/37` pasados.
  - Licencias (`trivy fs --scanners license --quiet .`): exit `0`, sin licencias prohibidas.
  - Stack local (`docker compose up -d --build api web`): `api` healthy, `web` HTTP `200`, `GET /api/publico/redes-sociales` HTTP `200`.
- **Siguiente paso exacto:** commits atómicos, merge `--no-ff` de `feat/inicio-y-redes-sociales` a `develop` y `git push origin develop` tras orden expresa de `@coordinator`.

## OLA6-FIX-COOKIE-SAFARI — Cierre de `feat/fix-safari-cookie-local` (2026-12-19)

- **Rama:** `feat/fix-safari-cookie-local` (desde `develop` `6a0fde8`), con dictamen **`APROBADO`** de `security-qa-reviewer`.
- **Causa raíz y fix:** eliminada línea 69 (`o.Cookie.SecurePolicy = CookieSecurePolicy.Always;`) en `src/TransparenciaPuertoAdela.Security/Identidad/SeguridadServiceCollectionExtensions.cs`, que sobrescribía `SameAsRequest` en `Development`. En `Production`/`Staging` `portal.sid` sigue siendo `CookieSecurePolicy.Always` (conservando `HttpOnly = true`, `SameSite = Strict`, `Path = "/"`).
- **Verificación real:**
  - `TransparenciaPuertoAdela.RegressionTests`: `18/18` pasadas (incluye `SafariCookieLocalTests.cs`: `SameAsRequest` en `Development`, `Always` en `Production`).
  - `trivy fs --scanners license --quiet .`: exit `0`, sin licencias prohibidas.
  - `docker compose up -d --build api`: `ASPNETCORE_ENVIRONMENT=Development` confirmado en `portal-transparencia-api-1`.
- **Siguiente paso exacto:** commits atómicos, merge `--no-ff` a `develop` y `git push origin develop` tras orden expresa de `@coordinator`.

## OLA7-FIX-ADJUNTO-PUBLICACION — Archivo no subido en fichas de publicación (2026-12-19)

- **Rama:** `feat/fix-adjunto-publicacion`, sin commit. Cambios sin confirmar en `web/src/app/features/admin/publicaciones/publicacion-form-page.{ts,html,spec.ts}`.
- **Problema y arreglo:** un archivo elegido pero no subido se ignoraba en silencio al guardar, enviar o publicar la ficha. Ahora se sube primero y luego se guarda; si falla, se aborta con error; botones deshabilitados durante la subida; avisos y botón para descartar.
- **Regresión:** 5 casos nuevos en `publicacion-form-page.spec.ts` (fallan contra el código original, pasan con el arreglo).
- **Verificación real:** `ng test` `306/306` (`49` archivos); build de producción OK.
- **No ejecutado:** suite .NET (no cambió), E2E, prueba manual en navegador, revisión `security-qa-reviewer`.
- **Siguiente paso exacto:** que el dueño pruebe la subida; luego commit, revisión y merge `--no-ff` a `develop`, y `git push origin`.

## Ajustes en `feat/fix-adjunto-publicacion` — Buscador de Inicio y redes sociales (2026-12-19)

- **Rama:** `feat/fix-adjunto-publicacion`, sin commit. Cambios sin confirmar en `web/src/app/features/home/home-page.ts`, `home-page.spec.ts`, `src/TransparenciaPuertoAdela.Api/Endpoints/AdminContenidosEndpoints.cs` y nueva `tests/regression/TransparenciaPuertoAdela.RegressionTests/RedesSocialesNoSeActualizabanRegressionTests.cs`.
- **Buscador del inicio:** texto blanco por herencia de `.hero` en el input con fondo blanco. Arreglado; el dueño confirmó que quedó solucionado.
- **Redes sociales:** `PUT /api/admin/redes-sociales` no se actualizaba tras el primer guardado (entidades leídas con `AsNoTracking`). Arreglado; pendiente de prueba del dueño.
- **Pendientes detectados (sin tocar):** ese PUT no audita, no es atómico (4 guardados) e ignora en silencio errores de dominio (URL > 500 caracteres).
- **No ejecutado:** suite .NET completa, E2E, revisión `security-qa-reviewer`.
- **Siguiente paso exacto:** prueba del dueño de redes sociales, suite completa, revisión `security-qa-reviewer`, commit, merge `--no-ff` a `develop` y `git push origin`.

## FRONT-PORTADA-01 — Rediseño de portada y cabecera (2026-12-19)

- **Rama:** `feat/fix-adjunto-publicacion`, sin commit. Cambios en `web/src/app/shared/ui/cabecera-publica.{ts,spec.ts}`, `pie-publico.ts`, `web/src/app/features/home/` (hero, `portada-accesos.ts`, bandera WebGL/CPU, `follaje-viento.ts`), `web/src/styles.css`, `web/src/index.html`, `web/nginx.conf` y activos en `web/public/imagenes/`.
- **Alcance aprobado visualmente por el dueño:** paleta carbón con acentos rojos; cabecera con filete tricolor; hero con buscador y cuatro accesos; bandera paraguaya animada con pausa y `prefers-reduced-motion`; árboles animados con máscara; optimización de imágenes, preload, gzip y caché.
- **Limitación aceptada "de momento":** la máscara del follaje incluye casa y postes del fondo, que se mueven un poco.
- **Verificado:** Vitest completo `325/325` (54 archivos), build OK (corrido antes del último ajuste de intensidad del follaje); E2E `front-portada.spec.ts` `2/2` contra el portal local; revisión visual en 375, 768 y 1440 px.
- **No verificado:** `front-publico.spec.ts` (escribe datos, no corrido contra la base real), contraste AA del texto sobre la foto, Safari/iPhone real, LCP y red lenta, equipos lentos.
- **Siguiente paso exacto:** correr `front-publico.spec.ts` en el entorno E2E descartable y medir contraste antes del merge a `develop`.
