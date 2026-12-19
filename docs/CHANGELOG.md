# Changelog — `TransparenciaPuertoAdela`

Todos los cambios relevantes, cierres de ola y decisiones arquitectónicas (ADR) se registran en este archivo.

## [Unreleased] — 2026-12-19 — FRONT-PORTADA-01: rediseño de portada y cabecera (feat/fix-adjunto-publicacion)
### Cambiado
- Paleta de verde a carbón neutro con acentos rojos (para no parecer de un partido); azul solo en la bandera y el filete tricolor.
- Cabecera blanca con filete tricolor, escudo más grande y logo del mandato al lado, sin aumentar el alto. El texto "Municipalidad de Puerto Adela" queda solo para lectores de pantalla. Menú completo desde 68rem.
- Hero: foto existente, título "Puerto Adela", buscador en una sola pieza y cuatro accesos con iconos (`web/src/app/features/home/portada-accesos.ts`). Corregidos: hueco vacío a 768 px y superposición del botón de pausa con Buscar a 360/375 px.
- Bandera paraguaya animada: tela simulada en CPU (Verlet) y WebGL propio sin librerías; anverso y reverso oficiales (SVG de dominio público de Wikimedia Commons); mástil y driza. Ancho 53,5 % en móvil, 40 % en tablet, 28-30 % en escritorio. Botón de pausa, respeta `prefers-reduced-motion`; sin WebGL no se muestra.
- Árboles de la foto animados (`follaje-viento.ts`) con máscara; mismo viento y pausa que la bandera.
- Velocidad: foto AVIF con respaldo WebP (escritorio 264→114 KB, móvil 170→55-57 KB), preload, escudo 321→32 KB y logo 59→28 KB como copias derivadas (originales intactos), gzip del JS (292→90 KB) y caché en `web/nginx.conf`.
### Limitaciones aceptadas
- La máscara del follaje incluye casa y postes del fondo, que se mueven un poco. Aceptado por el dueño "de momento".
### Verificado
- Vitest completo: 54 archivos, `325/325` pasadas; build OK. Corrido ANTES del último ajuste de intensidad del follaje.
- E2E `front-portada.spec.ts`: `2/2` contra el portal local.
- Revisión visual en 375, 768 y 1440 px. Aprobada visualmente por el dueño.
### No verificado
- `front-publico.spec.ts` (escribe datos; no corrido contra la base real), contraste AA del texto sobre la foto, Safari/iPhone real, LCP y red lenta, equipos lentos.
- Sin commit. Sin integrar a `develop` ni a producción.

## [Unreleased] — 2026-12-19 — Fix buscador de Inicio y guardado de redes sociales (feat/fix-adjunto-publicacion)
### Corregido
- Buscador principal del inicio con letras en blanco: `.hero` heredaba color blanco en el input de fondo blanco. Arreglo en `web/src/app/features/home/home-page.ts`. Regresión en `home-page.spec.ts` (sin el arreglo falla 1 caso). Confirmado por el dueño.
- Redes sociales no se actualizaban tras el primer guardado: `PUT /api/admin/redes-sociales` modificaba entidades leídas con `AsNoTracking`. Arreglo en `src/TransparenciaPuertoAdela.Api/Endpoints/AdminContenidosEndpoints.cs`. Regresión en `tests/regression/TransparenciaPuertoAdela.RegressionTests/RedesSocialesNoSeActualizabanRegressionTests.cs` (con arreglo 1/1 pasa; sin arreglo falla).
### Pendiente (detectado, sin tocar)
- Ese PUT no audita, no es atómico (4 guardados) e ignora en silencio errores de dominio (URL > 500 caracteres).
### Verificado
- `home-page.spec.ts`: 8/8 pasadas.
- Prueba de regresión de redes sociales: 1/1 pasada (solo esa prueba).
- No ejecutado: suite .NET completa, E2E, revisión `security-qa-reviewer`. Sin commit.

## [Unreleased] — 2026-12-19 — OLA7-FIX-ADJUNTO-PUBLICACION: archivo no subido en fichas de publicación (feat/fix-adjunto-publicacion)
### Corregido
- Al guardar, enviar o publicar una ficha, un archivo elegido pero no subido se ignoraba en silencio. Arreglo en `web/src/app/features/admin/publicaciones/publicacion-form-page.{ts,html}`: se sube primero y luego se guarda; si la subida falla, se aborta con error; botones deshabilitados durante la subida; avisos y botón para descartar.
- Regresión: 5 casos nuevos en `publicacion-form-page.spec.ts` (fallan contra el código original, pasan con el arreglo). Están en el spec Angular porque `tests/regression/` solo tiene proyecto .NET.
### Verificado
- `ng test`: `306/306` pasadas (`49` archivos).
- Build de producción `ng build`: OK.
- No ejecutado: suite .NET (no cambió), E2E, prueba manual en navegador, revisión `security-qa-reviewer`. Sin commit.

