# Plan Fase 3 — Vertical completo de una nómina (`TransparenciaPuertoAdela`)

- **Estado:** APROBADO por Dalvi con cambios (2026-12-15). Decisiones D1-D9 y criterios en §11. Lo que quedó abierto usa un valor por defecto marcado `PROVISORIO — revisar` y no frena la implementación.
- **Revisión:** plan redactado y revisado (revisor sonnet). Cierre de revisión aplicado: correcciones C2, C3, C7, C8, C9, C13, C14, C15, C16, C17, C18, C20 y C22 incorporadas en el texto; C1, C4, C5 y C6 pasan a D9 y D4; C10, C11 y C12 a D3, D2 y D1. Detalle en §10 (filas R-C1 a R-C22).
- **Rama:** `feat/fase-3-nomina` (desde `develop` `4e5ad8a`)
- **Fuente maestra:** `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` (PMP)
- **Objetivo:** vertical completo de una nómina: admin -> aprobación -> publicación -> búsqueda/descarga.
- **Alcance:** módulos jerárquicos, almacenamiento seguro de archivos, publicaciones con flujo editorial y versiones, endpoints Admin y Públicos, y vistas Angular públicas y administrativas.
- **Fuera de alcance:** importar el zip histórico como carga masiva, despliegue, y cambios de dominios, DNS u hosting. Las nóminas se publican por el flujo de §1.1 con los datos tal como vienen (D1).

**Convenciones:** `(Lnn)` = fallo de §10 (L01-L32). `(Cn)` = observación de la revisión (R-Cn en §10). `resuelto por decisión Dalvi (Dn)` = decidido el 2026-12-15 (§11). `PROVISORIO — revisar` = valor por defecto de §9 o pregunta `Pn` abierta. `sin verificar` = dato no confirmado en una fuente.

---

## 1. Modelo de datos PostgreSQL (EF Core `snake_case`)

- `modulos`: catálogo jerárquico. Campos: `id`, `parent_id` (nullable), `slug` (único), `nombre`, `descripcion`, `orden`, `visible` (oculta sin archivar, L21), `activo`, `token_concurrencia` (C14). La baja lógica registra actor, instante UTC y motivo. Ocultar un módulo no rompe fichas ni rutas (L21).
- `archivos`: metadatos de archivos. Campos: `id`, `sha256` (`char(64)`, no único: una fila por carga; si el hash ya existe, la fila reutiliza `storage_key`, ajuste del jefe), `storage_key` (nombre aleatorio en disco, L20; reemplaza `ruta_relativa`), `nombre_original` (saneado al servir, L11), `mime_type` (detectado), `tipo_validado` (`pdf` | `csv` | `xls` | `xlsx` | `png` | `jpeg`), `tamano_bytes`, `codificacion` (solo CSV: `utf-8` | `utf-8-bom` | `windows-1252`, L11), `scan_status` (`no_escaneado` | `limpio` | `infectado`, L12; D7: `scan_status` ahora, escáner antes de producción), `creado_en_utc`, `creado_por`.
- `publicaciones`: ficha única estable (`id`, `slug_id`) con la **versión de trabajo** editable. Campos: `titulo`, `resumen` (L19), `referencia` (L19), `procedencia` (L19; ver P10), `tipo_documento`, `dependencia`, `estado` (estado de la versión de trabajo, §1.1), `version_actual` (int), `version_publicada` (int, nullable; NULL si nunca se publicó; es independiente de `estado`, L03, C3), `fecha_documento`, `tipo_periodo`, `anio_periodo`, `numero_periodo` (§1.2), `creado_por`, `editado_por`, `enviado_por`, `aprobado_por`, `publicado_por`, `publicado_en_utc`, `token_concurrencia` (base de `versionEsperada`, L06; PROVISORIO — revisar, §9), `activo`. La baja lógica registra actor, instante UTC y motivo (opcional, D5).
- `publicaciones_modulos`: N:M entre la ficha y los módulos de la versión de trabajo.
- `publicaciones_archivos`: N:M entre la ficha y los archivos de la versión de trabajo, con `orden`, `etiqueta` y `nombre_en_publicacion` (nombre original en la relación, L20).
- `publicaciones_revisiones`: historial **append-only** por evento (L04, L05). Campos: `id`, `publicacion_id`, `version`, `evento` (`creada`, `editada`, `nueva_version`, `enviada`, `aprobada`, `rechazada`, `publicada`, `reemplazada`, `archivada`), `estado_anterior`, `estado_nuevo`, `actor`, `instante_utc`, `motivo` (opcional) y `snapshot`. El `snapshot` copia los metadatos, los módulos y los archivos (con `archivo_id`, `orden`, `etiqueta`, `nombre_en_publicacion`) de esa versión. Forma del snapshot (columnas o `jsonb`): PROVISORIO — revisar (§9). Garantía técnica en §6 (L05).
- **Regla de lectura pública (L04):** lo público lee solo el `snapshot` de la revisión con `evento = publicada` y `version = version_publicada`. Los cambios de la versión de trabajo no llegan al público hasta publicar la nueva versión.

### 1.1 Máquina de estados

Estados de la versión de trabajo (`publicaciones.estado`): `draft`, `in_review`, `approved`, `rejected`, `published`, `archived`.
`reemplazada` no es un estado de la ficha: es el evento que queda en el historial de la versión anterior cuando se publica una nueva (L03). `version_publicada` no cambia con `estado` salvo en `publicar` y `archivar` (C3).

| Desde -> hacia | Acción (endpoint de §2.1) | Permiso | Reglas |
|---|---|---|---|
| (nueva) -> `draft` | `POST /api/admin/publicaciones` | `publications.write` | Guarda versión 1. |
| `draft` -> `draft` | `PUT /api/admin/publicaciones/{id}` | `publications.write` | No incrementa `version_actual`. Exige `versionEsperada` (L06). |
| `rejected` -> `draft` | `PUT` (al editar) | `publications.write` | Incrementa `version_actual`; evento `nueva_version`. Regla base del borrador. |
| `published` -> `draft` | `POST /{id}/nueva-version` | `publications.write` | Solo desde `published`. Incrementa `version_actual`; la versión publicada sigue visible hasta publicar la nueva (L03). Con trabajo abierto (`draft`, `in_review`, `approved`, `rejected`) responde 409 (C3). |
| `draft` -> `in_review` | `POST /{id}/enviar-revision` | `publications.write` | Exige `versionEsperada` (L06). Registra `enviado_por` y snapshot. |
| `in_review` -> `approved` | `POST /{id}/aprobar` | `publications.approve` | Sin regla de dos personas (D2): quien creó, editó o envió la versión también puede aprobarla. |
| `in_review` / `approved` -> `rejected` | `POST /{id}/rechazar` | `publications.approve` | `motivo` opcional (ajuste del jefe, igual que las demás transiciones). |
| `approved` -> `draft` | — | — | **No existe.** Una versión aprobada sale solo por `rechazar` (-> `rejected`) o por `publicar` (C2). Prueba unitaria: `approved -> draft` = 409. |
| `approved` -> `published` | `POST /{id}/publicar` | `publications.publish` (D3) | Sin regla de dos personas (D2). `motivo` opcional (D5). Fija el snapshot de la versión: ahí, y solo ahí, un archivo queda público (sin cambios en `archivos`). Fija `version_publicada = version_actual` y marca la anterior como evento `reemplazada`. La transición y el cambio de `version_publicada` van en una sola transacción con comparación de token (C15). Sin validación de columnas (D1). |
| `draft` / `in_review` / `approved` / `rejected` / `published` -> `archived` | `POST /{id}/archivar` | `publications.retire` (D9: único retiro) | `motivo` opcional (D5). `activo = false`; congela la versión de trabajo y la registra en el historial (D9b, PROVISORIO — revisar). Terminal: no hay desarchivado (D9a). Ficha publicada: aviso `retirada` sin descarga y sin mostrar motivo (D5). Ficha que nunca se publicó: 404 en la API pública. No hay retiro de emergencia aparte (D9c). |

- Edición (`PUT`) solo en `draft` y `rejected`. Cualquier otra transición inválida responde 409 y no cambia el estado (L28).
- Toda transición escribe una fila en `publicaciones_revisiones` en la misma transacción que el cambio y su auditoría (L18).

### 1.2 Fechas y períodos (`NULL` si no constan)
- `fecha_documento` (`DateOnly?`) y `publicado_en_utc` (`DateTimeOffset?`).
- `tipo_periodo`: `"mensual" | "trimestral" | "cuatrimestral" | "semestral" | "anual" | "eventual"`.
- `anio_periodo` (`int?`) y `numero_periodo` (`int?`).
- CHECK por tipo (L23): mensual 1-12; trimestral 1-4; cuatrimestral 1-3; semestral 1-2. Rangos derivados de la cantidad de períodos de cada tipo, no de una fuente legal: PROVISORIO — revisar (§9). Para `anual` y `eventual` no hay CHECK (PROVISORIO — revisar, P3: `numero_periodo` puede ser NULL).
- `anio_periodo` y `numero_periodo` pueden ser NULL con aviso visible en la UI. No se infiere el año a partir de `fecha_documento` (L23).

### 1.3 Archivos y CSV
- **Ubicación:** fuera del webroot, en `Almacenamiento:RutaRaiz` (default `/var/lib/portal/archivos`), en un volumen privado con dueño correcto para el proceso de la API (L14).
- **Nombre:** `storage_key` aleatoria. El nombre original se guarda en `archivos.nombre_original` y en `publicaciones_archivos.nombre_en_publicacion` (L20). `Content-Disposition` se sanea al servir (L11).
- **Deduplicación (ajuste del jefe):** cada carga crea una fila en `archivos` con su dueño y nombre original. Si el `sha256` ya existe, la fila nueva reutiliza la misma `storage_key` y no se duplica el archivo físico. `POST /archivos` siempre responde 201.
- **Visibilidad (ajuste del jefe, D1):** `archivos` no tiene columna `visibilidad`. Un archivo es público SOLO si figura en el snapshot de la versión publicada de una publicación activa. Nada cambia en `archivos` al publicar. P1 cerrada por D1.
- **Tope:** 25 MB, el mismo valor en la API y en nginx. `client_max_body_size` se define solo en la ruta de carga (L15).
- **Magic bytes:** PDF, PNG y JPEG por firma. XLS (OLE2) y XLSX (ZIP) por estructura interna, porque la firma OLE2 también coincide con otros formatos (L12). XLSX: límite de descompresión contra ZIP bomb y rechazo de macros; hojas ocultas: sin definir (P11).
- **CSV (sin firma binaria, L09):** validación aparte: texto UTF-8 estricto (con o sin BOM); sin NUL; separador explícito (`;` o `,`); encabezado presente; número de columnas consistente en todas las filas.
- **Codificación:** Windows-1252 solo con confirmación explícita del admin y vista previa (L11). La codificación real del contenido sin verificar.
- **Fórmulas (L10):** resuelto por decisión Dalvi (D1). El CSV no se altera en ningún caso (original ni descarga). La vista previa solo advierte de las celdas que empiezan con `=`, `+`, `-`, `@`, TAB o CR; no las neutraliza.
- **Datos personales (L07, C9, D1):** eliminado el control de columnas sensibles. No hay lista, detección ni bloqueo. Las nóminas se publican tal como vienen, incluidos cédula y correo; permiso declarado por Dalvi (2026-12-15), sin citar leyes ni documentos. No existe versión pública derivada: se descarga el original byte a byte. P4 cerrada.
- **Vista previa (C8):** solo para admin con `publications.read` sobre la ficha asociada (D4). Muestra encabezado, primeras filas, codificación y la advertencia de fórmulas (D1). No marca columnas. El contenido y los nombres de columna no se guardan en logs ni en auditoría.
- **Escaneo (L12):** resuelto por decisión Dalvi (D7): `scan_status` desde la primera versión; escáner antes de producción. Herramienta y licencia sin verificar: P9 PROVISORIO — revisar.
- **Adjuntos (L08):** solo archivos propios. Un archivo ajeno se rechaza sin revelar su existencia (código HTTP: PROVISORIO — revisar, §9). Adjuntar no cambia `archivos`; la visibilidad pública depende solo del snapshot publicado. No hay `archivo_origen_id` (D1).

---

## 2. Contrato HTTP

### 2.1 Endpoints Admin (`/api/admin/...`, CSRF `X-XSRF-TOKEN` obligatorio en mutaciones, MFA de admin)

Campos comunes de transiciones: `{ versionEsperada: int, motivo?: string }`. Si `versionEsperada` no coincide con la versión actual, responde 409 (L06, C14). La columna "Prueba RBAC" indica las pruebas de §6 que cubren cada endpoint (C20): `401` anónimo, `403` sin permiso o sin MFA, `400 CSRF` mutación sin `X-XSRF-TOKEN`. Permisos (D2, D3): `publications.write` otorga también `publications.approve`, `publications.publish` y `publications.retire`; son constantes separadas en un único mapa. Responsable de área: lectura, vista previa y descarga solo de sus fichas y archivos (D4).