## [Unreleased] — 2026-12-19 — OLA6-FIX-COOKIE-SAFARI: cookie `portal.sid` en HTTP local (feat/fix-safari-cookie-local)
### Corregido
- Eliminada sobrescritura `o.Cookie.SecurePolicy = CookieSecurePolicy.Always` en `SeguridadServiceCollectionExtensions.cs:69`, permitiendo `SameAsRequest` en `Development` (Safari sobre `http://localhost:4202`) y manteniendo `Always` en `Production`/`Staging`.
- Test de regresión permanente `SafariCookieLocalTests.cs`.
### Verificado
- `TransparenciaPuertoAdela.RegressionTests`: `18/18` pasadas.
- `trivy fs --scanners license --quiet .`: `0` hallazgos prohibidos.
- `docker compose up -d --build api`: `ASPNETCORE_ENVIRONMENT=Development` confirmado.
- Dictamen `security-qa-reviewer`: **APROBADO** para commit y merge `--no-ff` a `develop`.

## [Unreleased] — 2026-12-19 — OLA5-INICIO-REDES: limpieza de Inicio y módulo de Redes Sociales (feat/inicio-y-redes-sociales)
### Agregado
- Backend: `GET /api/publico/redes-sociales` (anónimo), `GET/PUT /api/admin/redes-sociales` (`Permisos.ContenidosRead`/`ContenidosWrite`, reutiliza `ContenidoInstitucional` grupo `redes`) y `ValidadorRedesSociales.cs` (`https://`, hosts FB/IG permitidos, `/p/` o `/reel/` máx. 6).
- Frontend: `portada-redes.ts` (botones directos `rel="noopener noreferrer"` + embeds `<iframe loading="lazy">` sanitizados) en Inicio debajo de Noticias y al pie de `/noticias`; formulario `redes-sociales-form.ts` en Admin.
- CSP: `frame-src https://www.facebook.com https://web.facebook.com https://www.instagram.com;` en `web/nginx-security-headers.conf`.
### Eliminado
- Bloque redundante `<nav class="accesos-zona">` en `web/src/app/features/home/home-page.ts`.
### Verificado
- Vitest Angular: `49/49` archivos, `301/301` tests pasados.
- `.NET` (`TEST_POSTGRES` real): `409/409` (`199` unitarias, `194` integración, `16` regresión).
- Playwright E2E: `37/37` pasados (`--down` ejecutado).
- `trivy fs --scanners license --quiet .`: `0` hallazgos prohibidos.
- Dictamen `security-qa-reviewer`: **APROBADO** para commit y merge `--no-ff` a `develop`.

## [Unreleased] — 2026-12-19 — OLA4-LETRAS-LEYES: incisos de Leyes 5189/5282 y logos oficiales (feat/letras-leyes)
### Agregado
- Backend/BD: `ModuloLetra`, `PublicacionLetra` y migración EF Core `20261219184407_AgregarModulosLetras` (incisos A–I de Ley 5189, A–Q de Ley 5282 y 103 vínculos `cruzado` resilientes).
- API pública: `letras` en `GET /api/publico/modulos/{slug}` y `GET /api/publico/publicaciones` (filtro opcional `?letra=`).
- Frontend: agrupación por incisos en `listado-publico-page.ts` (publicaciones con 2 letras en ambas secciones, bloque "Otros documentos de la ley" y `<details class="incisos-vacios">` plegado).
- Identidad visual: `/escudo-puerto-adela.png` y `/logo-administracion-2026-2031.png` en `web/public/`, `cabecera-publica.ts` y `pie-publico.ts`; publicación `6b2e9976-7a40-479a-b6d0-0c4cebea4897` actualizada a `version: 3` vía API oficial en el stack local.
### Verificado
- Vitest Angular: `48/48` archivos, `298/298` tests pasados.
- `.NET` (`TEST_POSTGRES` real): `401/401` (`191` unitarias, `194` integración, `16` regresión).
- Playwright E2E: `37/37` pasados (`--down` ejecutado).
- `trivy fs --scanners license --quiet .`: `0` hallazgos prohibidos.
- Dictamen `security-qa-reviewer`: **APROBADO** para commit y merge `--no-ff` a `develop`.

## [Unreleased] — 2026-12-19 — OLA3-ARCHIVAR-BUZON: baja lógica de Buzón en stack local
### Cambiado
- Archivada vía API oficial (`POST /api/admin/publicaciones/e26708ac-44f7-4b2d-83cd-4e74c8e67c20/archivar` → `200`) la publicación "Buzón de Quejas y Sugerencias" (`submit-spin.svg`) en el stack local por decisión del dueño. El listado público activo (`?busqueda=Buzon`) ya no la incluye; el detalle por ID (`?v=2`) devuelve `200` al quedar `archived` (estado histórico/terminal).
- Decisión Letras de Leyes 5189/5282: las publicaciones con 2 letras (`G+H`, `C+J`, `C+Q`) se mantienen en **ambas** secciones.

## [Unreleased] — 2026-12-19 — OLA2-IMPORTER-FILTER: filtro de miniaturas WP y activos de plugins (feat/importer-miniaturas)
### Agregado
- `WpAssetFilter.cs`: omite miniaturas autogeneradas de WordPress (`-\d+x\d+(?=\.[^./]+$)`, `GeneratedRegex` con timeout `100 ms`) y activos técnicos de plugins (`/wp-content/plugins/`).
- `ZipInventorySummary.cs`: contador `Omitidos`.
### Cambiado
- `ZipInventoryRunner.cs`: omite esos activos antes de hashear y los excluye de `EntradasFueraDeInventario`.
### Verificado
- `TransparenciaPuertoAdela.Importer.Tests`: `203/203` pasadas (`17` unitarias nuevas + regresión permanente).
- `trivy fs --scanners license --quiet .`: `0` hallazgos prohibidos.
- Dictamen `security-qa-reviewer`: **APROBADO** para commit y merge `--no-ff` a `develop`.