| Método | Ruta | Permiso | Respuesta | Prueba RBAC |
|---|---|---|---|---|
| `GET` | `/api/admin/modulos?incluirInactivos=false` | `modules.read` | `IReadOnlyList<ModuloDto>` (incluye `visible` y `token_concurrencia`) | 401, 403 |
| `POST` | `/api/admin/modulos` | `modules.write` | `201 ModuloDto` | 401, 403, 400 CSRF |
| `PUT` | `/api/admin/modulos/{id:guid}` | `modules.write` | `200 ModuloDto` (`versionEsperada`, C14). Valida sin ciclos en `parentId` (409) | 401, 403, 400 CSRF, 409 token viejo |
| `POST` | `/api/admin/modulos/{id:guid}/archivar` | `modules.write` | `200 ModuloDto` (`{versionEsperada, motivo}`, C14). Efecto sobre fichas asociadas: P2 | 401, 403, 400 CSRF, 409 token viejo |
| `POST` | `/api/admin/archivos` | `publications.write` | `201 ArchivoDto` siempre; si el `sha256` existe, reutiliza `storage_key` (`multipart/form-data`, campo `archivo`; campo opcional `codificacion`, y `confirmarCodificacion=true` para Windows-1252, L11). Crea una fila propia, sin visibilidad (ver §1.3) | 401, 403, 400 CSRF |
| `GET` | `/api/admin/archivos/{id:guid}/vista-previa` | `publications.read` | `VistaPreviaCsvDto`: encabezado, primeras filas, codificación y advertencia de fórmulas (L10, D1). Sin marca de columnas. Solo admin (D4) | 401, 403 |
| `GET` | `/api/admin/publicaciones?pagina=1&tamano=20&estado=&moduloId=&anioPeriodo=&q=` | `publications.read` | `PagedResult<PublicacionResumenDto>` | 401, 403 |
| `GET` | `/api/admin/publicaciones/{id:guid}` | `publications.read` | `200 PublicacionDetalleDto` (versión de trabajo, `version_publicada`, historial de revisiones con motivos, C19) | 401, 403 |
| `POST` | `/api/admin/publicaciones` | `publications.write` | `201 PublicacionDetalleDto` (`GuardarPublicacionRequest`) | 401, 403, 400 CSRF |
| `PUT` | `/api/admin/publicaciones/{id:guid}` | `publications.write` | `200 PublicacionDetalleDto` (`GuardarPublicacionRequest` + `versionEsperada`). Solo en `draft` y `rejected`; si no, 409 (L06, L28) | 401, 403, 400 CSRF, 409 |
| `POST` | `/api/admin/publicaciones/{id:guid}/nueva-version` | `publications.write` | `200 PublicacionDetalleDto` (`{versionEsperada}`). Solo desde `published`; con trabajo abierto, 409 (L03, C3) | 401, 403, 400 CSRF, 409 |
| `POST` | `/api/admin/publicaciones/{id:guid}/enviar-revision` | `publications.write` | `200 PublicacionDetalleDto` (`{versionEsperada}`) | 401, 403, 400 CSRF |
| `POST` | `/api/admin/publicaciones/{id:guid}/aprobar` | `publications.approve` | `200 PublicacionDetalleDto`. Sin regla de dos personas (D2): el mismo usuario puede aprobar lo que creó o envió | 401, 403, 400 CSRF, 409 token viejo |
| `POST` | `/api/admin/publicaciones/{id:guid}/rechazar` | `publications.approve` | `200 PublicacionDetalleDto` (`{versionEsperada, motivo?}`; motivo opcional, igual que las demás transiciones) | 401, 403, 400 CSRF |
| `POST` | `/api/admin/publicaciones/{id:guid}/publicar` | `publications.publish` (D3) | `200 PublicacionDetalleDto` (`{versionEsperada, motivo?}`; motivo opcional, D5). Sin regla de dos personas (D2). Fija el snapshot de la versión (único punto donde un archivo queda público) y `version_publicada` en una transacción con comparación de token. Dos publicar simultáneos: uno 409 (C15) | 401, 403, 400 CSRF, 409 |
| `POST` | `/api/admin/publicaciones/{id:guid}/archivar` | `publications.retire` (D9: único retiro) | `200 PublicacionDetalleDto` (`{versionEsperada, motivo?}`; motivo opcional, D5/D9). Ficha publicada: pasa a `retirada` (aviso sin descarga). Terminal | 401, 403, 400 CSRF |
| `GET` | `/api/admin/publicaciones/{id:guid}/archivos/{archivoId:guid}/descargar` | `publications.read` | Archivo. Solo si el archivo está en la versión de trabajo o en el snapshot publicado de esa misma ficha, y el actor puede verlo (L08, C7). Otro caso: 404. Evento `archivo_descarga_admin` sin contenido (C16) | 401, 403, 404 archivo ajeno |

`GuardarPublicacionRequest` incluye los metadatos de §1, `modulosIds` y `archivos: [{archivoId, orden, etiqueta}]`, además de `versionEsperada`.

### 2.2 Endpoints Públicos Anónimos (`/api/publico/...`, solo fichas `published`, `activo == true` y `version_publicada` vigente)

| Método | Ruta | Respuesta |
|---|---|---|
| `GET` | `/api/publico/modulos` | `IReadOnlyList<ModuloPublicoDto>` (solo `activo` y `visible`; L21) |
| `GET` | `/api/publico/modulos/{slug}` | `200 ModuloPublicoDto` \| `404` |
| `GET` | `/api/publico/publicaciones?pagina=1&tamano=20&moduloSlug=&tipoDocumento=&anioPeriodo=&numeroPeriodo=&dependencia=&q=` | `PagedResult<PublicacionPublicaResumenDto>`. Búsqueda sin acentos sobre título y resumen (L25). Límite de peticiones: PROVISORIO — revisar (P5, L26) |
| `GET` | `/api/publico/publicaciones/{idOrSlugId}` | `200 PublicacionPublicaDetalleDto` (desde el snapshot de `version_publicada`) \| `404` si nunca se publicó y está archivada: 404; si estuvo publicada y está archivada: `200` con `estado = retirada` (aviso sin descarga y sin motivo, D5). Sin `actorEmail` ni nombres de actores. Historial: PROVISORIO — revisar (P6: número de versión y `publicado_en_utc`, sin actores) |
| `GET` | `/api/publico/publicaciones/{id:guid}/archivos/{archivoId:guid}/descargar` | Archivo \| `404`. Solo si el archivo está en el snapshot publicado de esa misma ficha y la ficha está activa y publicada (C7). Límite de peticiones: PROVISORIO — revisar (P5, L26) |

Resuelto por decisión Dalvi (D6, L27): se mantiene el prefijo `/api` y los verbos del borrador (`PUT`), como en Fase 2. PMP:117 y BACKLOG:79-80 usan `/api/v1/public` y `PATCH`; la actualización de BACKLOG queda para una tarea aparte.

### 2.3 Errores, CSRF y permisos
- `401`: anónimo. `403`: sin permiso o admin sin MFA.
- `400`: validación (período, CSV, tipo de archivo), y mutaciones o carga **sin** `X-XSRF-TOKEN` (L16; el CSRF sigue activo en el endpoint de carga).
- `404`: archivo que no pertenece a la ficha o no está en el snapshot (C7); ficha no publicada; ficha archivada que nunca se publicó (C18); archivo de ficha retirada (D5).
- `409`: reglas de negocio y concurrencia: transición inválida (incluida `approved -> draft`, C2), `nueva-version` con trabajo abierto (C3), `versionEsperada` distinta en publicaciones o módulos (L06, C14), edición fuera de `draft`/`rejected`, ciclo en `parentId`. No hay 409 por aprobar o publicar lo propio (D2).
- `413`: archivo mayor de 25 MB (PROVISORIO — revisar, §9). `429`: límite de peticiones público (L26; valores en P5).
- Frontend: un `403` no saca al usuario del formulario; un `409` muestra el mensaje de regla de negocio (L28).

---

## 3. Rutas Angular (`web/`)
- **Públicas:** `/`, `/nominas`, `/transparencia/:slug`, `/publicaciones/:slugId`. Ficha retirada (D5): `/publicaciones/:slugId` muestra el aviso "retirada", sin descarga y sin motivo (L22). El texto del aviso: P7 PROVISORIO — revisar.
- **Administrativas:** `/admin/modulos`, `/admin/publicaciones`, `/admin/publicaciones/nueva`, `/admin/publicaciones/:id`. La vista previa CSV, el historial con motivos (C19) y la acción "Nueva versión" viven en `/admin/publicaciones/:id`. La acción "Retirar" (archivar) aparece a quien tenga `publications.retire` (D9); no pide motivo.
- **Permisos en front:** `web/src/app/core/auth/permisos.ts` refleja el mapa único: `publications.write` otorga `publications.approve`, `publications.publish` y `publications.retire` (D2, D3, D9) (L28).
- **Errores:** `web/src/app/core/http/error.interceptor.ts` deja de expulsar del formulario ante `403` y muestra `409` como mensaje (L28).

---

## 4. Auditoría (L18)
- Acciones nuevas en `src/TransparenciaPuertoAdela.Domain/Auditoria/AccionesAuditoria.cs` (nombres definitivos en la implementación): `modulo_creado`, `modulo_editado`, `modulo_archivado`, `archivo_subido`, `archivo_descarga_admin` (C16), `publicacion_creada`, `publicacion_editada`, `publicacion_nueva_version`, `publicacion_enviada`, `publicacion_aprobada`, `publicacion_rechazada`, `publicacion_publicada`, `publicacion_reemplazada`, `publicacion_archivada`, `publicacion_archivada` es el único retiro (D9). No hay evento de retiro de emergencia ni de excepción (D2, D9).
- El cambio y su auditoría van en **la misma transacción**: si uno falla, se revierten los dos.
- `detalle` sin contenido de archivos, Base64, tokens ni secretos (AGENTS.md §5; C8). Cédulas y correos de la nómina no se copian a la auditoría (PROVISORIO — revisar; D1 los publica, no los audita). El motivo, si se escribe, va en `publicaciones_revisiones`.
- Solo inserción para la aplicación; lectura restringida al auditor.

---

## 5. Seguridad, infraestructura y configuración
- **Volumen (L14):** `Almacenamiento:RutaRaiz` en un volumen privado con dueño correcto para el usuario de la API (la API no corre como root). Se incluye en el backup. Sin verificar la configuración actual de `docker-compose.yml` y `Api/Dockerfile`.
- **nginx (L15):** `client_max_body_size` solo en la ruta de carga, con el mismo tope que la API.
- **Antiforgery (L16):** la carga multipart no debe fallar por la validación automática del endpoint. Se desactiva solo esa validación automática y se conserva `CsrfEndpointFilter`. Se prueba sin token (400). Fallo en ejecución sin verificar.
- **Brighter (L17):** definir el ensamblado de handlers de publicaciones y registrarlo; hoy solo se registra desde Security (`SeguridadServiceCollectionExtensions.cs`).
- **Límites públicos (L26):** búsqueda y descarga con política propia de límite de peticiones. Valores: P5.
- **Credenciales E2E (L32):** `tests/e2e/run-e2e.sh` (líneas 14-16) tiene contraseñas por defecto en git. Se generan por corrida; se confirma que no se usen en otro entorno. Regla 8 de CLAUDE.md.
- **Archivos privados:** no servidos como estáticos; solo por endpoint con permiso y pertenencia a la ficha (C7).
- **Datos personales (D1):** las nóminas se publican con los datos tal como vienen, incluidos cédula y correo. Permiso declarado por Dalvi (2026-12-15); no se citan leyes ni documentos. Revisión legal fuera de esta fase (ver `docs/MATRIZ_CUMPLIMIENTO.md`).
- **SSRF:** el alcance de Fase 3 no incluye descargas por URL (verificar en la revisión de seguridad).

---

## 6. Plan de pruebas (datos ficticios)

- **Datos de prueba (D8):** unitarias con fixtures sintéticas pequeñas. Integración y E2E con nóminas reales leídas del zip desde una ruta local configurable (`NOMINAS_ZIP_PATH`, nombre PROVISORIO — revisar), en solo lectura; si la ruta no existe, esas pruebas se omiten e informan que se omitieron. Nunca se commitean archivos reales, copias, capturas ni logs con sus datos. Ninguna prueba de este plan fue ejecutada al redactarlo.