## [Unreleased] — 2026-12-19 — OLA1-REDISENO-PUBLICO: rediseño visual del sitio público (feat/rediseno-publico)
### Cambiado
- Rediseño visual del sitio público en `feat/rediseno-publico` (`3027439`), manteniendo landmarks semánticos, diálogo móvil accesible (`role="dialog"`, `aria-modal="true"`, trampa de foco, `Escape`), `prefers-reduced-motion: reduce`, áreas de toque >= 44 px y foco visible (`3px`).
### Verificado
- Angular Vitest (sin caché): `48/48` archivos, `297/297` tests pasados (`cabecera-publica.spec.ts` `11/11`).
- `.NET` (`TEST_POSTGRES` real): `401/401` pasados (`191` unitarias, `194` integración, `16` regresión).
- Playwright E2E (`tests/e2e/run-e2e.sh`): `37/37` pasados, stack efímero bajado (`--down`).
- Licencias (`trivy fs --scanners license --quiet .`): `0` hallazgos prohibidos.
- Dictamen `security-qa-reviewer`: **APROBADO** para merge `--no-ff` a `develop`.
### Pendiente
- Siguiente paso exacto: merge `--no-ff` de `feat/rediseno-publico` a `develop` y `git push origin develop` (pendiente de orden expresa).

## [Unreleased] — 2026-12-18 — CIERRE-SUBMENUS: submenú, categorías y medios; merge a develop (feat/submenus-categorias)
### Agregado
- Menú Transparencia desplegable con tres grupos guardados en la base (migración `20261218120000_GruposDeModulos`): Rendición y control, Leyes de transparencia, Normativa y documentos. Filtrar por un grupo incluye sus categorías.
- API de módulos con `totalPublicaciones`; ruta de navegación, categorías relacionadas y botones por año y tipo.
### Cambiado
- Publicaciones: fotos en carrusel sin modal ni nombres; videos en reproductor directo; "Procedencia" quitada de la pantalla (el dato sigue en la API, ver `STATE.md`).
- E2E actualizados a filtros por botones, video directo y submenú (`9155c30`, `test(e2e)`).
### Corregido
- La foto de portada tapaba el buscador y los accesos (`1ac1278`, con regresión).
- Fotos repetidas: el importador trajo las miniaturas de WordPress (21 publicaciones, unas 60 imágenes de más). Se ocultan en pantalla; no se borró nada.
- Al navegar rápido, una respuesta vieja pisaba a la nueva (con regresión).
### Verificado
- Vitest 291; .NET unitarias 191; integración 194; regresión 16; importador 185; E2E 37/37; `trivy` sin licencias prohibidas, secretos ni HIGH/CRITICAL.
- Revisión de código: APROBADO (revisor en sonnet).
- El merge incluye `feat/front-publico`; sus E2E pendientes quedan cubiertos por esta corrida.
### No probado
- Prueba de integración con el ZIP real de nóminas: probablemente no se ejecutó porque el archivo no estaba montado.
- Sin probar: iPhone/Safari real, deslizar con el dedo, reproducir un video real.
### Pendiente
- Requisitos antes de producción (sección de `docs/STATE.md`, decisión del dueño: se dejan para antes de publicar).
- Siguiente paso exacto: en `docs/STATE.md`.

## [Unreleased] — 2026-12-16 — FRONT-E8: cierre del front público con E2E pendientes (feat/front-publico)
### Agregado
- Páginas `/servicios`, `/autoridades`, `/ciudad` y `/contacto`, portada según prototipo y "Textos del sitio" en el panel (`4b7a208`, `ca5a56e`, `670c786`).
### Cambiado
- MFA obligatorio fuera de Development/Local y módulos ocultos fuera del sitio público (`8d1055c`). Dictamen de seguridad APROBADO.
- Selectores exactos en recorridos E2E (`exact: true`) en `tests/e2e/fase3-nomina.spec.ts` y `tests/e2e/front-publico.spec.ts`.
### Verificado
- .NET unitarias 191/191, integración 189/189, regresión 16/16; Angular 244/244; trivy sin HIGH/CRITICAL ni secretos.
- E2E no está en verde: `fase3-nomina` "flujo completo con CSV real del ZIP" agota 60 s (causa desconocida); `front-publico.spec.ts:553` foco visible en `/noticias` a 360 px falla en 4 enlaces.
### Pendiente
- Resolver ambos E2E y correr solo esos dos archivos; luego pedir permiso a Dalvi para integrar a `develop`. Pendiente de Dalvi: escudo; dirección, correo, teléfono y horario.

## [Unreleased] — 2026-12-16 — FRONT-CIERRE: transparencia y textos institucionales cerrados en pantalla; front pausado (feat/front-publico)
### Agregado
- E4 Transparencia (`8ea576d`): filtros, lista por año, visores desde el listado y ficha con migas.
- E6 parte API (`5f6eab6`): textos institucionales editables, migración `ContenidosInstitucionales`, `excluirModuloSlug` para excluir noticias de los documentos. 29 pruebas de contenidos y 181 unitarias.
### Corregido
- Revisión en pantalla a 1280 y 360 px (`3464b63`, `fix(front): correcciones de la revisión en pantalla`): altura de fotos en noticias, columnas de la tabla desalineadas, título vacío en `/transparencia/:slug` (con regresión en `listado-publico-page.spec.ts`) y tipo de documento sin etiqueta en la ficha.
### Verificado
- Vitest 33 archivos, 210 pruebas en verde; build OK.
- Pendiente de verificar: integración completa, regresión completa, Playwright, trivy, revisión de seguridad. Contraste del título sobre la foto sin medir.
### Datos
- Portal local actualizado: 136 publicaciones (110 documentos, 26 noticias). Respaldo: `archivo-local/respaldos/portal-dev-antes-front-publico-20261216-135647.dump`.
- Solo lectura: 7 fichas publicadas con un mismo archivo repetido (mismo sha256) en la versión vigente, 8 copias sobrantes. No se borró nada (detalle en `docs/RESULTADOS_QA.md`, `FRONT-CIERRE`).
### Pendiente
- Páginas `/servicios`, `/autoridades`, `/ciudad` y `/contacto` y sus bloques en la portada; edición de textos en el panel; E8.
- Detalles menores: 401 de `/api/auth/me` en consola en páginas públicas; slugs cortados en las tildes; año de 2 dígitos en "Publicada"; archivos repetidos.
- Pendiente de Dalvi: escudo; dirección, correo, teléfono y horario.
- Siguiente paso exacto: sonnet frontend hace las 4 páginas y la edición en el panel con `GET /api/publico/contenidos` y `/api/admin/contenidos`; después E8; integrar a `develop` solo con permiso de Dalvi.

## [Unreleased] — 2026-12-16 — FRONT-PAUSA: front público pausado y documentado (feat/front-publico, sin verificar)
### Agregado
- Estado de avance del front público en `docs/PLAN_FRONT_PUBLICO.md` y `docs/STATE.md`: pausa por pedido de Dalvi.
### Hecho y guardado
- E0; E1 base visual (`75798f0`); E2 orden por período, filtros y archivos en la API (`12359bd`, migración `PublicacionesOrdenPeriodo`, 87 pruebas relacionadas más 2 de migración; regresión verificada con el orden viejo y el nuevo); E3 portada y E5 noticias (`e13df8c`, 36 specs).
### Sin verificar (a medias)
- E4 Transparencia: falta ficha, specs nuevos, reescribir `listado-publico-page.spec.ts`, build limpio con `npm ci` (falta `pdfjs-dist`), revisión 1280 y 360 px, y parámetro en la API para separar noticias de documentos.
- E6 API de textos institucionales: agente detenido sin informe; no se afirma que compile. Migración, modelo y snapshot sin verificar.
### Pendiente
- Sin empezar: `/servicios`, `/autoridades`, `/ciudad`, `/contacto`, panel de textos, E7 (en espera) y E8.
- Pendiente de Dalvi: escudo y datos de contacto.
- Siguiente paso exacto: sonnet verifica build y migración de E6; luego termina E4; luego páginas E6; luego E8. Frase para retomar: "seguí con el front".

## [Unreleased] — 2026-12-16 — F3-MERGE: Fase 3 integrada a develop y corrección de run-e2e.sh
### Cambiado
- `tests/e2e/run-e2e.sh`: fuerza `MFA_OBLIGATORIO=true` tras cargar el `.env` local (el stack efímero debe exigir MFA) y `--down` ya no falla sin `POSTGRES_PASSWORD`.
### Seguridad
- Dictamen `F3-LOGIN-SEC` APROBADO (`security-qa-reviewer`, sonnet, por lectura de código); cubrió también las correcciones posteriores a `F3-VISOR-SEC`.
### Integración
- Fase 3 integrada a `develop` (merge `--no-ff`) por autorización de Dalvi del 2026-12-16.
### Pendiente (severidad baja)
- (a) `ValidadorSvg` evalúa por separado los nodos de texto de `<style>` y se puede evadir la detección de `url(` y `@import` (mitigado por la CSP sandbox).
- (b) `LectorCsv` no aplica el tope de celda a las comillas escapadas (hasta 20 MB por lectura).
- (c) En `/csv` el cupo de concurrencia puede liberarse antes de que termine el hilo si el cliente cancela.
- Siguiente paso exacto: corregir esas tres con regresión y definir con Dalvi la Fase 4 o el respaldo automático de base y documentos.