- **Unitarias:** transiciones válidas e inválidas, incluidas `approved -> draft` = 409 (C2) y `published -> draft` solo por `nueva-version` (L03); `nueva-version` con trabajo abierto = 409 (C3); `archived` terminal (D9a); período y NULL, incluidos los CHECK de §1.2 (L23); `anual` y `eventual` según P3 (C18); ciclos en `parentId` y slugs; el mismo usuario crea, envía, aprueba y publica sin error (D2; reemplaza la regla de dos personas); `publicar`, `corregir` y `archivar` sin motivo son válidos (D5, D9); `versionEsperada` (L06, C14).
- **Unitarias de archivos:** extensión falsa; ZIP bomb; macros; CSV con `;`, BOM, Windows-1252, NUL, fórmulas, negativos, encabezado y columnas consistentes (L09-L11); CSV con CEDULA o CORREO ELECTRONICO se publica sin alteración y el archivo guardado es igual al subido (D1); tope de 25 MB en el límite exacto (C18).
- **Integración (PostgreSQL real):** migración EF Core aplicada por `AplicarMigracionesAsync`; hash duplicado: fila nueva con la misma `storage_key`, sin segundo archivo físico (L20); archivo público solo por snapshot publicado (D1, C12); `publicaciones_revisiones` no admite UPDATE, DELETE ni TRUNCATE con el rol de la aplicación (L05); concurrencia devuelve 409 (L06); dos `publicar` en paralelo sobre la misma versión: uno 409 (C15); `PUT` de módulo con token viejo = 409 (C14); reversión conjunta de cambio y auditoría (L18); evento `archivo_descarga_admin` registrado sin contenido, y vista previa sin contenido en logs ni auditoría (C8, C16); corregir una publicada y `nueva-version` no cambian lo público hasta publicar la nueva (L03, L04, C3); bytes descargados = bytes guardados (mismo `sha256`); el archivo persiste al recrear la API (L14); adjuntar archivo privado ajeno se rechaza (L08); búsqueda sin acentos (L25); módulo archivado con fichas asociadas según P2 PROVISORIO (C18); ficha archivada que nunca se publicó = 404 y publicada = 200 con `retirada`, sin descarga (C18, D5).
- **RBAC (una prueba por fila de la tabla de §2.1, columna "Prueba RBAC" - C20):** anónimo 401; cada rol sin permiso 403 por endpoint; admin sin MFA 403; mutación y carga sin CSRF 400 (L16); el mismo usuario completa el flujo sin 409 (D2); rol sin `publications.approve`, `publications.publish` o `publications.retire` responde 403 en aprobar, publicar y archivar (D3); responsable de área: lectura, vista previa y descarga limitadas a fichas y archivos propios; rol global ve todo (D4, C6).
- **Privacidad:** borrador, retirado, archivo ajeno o CSV original por ID directo dan 404; descarga admin de un archivo de otra ficha por URL = 404 (C7); descarga pública de un archivo de otra publicación = 404 (C7); las respuestas públicas no traen correos de actores; la nómina pública es la subida, sin alteración (D1); ficha retirada: sin descarga (D5).
- **Carga:** archivo de casi 25 MB pasa por nginx (L15); con CSRF pasa y sin CSRF da 400 (L16).
- **Regresión permanente (`tests/regression/`):** para fallos existentes confirmados en ejecución: L15, L16, L17 si se confirman (sin verificar), y L32.
- **E2E:** cargar, enviar, aprobar y publicar con el mismo usuario (D2); buscar y descargar la nómina real del zip local (D8; se omite si no hay ruta); misma ficha en Nóminas y en apartados vinculados; corregir una publicada sin cambiar lo público; retirar muestra el aviso sin descarga (D5); 360 px, teclado y contraste.

---

## 7. Tareas por rol y orden

Las decisiones D1-D9 están tomadas (2026-12-15, §11). La tarea 3 se divide en un núcleo (3a) y partes (3b-3d); cada tarea indica la decisión aplicada (C17, C22).

1. **`docs-scribe` (haiku).** Decisión que espera: ninguna. Limpiar `docs/STATE.md` y `docs/BACKLOG.md` (L29, L30) y registrar `docs/CHANGELOG.md`. Marcar Brighter como PROVISORIO en `PLAN_MAESTRO...md` y `docs/PLAN_FASE_2.md` (L31): pendiente, no ejecutado en esta revisión.
2. **Dalvi.** Decisiones D1-D9 tomadas por Dalvi el 2026-12-15 (§11). Las tareas siguientes usan ese criterio.
3. **`backend-implementer` (sonnet).**
   - **3a. Núcleo.** Decisión que espera: ninguna. Entidades y migración EF Core (`modulos` con `token_concurrencia`, `archivos`, `publicaciones`, `publicaciones_modulos`, `publicaciones_archivos`, `publicaciones_revisiones`); CHECK de períodos mensual/trimestral/cuatrimestral/semestral (L23); trigger y revocación en `publicaciones_revisiones` (L05); índices y `unaccent` (L25); máquina de estados sin permisos (C2, C3); transacción única de `publicar` con comparación de token (C15).
   - **3b. Archivos.** Decisiones aplicadas: D1 (sin derivación; sin columna `visibilidad`; sin lista de columnas) y D7 (`scan_status` ahora). Validación de magic bytes, CSV y estructura (L09-L12); `storage_key` y `sha256` (L20); volumen y nginx (L14, L15); antiforgery (L16); vista previa con advertencia de fórmulas (C8, L10); público solo por snapshot (§1.3).
   - **3c. Permisos, endpoints y auditoría.** Decisiones aplicadas: D2 (sin regla de dos personas), D3 (`publications.publish` como constante propia; `publications.write` otorga approve, publish y retire; mapa único), D4 (responsable de área en lectura, vista previa y descarga) y D9 (un solo retiro con `publications.retire`). Permisos (`MapaPermisos.cs`, `Permisos.cs`); descarga admin con pertenencia (C7); token en `modules` (C14); auditoría incluida `archivo_descarga_admin` (C16); registro de handlers Brighter (L17).
   - **3d. Públicos, búsqueda y límites.** Decisiones aplicadas: D5 (ficha retirada con aviso y sin descarga). PROVISORIOS: P2 (módulos archivados), P3 (anual y eventual), P5 (límites). Endpoints públicos, búsqueda (L25), límite de peticiones (L26).
4. **`backend-implementer`: aviso de retiro.** Decisiones aplicadas: D5. Estado `retirada` en la API pública (C17); texto del aviso PROVISORIO (P7). Se implementa.
5. **`frontend-implementer` (sonnet).**
   - **Núcleo.** Decisión que espera: ninguna. Rutas de §3, contrato de §2, mensajes 409, `error.interceptor.ts` (L28), 360 px, teclado y contraste.
   - **Permisos y roles.** Decisiones aplicadas: D3 (botón de publicar con `publications.publish`), D4 (restricciones por rol), D9 (botón de retiro único, sin motivo).