## [Unreleased] — 2026-12-16 — F3-CIERRE: cierre de Fase 3 con los 384 archivos publicados en el portal local (pendiente merge a develop)
### Agregado
- Opción `Seguridad:MfaObligatorio` (compose: `MFA_OBLIGATORIO`, por defecto `true`; `.env.example` documentado). Con `false` (solo entorno local) el login termina con usuario y contraseña, el log avisa y la auditoría registra `sin_mfa`. Claim `sesion_sin_mfa` y prueba `MfaOpcionalTests.cs`.
### Cambiado
- Al volver a `MfaObligatorio=true`, las sesiones iniciadas sin MFA dejan de tener acceso administrativo. No se modifican `two_factor_enabled` ni los secretos MFA.
- Excepción a la regla 8 de `CLAUDE.md`, limitada al entorno local y decidida expresamente por Dalvi. **No pasó por revisión de seguridad independiente.**
### Verificado
- Unitarias `181/181`, integración `139/139`, regresión `12/12`, importer `185/185` (`.NET` `517` en total), Vitest `140/140`, Playwright `17/17` en dos corridas.
### Datos
- Carga de los 10 archivos pendientes: `374` a `384` archivos y `132` a `136` publicaciones publicadas en el portal local, sin borradores, duplicados ni huérfanos. SHA-256 verificado por la ruta pública. No se hizo en producción.
### Pendiente
- Riesgo: no hay respaldo automático conjunto de la base y del volumen `portal_archivos`.
- Siguiente paso exacto: merge `--no-ff` a `develop` y `git push origin develop`, solo con autorización expresa de Dalvi.

## [Unreleased] — 2026-12-16 — F3-VISOR: visor de documentos y formatos pptx, mp4 y svg (carga de 10 archivos completada en F3-CIERRE)
### Agregado
- Visor modal responsivo en `web/src/app/shared/visor/` (lectores diferidos PDF, CSV en tabla, imagen y video) y controles de icono en `web/src/app/shared/ui/` (`boton-icono`, `iconos-visor`). Dependencias: `pdfjs-dist` 6.5.438 (Apache-2.0) y `@napi-rs/canvas` transitiva opcional (MIT).
- Endpoints públicos: `GET /api/publico/publicaciones/{pubId}/archivos/{archivoId}/descargar?disposicion=attachment|inline` (Range 206, `X-Frame-Options: DENY`) y `GET .../csv?pagina&tamano` (1 a 200; por defecto 50).
- Validadores de `.pptx` (OOXML, sin macros), `.mp4` (ftyp) y `.svg` (sin contenido activo, máx. 5 MB, profundidad 256, 100.000 elementos).
### Cambiado
- Migración `20261216180000_ArchivosPptxMp4Svg`: solo amplía el CHECK `ck_archivos_tipo_validado`.
- Configuración `VistaCsv` (20 MB, 10.000 caracteres por celda, 500 columnas, concurrencia 4, caché 500) y `RateLimit:Csv` (60 por 60 s).
### Corregido
- Revisión `F3-VISOR-SEC`: costo de CSV grandes (I1) y celdas gigantes (I2), con regresión permanente; escapes CSS en SVG (M1), profundidad (M2) y `X-Frame-Options: DENY` (M4).
### Verificado
- Unitarias `181/181`, integración `135/135`, regresión `12/12`, importer `185/185`, Vitest `140/140`, Playwright `17/17` en dos corridas, `trivy` sin licencias prohibidas. Detalle en `docs/RESULTADOS_QA.md` (`F3-VISOR`).
### Decisiones
- **D11 (2026-12-16):** visor y formatos según decisión de Dalvi (`docs/STATE.md`, "Decisiones de Dalvi — Fase 3").
### Pendiente
- Siguiente paso exacto: ver `docs/STATE.md` ("Cómo retomar").

## [Unreleased] — 2026-12-16 — Cierre de Fase 3 (PAUSADA POR DALVI ANTES DEL MERGE; portal local activo 374/384)
### Agregado
- Ciclo de vida estable del `ILoggerFactory` de Paramore.Brighter (`LoggerFactoryBrighterEstable`, `LoggerEstableBrighter`, `CicloVidaLoggerBrighter`, `ProveedorServiciosBrighter`) en `SeguridadServiceCollectionExtensions.cs` y prueba de regresión permanente `BrighterInstanciasMultiplesRegressionTests.cs`.
- Emisión de auditoría propia `publicaciones.reemplazada` (`AccionesAuditoria.PublicacionReemplazada`) en `TransicionPublicacionHandler` dentro de la misma transacción EF Core (`GuardarConAuditoriasAsync`) al publicar una nueva versión sobre una `VersionPublicada` previa, con pruebas unitarias (`TransicionPublicacionHandlerTests.cs`, `PublicacionRepositorioEspia.cs`) y de integración en `EndpointsFase3Tests.cs`.
- Suite de integración con nóminas reales `NominasRealesZipTests.cs` (montaje `:ro` de `NOMINAS_ZIP_PATH`): **374/374** archivos reales del ZIP autorizado (incluidos `28/28` CSV `*SICCA*.csv` en `windows-1252`, XLS/XLSX Ley 5189, imágenes y los 2 PDF de `41,4 MB` y `175,9 MB`), publicación y descarga pública byte a byte (`SHA-256`).
- Suite E2E Playwright `tests/e2e/fase3-nomina.spec.ts` (7 casos de Fase 3) e higienización de `tests/e2e/run-e2e.sh` / `tests/e2e/fase2-flujo-critico.spec.ts` (credenciales aleatorias efímeras en `/tmp`, limpieza en `--down` y montaje `:ro` del ZIP).
- Manejo de códigos ProblemDetails (`codigoDeError` / `mensajeDeError` para 400/409/413/429), preselección automática `windows-1252` ante `codificacion_no_confirmada`, `recargarConservando` en 409 conservando formulario, mejoras WCAG 2.2 AA (`>= 4.5:1`, `:focus-visible`, labels/`role="alert"`) y responsive `360px` sin desborde en `web/src/**`, con specs Vitest (`mensaje-de-error.spec.ts`, `modulos-page.spec.ts`, `publicacion-form-page.spec.ts`, `interceptors.spec.ts`).
### Cambiado
- **Decisión D10:** límite máximo por defecto de archivo ampliado de `25 MB` a **200 MB** (`209_715_200` bytes) en API (`OpcionesAlmacenamiento`, `Program.cs` con `FormOptions.BufferBody = false` y `MemoryBufferThreshold = 64 * 1024`), `docker-compose.yml`, `.env.example`, `web/nginx.conf` (`client_max_body_size 205m;`, `proxy_read_timeout 300s;`, `proxy_send_timeout 300s;`) y Angular (`archivos-admin.service.ts` `TOPE_BYTES`).
### Corregido
- Causa raíz de los HTTP `500` intermitentes en `EndpointsFase3Tests` (puntero estático `ApplicationLogging.LoggerFactory` de Brighter apuntando a `LoggerFactory` desechado de instancias `PortalFactory.Con(...)`).
### Verificado
- `.NET 10` (Docker `sdk:10.0` + `postgres:17-alpine` + `/nominas.zip:ro`): `UnitTests` `133/133`, `IntegrationTests` `119/119` (incl. `374/374` archivos reales del ZIP), `RegressionTests` `6/6`, `Importer.Tests` `185/185` -> **443/443**.
- `web` (Docker `node:24-alpine`): `ng build` `0` errores; Vitest `17/17` archivos (`84/84` tests).
- Playwright E2E (Docker Compose): `8/8` en corrida limpia (`27.0 s`) y `8/8` idempotente tras `--force-recreate api` (`25.0 s`, persistencia de `portal_archivos`); WCAG 2.2 AA y `360x800` verificados.
- `trivy fs --scanners license .`: `0` hallazgos prohibidos (`MIT`, `Apache-2.0`, `0BSD`).
- Dictamen `security-reviewer` (`F3-SEC`): **APROBADO** (0 bloqueantes; 3 observaciones informativas registradas en `docs/RESULTADOS_QA.md`).
- Conciliación 1 a 1 de `Puerto Adela - archivo publico.zip` contra el stack local (`WEB_PORT=4202`, `API_PORT=5081`, Postgres `5432`): `384` archivos físicos en `archivos/` (`957,527,475` B, `375` SHA-256 únicos), `60` páginas en `paginas.json`, `384` filas en `inventario.json` (`0` con `error`, `4` enlaces externos `fbcdn`, `1` incidencia `404` en `/resumen-anual`); **374/374** archivos admitidos cargados, publicados y verificados `200 OK` byte a byte (`11` módulos, `132` publicaciones `published`, `374` `publicaciones_archivos`, `254` `publicaciones_modulos` tras completar `2` referencias temáticas cruzadas, `0` faltantes en formatos admitidos); **10/384** rechazados por `POST /api/admin/archivos` (`400 archivo_invalido`: `1` `.pptx`, `8` `.mp4`, `1` `.svg`; `140,865,042` B).
- Agregado `/Puerto Adela - archivo publico/` en `.gitignore` para ignorar la copia local descomprimida.
### Decisiones
- **D10 (2026-12-16):** tope por defecto de archivo en `200 MB` (`209_715_200` bytes) en API, Nginx, Compose y Angular para admitir los `374/374` archivos reales del archivo histórico autorizado.
- **Estado general:** `FASE 3 COMPLETADA Y APROBADA (F3-SEC: APROBADO) EN feat/fase-3-nomina — PAUSADA POR DALVI ANTES DEL MERGE; PORTAL LOCAL ACTIVO CON 374/384 ARCHIVOS REALES`.
### Pendiente
- Siguiente paso exacto al retomar: (1) definir con Dalvi qué hacer con los `10` archivos restantes del ZIP (`1` `.pptx` rendición 2022, `8` `.mp4` municipales, `1` `.svg` spinner: habilitar `.pptx`/`.mp4` para `383/384`, habilitar los tres para `384/384`, o mantener `374/384`); (2) tras esa definición, ejecutar `git merge --no-ff feat/fase-3-nomina` en `develop` + `git push origin develop` con autorización de Dalvi.