6. **`qa-implementer` (sonnet).** Pruebas de §6: integración, RBAC por endpoint (C20), E2E. Decisiones aplicadas: D2-D4 y D9 para los casos RBAC; D7 para el caso de escaneo; P2, P3 y P5 PROVISORIOS para módulo, período y límites. Regresión en `tests/regression/` (L15, L16, L17, L32). Cambiar credenciales de `tests/e2e/run-e2e.sh` a valores generados por corrida (L32).
7. **`test-runner` (haiku).** Decisión que espera: ninguna. Build, tests y `trivy` (dockerizado); resultados reales, sin resumir lo no ejecutado.
8. **`security-qa-reviewer` (opus).** Decisiones D1, D2, D7 y D9 tomadas (2026-12-15). Dictamen `APROBADO` o no. Después, **`docs-scribe`:** cierre en `CHANGELOG.md`, `STATE.md` y `RESULTADOS_QA.md`.

Importar el zip histórico queda fuera de esta fase.

---

## 8. Criterios de aceptación

Se derivan de §6; no hay métricas inventadas.
- Solo se ejecutan las transiciones de §1.1; cada transición inválida responde 409 y no cambia el estado. `approved -> draft` responde 409 (C2).
- El mismo usuario puede crear, editar, enviar, aprobar y publicar una versión (D2). No hay regla de dos personas. Publicar, corregir y archivar no exigen motivo (D5, D9).
- `nueva-version` con trabajo abierto responde 409 (C3).
- Corregir una publicada no cambia la ficha pública hasta publicar la nueva versión (L03, L04).
- Un `PUT` o una transición con `versionEsperada` distinta responde 409 (L06); un `PUT` de módulo con token viejo responde 409 (C14).
- Dos publicar simultáneos: uno responde 409 (C15).
- `publicaciones_revisiones` rechaza UPDATE, DELETE y TRUNCATE (L05).
- Un CSV con CEDULA o CORREO ELECTRONICO se publica tal cual, sin alteración (D1).
- Una descarga por URL de un archivo de otra ficha responde 404 (C7).
- Los bytes descargados coinciden con el `sha256` guardado.
- Ninguna carga o mutación sin CSRF prospera (400).
- Un `403` no saca al usuario del formulario; un `409` muestra su motivo (L28).
- Cada endpoint de §2.1 tiene su prueba RBAC en la matriz de §6 (C20).
- Build, tests y `trivy` tienen resultados reales registrados en `docs/RESULTADOS_QA.md`. Sin evidencia, el criterio no se cumple.

---

## 9. Supuestos provisorios

Las filas **PROVISORIO — revisar** son valores por defecto que no frenan el código. Las filas `Decidido` ya no son provisorias (decisiones de Dalvi del 2026-12-15).

| Supuesto | Valor provisorio | Dónde se usa | Estado |
|---|---|---|---|
| Marca y paleta | Neutral actual, sin logo | `web/src/styles.css`; futuro `docs/DESIGN_SYSTEM.md` | PROVISORIO — revisar |
| Permisos | Constantes separadas en un único mapa; `publications.write` otorga approve, publish y retire; el mismo usuario completa el flujo | `MapaPermisos.cs`, `Permisos.cs`, `permisos.ts` | Decidido (D2, D3, D9) |
| Matriz legal | Todo "No verificado"; el portal no afirma cumplimiento | `docs/MATRIZ_CUMPLIMIENTO.md` | PROVISORIO — revisar |
| User-Agent del importer | Sin contacto; no se usa en Fase 3 | `tools/importer` | PROVISORIO — revisar |
| CQRS / Brighter | Comandos con Brighter; lecturas sin Brighter (L31) | `docs/PLAN_FASE_2.md` §3; registro de handlers | PROVISORIO — revisar |
| Archivos | 25 MB; volumen local | `Almacenamiento`, nginx, compose | PROVISORIO — revisar |
| Forma del snapshot | Columnas o `jsonb` en `publicaciones_revisiones` | §1, L04 | PROVISORIO — revisar |
| Concurrencia | `versionEsperada` sobre `token_concurrencia` en publicaciones y módulos | §2.1, L06, C14 | PROVISORIO — revisar |
| Código de adjunto privado ajeno | 404 o 409, sin revelar existencia | §1.3, L08 | PROVISORIO — revisar |
| Tamaño excedido | 413 | §2.3 | PROVISORIO — revisar |
| Codificación CSV por defecto | `utf-8` | §1.3, L11 | PROVISORIO — revisar |
| Valores de `scan_status` | `no_escaneado`, `limpio`, `infectado` | §1, L12 | PROVISORIO — revisar |
| Rangos de período CHECK | mensual 1-12; trimestral 1-4; cuatrimestral 1-3; semestral 1-2 | §1.2, L23 | PROVISORIO — revisar |
| Columnas sensibles | Sin lista, sin detección y sin bloqueo: la nómina se publica tal cual | §1.3, D1 | Decidido (D1) |
| Nombre del evento de descarga admin | `archivo_descarga_admin` | §4, C16 | PROVISORIO — revisar |
| Visibilidad pública | Solo por snapshot de la versión publicada de una publicación activa; `archivos` no cambia al publicar | §1.1, §1.3 | Decidido (ajuste del jefe) |
| Motivo en publicar, corregir y archivar | Opcional; la auditoría registra quién, qué y cuándo | §1.1, §4 | Decidido (D5) |
| Congelar al archivar | La versión de trabajo queda congelada y registrada | §1.1 | PROVISORIO — revisar (D9b, no decidido de forma explícita) |
| Aviso de ficha retirada (P7) | "Esta publicación fue retirada." | §2.2, §3 | PROVISORIO — revisar |
| Módulo archivado (P2) | Oculto en la API pública; las fichas conservan la relación; no bloquea el archivado | §2.2 | PROVISORIO — revisar |
| Límite de peticiones público (P5) | 60 peticiones por minuto por IP (propuesta, sin fuente) | §2.2, §5 | PROVISORIO — revisar |
| Historial público (P6) | Número de versión y `publicado_en_utc`, sin actores | §2.2 | PROVISORIO — revisar |
| Campos opcionales (P10) | `procedencia` y `referencia` opcionales (NULL) | §1 | PROVISORIO — revisar |
| Hojas ocultas (P11) | Se acepta el archivo con aviso | §1.3 | PROVISORIO — revisar |
| Escáner antimalware (P9) | No se elige en Fase 3; `scan_status = no_escaneado` hasta definirlo antes de producción | §1.3, D7 | PROVISORIO — revisar |
| Ruta de nóminas reales para pruebas (D8) | Variable `NOMINAS_ZIP_PATH` (nombre), solo lectura | §6 | PROVISORIO — revisar (nombre) |

---