## [Unreleased] — 2026-12-16 — Fase 3: vertical de nómina (EN CURSO, PAUSADA; no terminada)
### Agregado
- Código de Fase 3 en `feat/fase-3-nomina`: permisos (`9020cb1`), contratos (`cd2556d`), dominio (`676cc85`), persistencia y migración `20261216025831_Fase3Nomina` (`cab0239`), validación de archivos y handlers Brighter (`785bbf0`), endpoints admin y públicos, almacén privado de archivos, nginx y compose (`5a8e2c4`).
- Pantallas públicas y admin en `web/src` (`e5d37a0`, `bc143f6`, `9cd6d59`).
- Variables nuevas: `ARCHIVO_TAMANO_MAXIMO_BYTES`, `LIMITE_PUBLICO_PETICIONES` (120), `LIMITE_PUBLICO_VENTANA_SEGUNDOS` (60).
- Pruebas de endpoints en WIP (`e691755`).
### Corregido
- Siembra de módulos concurrente bajo advisory lock, con prueba de regresión (`37138ab`).
### Verificado
- Corrida Docker con PostgreSQL 17: unitarias `130/130`, regresión `5/5`, integración `113/115` (2 fallan en `EndpointsFase3Tests`); Angular build sin errores y `73/73`. Detalle en `docs/RESULTADOS_QA.md` (F3-PAUSA).
### Decisiones
- Sin cambios en D1-D9 (`docs/PLAN_FASE_3.md` §11; resumen en `docs/STATE.md`).
### Pendiente
- Arreglar las 2 pruebas fallando (causa sin confirmar).
- Auditar `publicacion_reemplazada` como evento propio.
- No ejecutado: E2E, accesibilidad, `trivy`, compose completo, nóminas reales del zip, dictamen de seguridad. Sin dictamen APROBADO.
- Siguiente paso exacto: `backend-implementer` (sonnet) corre `EndpointsFase3Tests` completa y corrige las 2 fallas (ver `docs/STATE.md`, "Cómo retomar").

## [Unreleased] — 2026-12-15 — Fase 3: plan de nómina (aprobado con cambios)
### Agregado
- `docs/PLAN_FASE_3.md`: plan del vertical de una nómina (modelo de datos, máquina de estados, contrato HTTP, pantallas, plan de pruebas, tareas por rol y orden, supuestos provisorios, fallos L01-L32 y R-C1 a R-C22). Estado APROBADO por Dalvi con cambios, sin código.
- `docs/BACKLOG.md`: W1-05 sumado a la tabla de Fase 3; estados de la Ola 1 actualizados solo donde `docs/RESULTADOS_QA.md` (F2-CLOSE) da respaldo.
### Decisiones
- Dalvi aprobó el plan con cambios (2026-12-15): D1-D9 decididas (publicación tal cual con datos personales declarados por Dalvi, sin regla de dos personas, un solo retiro, pruebas con zip local en solo lectura); detalle en `docs/PLAN_FASE_3.md` §11.
### Corregido
- `docs/STATE.md`: estado de Fase 2 actualizado (cerrada e integrada en `develop`), la pausa anterior queda superada, y pendientes provisorios registrados (L29).
### Pendiente
- Marcar Brighter como PROVISORIO en `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` y `docs/PLAN_FASE_2.md` (L31): no ejecutado.
- Siguiente paso exacto: `backend-implementer` arranca el núcleo backend de Fase 3 (tarea 3a de `docs/PLAN_FASE_3.md` §7).

## [0.2.0] — 2026-12-16 — Cierre de Fase 2 (Base técnica)
### Agregado
- Pruebas de integración adicionales (expiración deslizante de sesión 30 min con `TimeProvider` y filtro `desde`/`hasta` en auditoría): `60/60` en verde contra PostgreSQL 17 real.
- Suite permanente de regresión `tests/regression/TransparenciaPuertoAdela.RegressionTests/` (`4/4` en verde).
- Suite E2E Playwright `tests/e2e/` (`docker-compose.e2e.yml`, `run-e2e.sh`, `fase2-flujo-critico.spec.ts`): `2/2` corridas idempotentes en Chromium contra stack completo (`postgres` + `api` + `web`).
### Corregido
- `TimeProvider` cableado en `portal.sid` (`CookieAuthenticationOptions`) y `SecurityStampValidatorOptions` en `SeguridadServiceCollectionExtensions.cs`.
- Soporte de `ForwardedHeaders.XForwardedProto` y `CookieSecurePolicy` por entorno (`Always` en `Production`, `SameAsRequest` en `Development`) en `Program.cs` y `CsrfCookie.cs`.
- Clarificación documental de las 3 cookies (`portal.sid`, `portal.af`, `XSRF-TOKEN`) y nota TLS/Docker local en `docs/API_FASE2.md`.
### Verificado
- `.NET 10`: `UnitTests` `17/17`, `IntegrationTests` `60/60`, `RegressionTests` `4/4`, `Importer.Tests` `185/185`.
- `web` (Angular 22): `ng build` `0` errores, Vitest `21/21` (`4/4` archivos).
- `trivy fs --scanners license .`: `0` hallazgos prohibidos.
- Dictamen `security-qa-reviewer` (`F2-SEC`): **APROBADO**.
- Integrado en `develop` mediante merge `--no-ff` desde `feat/fase-2-base`.
- Siguiente paso exacto: crear rama `feat/fase-3-nomina` desde `develop` e iniciar **Ola 2 — Fase 3: Vertical completo de una nómina** (`PLAN_MAESTRO.md` §4).

## [Unreleased] — 2026-12-14 — Fase 2 base técnica (parcial)
### Agregado
- Solución `TransparenciaPuertoAdela.slnx` con Contracts, Domain, Persistence, Security, Api, UnitTests e IntegrationTests (Worker solo `.gitkeep`).
- Backend (F2-BE): EF Core 10.0.16 + Npgsql 10.0.4; migración `20261214185415_Inicial` (Identity snake_case, `auditoria_eventos`, `claves_proteccion_datos`, trigger de inmutabilidad); `AplicarMigracionesAsync` con `pg_advisory_lock`.
- Seguridad: Identity; permisos como claims (`modules.read/write`, `publications.read/write/approve`, `imports.read/write/approve`, `audit.view`, `users.manage`; mapa en `Security/Autorizacion/MapaPermisos.cs`, PROVISIONAL); cookie de sesión HttpOnly/Secure/SameSite=Strict 30 min; `XSRF-TOKEN`/`X-XSRF-TOKEN`; lockout 5 intentos/15 min; rate limit de login (429); contraseña mínima 12; MFA TOTP obligatorio para administradores; seed desde `ADMIN_EMAIL`/`ADMIN_PASSWORD`; claves de Data Protection en BD.
- Comandos de Security (login, logout, configurar/activar MFA, crear usuario) con Brighter 10.8.2 (MIT); lecturas sin Brighter.
- Contrato HTTP en `docs/API_FASE2.md`. Alta de usuario `POST /api/admin/usuarios`: `{email, nombre, password, roles[]}` (password inicial provisional).
- Docker: `src/TransparenciaPuertoAdela.Api/Dockerfile` (aspnet:10.0-alpine, no root, healthcheck); `docker-compose.yml` con `api` 5080→8080 y `web` 4200→8080 publicados en 127.0.0.1; puertos opcionales `API_PORT`/`WEB_PORT`; `POSTGRES_PASSWORD` a `.env` (ignorado por git) + `.env.example`.
- Frontend (F2-FE): Angular 22.3.3, Node 24 (node:24-alpine), TypeScript 6.0.3, zoneless, Vitest 5.1.2; es-PY, fechas America/Asuncion. Login, paso MFA, configuración MFA, `/admin` con guards por permiso, `/admin/usuarios`, `/admin/auditoria`, inicio "Portal en construcción", paleta neutral provisional sin logo.
- Frontend: cookies + XSRF nativo, sin tokens en storage; `returnUrl` restringido a `/admin`. `web/Dockerfile` nginx-unprivileged 1.28 en 8080 con proxy `/api` → `api:8080`, CSP y cabeceras de seguridad.
### Verificado
- Tests (contenedor sdk:10.0, PostgreSQL real): unitarios 17/17; integración 57/57; `tools/importer` 185/185.
- Frontend: 21 tests y build de producción OK en contenedor.
- `docker compose up` real: api, web y postgres healthy; migración aplicada; superadmin sembrado; `/api/health` OK; web 200 con proxy `/api`.
### Decisiones
- Brighter 10.8.2 (MIT) usado como command processor en proceso para comandos de Security. Contradice `docs/PLAN_FASE_2.md` §3 (sin Brighter): PENDIENTE confirmación del dueño.
- Cerrada en punto estable por pedido del dueño; luego PAUSA hasta su orden.
- Seguridad (propuesta del jefe, modificable por el dueño): MFA TOTP obligatorio para superadministrador y administrador institucional; cookie HttpOnly/Secure/SameSite=Strict con sesión deslizante 30 min; CSRF con `XSRF-TOKEN`/`X-XSRF-TOKEN`; lockout 5 intentos/15 min; rate limit en login; contraseña mínima 12; seed del primer superadmin desde `ADMIN_EMAIL`/`ADMIN_PASSWORD`; `POSTGRES_PASSWORD` fuera de `docker-compose.yml`.
### Pendiente
- F2-QA (`qa-implementer`): PENDIENTE. E2E front+API en navegador nunca probado de punta a punta (login, MFA, alta de usuario, auditoría); tests de expiración de sesión de 30 min y de filtro desde/hasta de auditoría; regresión.
- F2-RUN (`test-runner`): PENDIENTE. `trivy` licencias, incluidas transitivas de Brighter y NuGet de tests.
- F2-SEC (`security-qa-reviewer`, opus): PENDIENTE. Revisión final de Orden 001 (importer + hook) y de fase 2; sin dictamen.
- Decisiones del dueño pendientes: validar mapa rol→permisos; marca y paleta; `docs/DESIGN_SYSTEM.md`; matriz legal; User-Agent del importador; cuándo actualizar `develop`.
- Discrepancia a resolver en F2-QA: nombre de la cookie de sesión (`portal.sid` en `SeguridadServiceCollectionExtensions.cs` vs `portal.af` en `Api/Program.cs` y `docs/API_FASE2.md`).
- Siguiente paso exacto: esperar orden del dueño → F2-QA (E2E + huecos de test) → F2-RUN (trivy) → F2-SEC → merge a develop.
### Riesgos
- Tests de integración intermitentes en paralelo (posible estado estático de Brighter, no verificado; mitigado con `DisableTestParallelization`).
- Sin recuperación de MFA (códigos de respaldo ni reinicio); sin protección de replay TOTP; clave del autenticador sin cifrar.
- `ForwardedHeaders` confía en redes privadas: no publicar el puerto de la API en producción.
- Mensajes de Identity en inglés; sin endpoints para desactivar/editar usuarios.
- Migración inicial con SQL de trigger agregado a mano.
- Contraste y accesibilidad no medidos con herramienta; CSP con `style-src 'unsafe-inline'` (necesario por Angular).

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