## 10. Fallos y lagunas detectadas

Filas L01-L32 de la lista del arquitecto, sin cambios. Filas R-C1 a R-C22 de la revisión del plan (las filas de "Gravedad" de la revisión no traen grado; se marca "rev.").

| ID | Grav. | Problema | Tratamiento en este plan | Estado |
|---|---|---|---|---|
| L01 | alta | Quien tiene `write` + `approve` aprueba lo propio | §1.1, §2.1, §6 | resuelto por decisión Dalvi D2: sin regla de dos personas; el mismo usuario completa el flujo |
| L02 | alta | Publicar usa `approve`; no existe `publish` | §1.1, §2.1 | resuelto por decisión Dalvi D3: `publications.publish` propio, otorgado con `publications.write` |
| L03 | alta | Lo publicado no se puede corregir | §1, §1.1, §2.1 (`nueva-version`) | Incorporado |
| L04 | alta | Archivos y módulos cuelgan de la publicación; revisión sin contenido | §1 (snapshot), §1.1 | Incorporado |
| L05 | alta | "Append-only" sin garantía técnica | §1, §6 | Incorporado |
| L06 | alta | Sin control de concurrencia | §2.1, §2.3, §8 | Incorporado |
| L07 | alta | Permite publicar CSV con CEDULA y CORREO | §1.3, §2.1 | resuelto por decisión Dalvi D1: se publica tal cual (declarado por Dalvi); sin derivada ni bloqueo |
| L08 | alta | Adjuntar cualquier `archivoId`, incluso privado ajeno | §1.3, §2.1, §6 | Incorporado |
| L09 | alta | Exige magic bytes a CSV | §1.3 | Incorporado |
| L10 | media | Sin control de inyección de fórmulas | §1.3 | resuelto por decisión Dalvi D1: solo advertencia en la vista previa; el CSV no se altera |
| L11 | media | Solo UTF-8; codificación real sin verificar; 10 nombres rotos en el zip | §1.3, §2.1 | Incorporado (codificación sin verificar) |
| L12 | media | XLS OLE2 ambiguo; faltan ZIP bomb, macros, ocultas y antimalware | §1.3 | resuelto por decisión Dalvi D7: `scan_status` ahora; escáner antes de producción (P9 PROVISORIO) |
| L13 | alta | Responsable de área ve y edita todo | §1.3, §6 (RBAC) | resuelto por decisión Dalvi D4 (recomendación): lectura, vista previa, descarga y edición solo de lo propio |
| L14 | alta | Sin volumen privado; la API perdería archivos al recrearse | §1.3, §5, §6 | Incorporado |
| L15 | alta | nginx con límite de 1 MB | §1.3, §5, §6 | Incorporado |
| L16 | alta | Carga multipart puede fallar por antiforgery (sin verificar en ejecución) | §2.3, §5, §6 | Incorporado |
| L17 | media | Handlers de Brighter solo se registran desde Security | §5, §7 | Incorporado |
| L18 | media | Faltan acciones de auditoría; cambio y auditoría separados | §4 | Incorporado |
| L19 | media | Faltan `resumen`, referencia, `creado_por`, `aprobado_por`, procedencia | §1 | Incorporado (procedencia: P10) |
| L20 | media | `ruta_relativa` sin nombre aleatorio; se pierde el segundo nombre | §1, §1.3 | Incorporado |
| L21 | media | Oculto confundido con archivado | §1, §2.2 | Incorporado |
| L22 | media | Archivar lo publicado da 404 y rompe el enlace | §1.1, §3 | resuelto por decisión Dalvi D5: aviso `retirada`, sin descarga ni motivo |
| L23 | media | Período sin reglas de rango | §1.2 | Incorporado (anual y eventual: P3) |
| L24 | media | Motivo de publicación opcional | §1.1, §2.1 | resuelto por decisión Dalvi D2 y D5: motivo opcional en publicar, corregir y retirar |
| L25 | media | Búsqueda sin índices ni acentos | §2.2, §5, §7 | Incorporado |
| L26 | media | Búsqueda y descarga públicas sin límite | §2.2, §5 | Incorporado (valores: P5) |
| L27 | media | Prefijo y verbos distintos a PMP | §2.2 | resuelto por decisión Dalvi D6 (recomendación): se mantiene `/api` y `PUT` |
| L28 | baja | Faltan vista previa y permisos en el front; 403 saca del formulario | §2.3, §3 | Incorporado |
| L29 | baja | STATE dice Fase 2 cerrada y pausada | §7 tarea 1 | Aplicado en `docs/STATE.md` (2026-12-15) |
| L30 | baja | BACKLOG con Ola 1 "Pendiente"; falta W1-05 | §7 tarea 1 | Aplicado en `docs/BACKLOG.md` (2026-12-15) |
| L31 | baja | Brighter: un plan lo adopta y otro lo marca contradicción | §9 | Incorporado (PROVISORIO); PMP y PLAN_FASE_2 pendientes |
| L32 | baja | Contraseñas por defecto en git | §5, §6, §7 | Incorporado (tarea de QA) |
| R-C1 | rev. | Sin regla de salida de `archived`; sin desarchivado | §1.1; D9a | resuelto por decisión Dalvi D9a: `archived` terminal, sin desarchivado |
| R-C2 | rev. | `approved -> draft` no explícito | §1.1 (fila de `approved -> draft`); §6 | Incorporado |
| R-C3 | rev. | `nueva-version` con trabajo abierto no definido | §1, §1.1, §6 | Incorporado |
| R-C4 | rev. | Archivar no dice qué pasa con la versión de trabajo | §1.1 (congela y registra); D9b | Parcial: resuelto por decisión Dalvi D9 en el retiro; congelar y registrar (D9b) queda PROVISORIO — revisar |
| R-C5 | rev. | Sin camino de retiro de emergencia | §1.1 (`archivar` con `publications.retire`), §2.1; D9c | resuelto por decisión Dalvi D9: un solo retiro con `publications.retire`; no hay retiro de emergencia aparte |
| R-C6 | rev. | Vista previa y lecturas sin control por ficha | §2.1 (vista previa); D4 | resuelto por decisión Dalvi D4 (recomendación) |
| R-C7 | rev. | Descarga admin y pública por ID sin pertenencia | §2.1, §2.2, §6 | Incorporado |
| R-C8 | rev. | Vista previa expone columnas en pantalla y puede ir a logs | §1.3, §2.1, §4 | resuelto por decisión Dalvi D1: sin marca de columnas; la vista previa sigue fuera de logs y auditoría |
| R-C9 | rev. | Lista de columnas sensibles abierta | §1.3, §6, §9; P4 | resuelto por decisión Dalvi D1: lista eliminada; P4 cerrada |
| R-C10 | rev. | `publicar` con D3 pendiente; control de dos pasos débil | §1.1, §7 tarea 3c | resuelto por decisión Dalvi D3: `publications.publish` propio |
| R-C11 | rev. | Regla de dos personas no aplica a publicar | §1.1, §2.1, §6 | resuelto por decisión Dalvi D2: sin regla de dos personas |
| R-C12 | rev. | Dedup por sha256 puede devolver privado como público | §1.3, §6; D1 | resuelto por decisión Dalvi D1: no cruza visibilidad; P1 cerrada |
| R-C13 | rev. | Derivada sin validación de `archivo_origen_id` | §1.1, §2.1, §6 | resuelto por decisión Dalvi D1: versión pública derivada eliminada |
| R-C14 | rev. | Módulos y archivos sin token de concurrencia | §1, §2.1, §9 | Incorporado |
| R-C15 | rev. | Carrera en dos publicar simultáneos | §1.1, §2.1, §6 | Incorporado |
| R-C16 | rev. | Auditoría sin descargas admin ni derivación | §4 | resuelto por decisión Dalvi D1: sin acción de derivación; descarga admin auditada |
| R-C17 | rev. | Orden de tareas con D1-D4 antes de migración | §7 (tarea 3 dividida) | Incorporado |
| R-C18 | rev. | Reglas sin prueba | §6, §8 | Incorporado |
| R-C19 | rev. | Revisiones sin endpoint explícito | Ya cubierta: §2.1 línea de `GET /publicaciones/{id}` (historial con motivos) | Ya cubierta |
| R-C20 | rev. | Endpoints sin fila de prueba RBAC | §2.1 (columna "Prueba RBAC") | Incorporado |
| R-C21 | rev. | Pruebas sin indicar datos ficticios | §6 (encabezado) | Ya cubierta |
| R-C22 | rev. | Tareas arrancan con recomendaciones como hecho | §7 (decisión por tarea) | Incorporado |

---

## 11. Decisiones de Dalvi y preguntas abiertas

Estado: **APROBADO por Dalvi con cambios (2026-12-15)**. D1-D9 están tomadas. Lo que sigue abierto tiene un valor por defecto `PROVISORIO — revisar` y no frena el código.

### 11.1 Decisiones tomadas
- **D1 (L07, L10, R-C8, R-C9, R-C12, R-C13, R-C16):** publicación tal como vienen los datos, incluidos cédula y correo. Declarado por Dalvi (2026-12-15); no se citan leyes ni documentos.
  - Eliminado del alcance: versión pública derivada, el endpoint de derivación pública, `archivo_origen_id`, detección y bloqueo de columnas sensibles, y sus pruebas.
  - Se descarga el original byte a byte. El CSV no se altera; la inyección de fórmulas queda solo como advertencia en la vista previa.
  - Ajuste del jefe: `archivos` sin columna `visibilidad`; una fila por carga; el mismo `sha256` reutiliza `storage_key`. Público solo por snapshot publicado.
- **D2 (L01, L24, R-C11):** sin regla de dos personas.
  - Todo rol con `publications.write` tiene también `publications.approve`, `publications.publish` y `publications.retire`. Los permisos son constantes separadas en un único mapa.
  - Se quitan la excepción configurable (P8) y el 409 por aprobar lo propio, con sus pruebas.
  - Prueba obligatoria: el mismo usuario completa todo el flujo (crear, editar, enviar, aprobar, publicar).
- **D3 (L02, R-C10):** permiso de publicar.
  - `publications.publish` es una constante propia, otorgada junto con `publications.write` según D2 (en el mismo mapa único).
- **D4 (L13, R-C6):** responsable de área.
  - Resuelto por recomendación (no objetada): ve, edita, aprueba, publica y descarga en el panel solo lo propio. El rol global ve todo.
- **D5 (L22, L24):** retirar, corregir o publicar no exigen motivo (opcional). Ficha retirada: aviso "retirada", sin descarga y sin mostrar motivo. La auditoría registra quién, qué y cuándo.
- **D6 (L27):** se mantiene `/api` y los verbos `PUT` (recomendación, no objetada).
- **D7 (L12):** `scan_status` ahora; escáner antes de producción (recomendación, no objetada). Herramienta: P9.
- **D8:** las pruebas de integración y E2E usan nóminas reales leídas del zip desde una ruta local configurable (`NOMINAS_ZIP_PATH`, nombre PROVISORIO — revisar), en solo lectura. Si la ruta no existe, esas pruebas se omiten informando. Las unitarias usan fixtures sintéticas pequeñas. Nunca se commitean archivos reales, copias, capturas ni logs con sus datos.
- **D9 (R-C1, R-C4, R-C5):** ciclo de vida del archivado.
  - (a) `archived` terminal, sin desarchivado.
  - (b) Al archivar, la versión de trabajo queda congelada y registrada: PROVISORIO — revisar (no se decidió de forma explícita).
  - (c) Un solo retiro: `archivar` con `publications.retire`, sin motivo obligatorio. No hay retiro de emergencia aparte.

### 11.2 Preguntas que faltan datos o se contradicen
- **P1: cerrada por D1 y ajuste del jefe.** Dedup por `sha256` reutiliza `storage_key`; público solo por snapshot.
- **P2: PROVISORIO — revisar.** Módulo archivado: se oculta en la API pública; sus fichas conservan la relación; el archivado del módulo no se bloquea.
- **P3: PROVISORIO — revisar.** `anual` y `eventual` sin CHECK; `numero_periodo` puede ser NULL.
- **P4: cerrada por D1.** No hay lista de columnas sensibles.
- **P5: PROVISORIO — revisar.** 60 peticiones por minuto por IP en búsqueda y descarga pública. Valor propuesto, sin fuente.
- **P6: PROVISORIO — revisar.** La ficha pública muestra número de versión y `publicado_en_utc`, sin actores.
- **P7: PROVISORIO — revisar.** Aviso: "Esta publicación fue retirada." Aprobación del texto pendiente de Dalvi.
- **P8: cerrada por D2.** No existe excepción de aprobación propia.
- **P9: PROVISORIO — revisar.** No se elige escáner en Fase 3; `scan_status = no_escaneado` hasta definirlo antes de producción. Herramienta y licencia sin verificar.
- **P10: PROVISORIO — revisar.** `procedencia` y `referencia` opcionales (NULL).
- **P11: PROVISORIO — revisar.** Hojas ocultas: se acepta el archivo con aviso.
