# Plan Fase 3 — Vertical completo de una nómina (`TransparenciaPuertoAdela`)

- **Estado:** PROPUESTA — pendiente de decisiones de Dalvi (D1-D9, §11). Todas las decisiones siguen en `RECOMENDADO — espera decisión de Dalvi`; ninguna está resuelta. Las partes que dependen de una decisión no se implementan hasta resolverla.
- **Revisión:** plan redactado y revisado (revisor sonnet). Cierre de revisión aplicado: correcciones C2, C3, C7, C8, C9, C13, C14, C15, C16, C17, C18, C20 y C22 incorporadas en el texto; C1, C4, C5 y C6 pasan a D9 y D4; C10, C11 y C12 a D3, D2 y D1. Detalle en §10 (filas R-C1 a R-C22).
- **Rama:** `feat/fase-3-nomina` (desde `develop` `4e5ad8a`)
- **Fuente maestra:** `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` (PMP)
- **Objetivo:** vertical completo de una nómina: admin -> aprobación -> publicación -> búsqueda/descarga.
- **Alcance:** módulos jerárquicos, almacenamiento seguro de archivos, publicaciones con flujo editorial y versiones, endpoints Admin y Públicos, y vistas Angular públicas y administrativas.
- **Fuera de alcance:** importar el zip histórico, publicar datos reales, despliegue, y cambios de dominios, DNS u hosting.

**Convenciones:** `(Lnn)` = fallo de §10 (L01-L32) incorporado en el texto. `(Cn)` = observación de la revisión (R-Cn en §10). `RECOMENDADO — espera decisión de Dalvi (Dn)` = no resuelto; se implementa solo tras la decisión. `PROVISORIO — revisar` = supuesto de §9. `sin verificar` = dato no confirmado en una fuente. `Pn` = pregunta abierta de §11.

---

## 1. Modelo de datos PostgreSQL (EF Core `snake_case`)

- `modulos`: catálogo jerárquico. Campos: `id`, `parent_id` (nullable), `slug` (único), `nombre`, `descripcion`, `orden`, `visible` (oculta sin archivar, L21), `activo`, `token_concurrencia` (C14). La baja lógica registra actor, instante UTC y motivo. Ocultar un módulo no rompe fichas ni rutas (L21).
- `archivos`: metadatos de archivos. Campos: `id`, `sha256` (`char(64)`, único dentro de cada visibilidad; ver D1 y P1), `storage_key` (nombre aleatorio en disco, L20; reemplaza `ruta_relativa`), `nombre_original` (saneado al servir, L11), `mime_type` (detectado), `tipo_validado` (`pdf` | `csv` | `xls` | `xlsx` | `png` | `jpeg`), `tamano_bytes`, `codificacion` (solo CSV: `utf-8` | `utf-8-bom` | `windows-1252`, L11), `visibilidad` (`privado` | `publico`, L07/L08), `archivo_origen_id` (nullable; la derivada pública apunta al original, L07), `scan_status` (`no_escaneado` | `limpio` | `infectado`, L12; exigir escaneo: RECOMENDADO — espera decisión de Dalvi (D7)), `creado_en_utc`, `creado_por`.
- `publicaciones`: ficha única estable (`id`, `slug_id`) con la **versión de trabajo** editable. Campos: `titulo`, `resumen` (L19), `referencia` (L19), `procedencia` (L19; ver P10), `tipo_documento`, `dependencia`, `estado` (estado de la versión de trabajo, §1.1), `version_actual` (int), `version_publicada` (int, nullable; NULL si nunca se publicó; es independiente de `estado`, L03, C3), `fecha_documento`, `tipo_periodo`, `anio_periodo`, `numero_periodo` (§1.2), `creado_por`, `editado_por`, `enviado_por`, `aprobado_por`, `publicado_por`, `publicado_en_utc`, `token_concurrencia` (base de `versionEsperada`, L06; PROVISORIO — revisar, §9), `activo`. La baja lógica registra actor, instante UTC y motivo.
- `publicaciones_modulos`: N:M entre la ficha y los módulos de la versión de trabajo.
- `publicaciones_archivos`: N:M entre la ficha y los archivos de la versión de trabajo, con `orden`, `etiqueta` y `nombre_en_publicacion` (nombre original en la relación, L20).
- `publicaciones_revisiones`: historial **append-only** por evento (L04, L05). Campos: `id`, `publicacion_id`, `version`, `evento` (`creada`, `editada`, `nueva_version`, `enviada`, `aprobada`, `rechazada`, `publicada`, `reemplazada`, `archivada`, `retirada_emergencia` si D9 se aprueba), `estado_anterior`, `estado_nuevo`, `actor`, `instante_utc`, `motivo` y `snapshot`. El `snapshot` copia los metadatos, los módulos y los archivos (con `archivo_id`, `orden`, `etiqueta`, `nombre_en_publicacion`) de esa versión. Forma del snapshot (columnas o `jsonb`): PROVISORIO — revisar (§9). Garantía técnica en §6 (L05).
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
| `in_review` -> `approved` | `POST /{id}/aprobar` | `publications.approve` | 409 si el actor creó, editó o envió esa versión (L01). Excepción solo vía P8 (D2). |
| `in_review` / `approved` -> `rejected` | `POST /{id}/rechazar` | `publications.approve` | `motivo` obligatorio. |
| `approved` -> `draft` | — | — | **No existe.** Una versión aprobada sale solo por `rechazar` (-> `rejected`) o por `publicar` (C2). Prueba unitaria: `approved -> draft` = 409. |
| `approved` -> `published` | `POST /{id}/publicar` | `publications.approve` hoy; RECOMENDADO `publications.publish` — espera decisión de Dalvi (D3, L02) | Regla de dos personas (D2): 409 si el actor creó, editó o envió la versión; quien aprobó sí puede publicar. Alternativa más estricta (tres personas): quien aprobó tampoco publica. `motivo` opcional en el borrador; RECOMENDADO obligatorio — espera decisión de Dalvi (D2, L24). Valida que cada archivo adjunto tenga `visibilidad = publico` y que la derivada tenga `archivo_origen_id` de esa misma ficha (C13), y que no queden columnas sensibles (C9, P4). La transición `approved -> published` y el cambio de `version_publicada` van en una sola transacción con comparación de token (C15). Fija `version_publicada = version_actual` y marca la anterior como evento `reemplazada`. |
| `draft` / `in_review` / `approved` / `rejected` / `published` -> `archived` | `POST /{id}/archivar` | `publications.approve` | `motivo` obligatorio; `activo = false`; congela la versión de trabajo y la registra en el historial (C4). Hoy la ficha pública responde 404 (C18). `archived` es terminal: no hay desarchivado (C1, RECOMENDADO — espera decisión de Dalvi (D9a)). Ficha retirada con aviso y sin descarga: RECOMENDADO — espera decisión de Dalvi (D5, L22). |
| `published` / cualquiera -> `archived` (retiro de emergencia) | `POST /{id}/retirar-emergencia` | RECOMENDADO `publications.retire` — espera decisión de Dalvi (D9c) | Para datos personales publicados u otro caso grave, por quien no tiene `publications.approve`. Exige motivo, deja auditoría y solo lo pueden usar dos roles admin (C5). |

- Edición (`PUT`) solo en `draft` y `rejected`. Cualquier otra transición inválida responde 409 y no cambia el estado (L28).
- Toda transición escribe una fila en `publicaciones_revisiones` en la misma transacción que el cambio y su auditoría (L18).

### 1.2 Fechas y períodos (`NULL` si no constan)
- `fecha_documento` (`DateOnly?`) y `publicado_en_utc` (`DateTimeOffset?`).
- `tipo_periodo`: `"mensual" | "trimestral" | "cuatrimestral" | "semestral" | "anual" | "eventual"`.
- `anio_periodo` (`int?`) y `numero_periodo` (`int?`).
- CHECK por tipo (L23): mensual 1-12; trimestral 1-4; cuatrimestral 1-3; semestral 1-2. Rangos derivados de la cantidad de períodos de cada tipo, no de una fuente legal: PROVISORIO — revisar (§9). Para `anual` y `eventual` no hay regla definida: P3.
- `anio_periodo` y `numero_periodo` pueden ser NULL con aviso visible en la UI. No se infiere el año a partir de `fecha_documento` (L23).

### 1.3 Archivos y CSV
- **Ubicación:** fuera del webroot, en `Almacenamiento:RutaRaiz` (default `/var/lib/portal/archivos`), en un volumen privado con dueño correcto para el proceso de la API (L14).
- **Nombre:** `storage_key` aleatoria. El nombre original se guarda en `archivos.nombre_original` y en `publicaciones_archivos.nombre_en_publicacion` (L20). `Content-Disposition` se sanea al servir (L11).
- **Deduplicación:** por `sha256`, dentro de cada visibilidad. Subir un contenido ya existente con la misma visibilidad devuelve el archivo existente, sin segundo registro ni segunda copia en disco. No cruza visibilidad: RECOMENDADO — espera decisión de Dalvi (D1). P1 remite a D1.
- **Tope:** 25 MB, el mismo valor en la API y en nginx. `client_max_body_size` se define solo en la ruta de carga (L15).
- **Magic bytes:** PDF, PNG y JPEG por firma. XLS (OLE2) y XLSX (ZIP) por estructura interna, porque la firma OLE2 también coincide con otros formatos (L12). XLSX: límite de descompresión contra ZIP bomb y rechazo de macros; hojas ocultas: sin definir (P11).
- **CSV (sin firma binaria, L09):** validación aparte: texto UTF-8 estricto (con o sin BOM); sin NUL; separador explícito (`;` o `,`); encabezado presente; número de columnas consistente en todas las filas.
- **Codificación:** Windows-1252 solo con confirmación explícita del admin y vista previa (L11). La codificación real del contenido sin verificar.
- **Fórmulas (L10):** el original no se altera. En la derivada pública se neutralizan las celdas que empiezan con `=`, `+`, `-`, `@`, TAB o CR, sin dañar los números negativos válidos.
- **Columnas sensibles (L07, C9):** lista mínima provisoria: CEDULA y CORREO ELECTRONICO, con comparación sin acentos ni mayúsculas, hasta cerrar la lista completa (P4). La lista está tomada de la lectura del arquitecto (sin verificar en esta tarea). Un CSV con una columna de la lista no puede publicarse. El original queda `privado` y no puede adjuntarse como `publico`. La derivada pública (`POST /api/admin/archivos/{id}/derivar-csv-publico`) elimina esas columnas; RECOMENDADO — espera decisión de Dalvi (D1). Incidencia legal sin verificar.
- **Vista previa (C8):** solo para admin con `publications.read` sobre la ficha asociada (ver D4). Marca las columnas sensibles. El contenido y los nombres de columna no se guardan en logs ni en auditoría.
- **Escaneo (L12):** `scan_status` desde la primera versión. Exigir escaneo antes de producción: RECOMENDADO — espera decisión de Dalvi (D7) (herramienta y licencia sin verificar, P9).
- **Adjuntos (L08, C13):** solo archivos propios o `publico`. Un archivo privado ajeno se rechaza sin revelar su existencia. Código HTTP: PROVISORIO — revisar (§9). Una derivada solo puede adjuntarse si `archivo_origen_id` pertenece a esa misma ficha.

---

## 2. Contrato HTTP

### 2.1 Endpoints Admin (`/api/admin/...`, CSRF `X-XSRF-TOKEN` obligatorio en mutaciones, MFA de admin)

Campos comunes de transiciones: `{ versionEsperada: int, motivo?: string }`. Si `versionEsperada` no coincide con la versión actual, responde 409 (L06, C14). La columna "Prueba RBAC" indica las pruebas de §6 que cubren cada endpoint (C20): `401` anónimo, `403` sin permiso o sin MFA, `400 CSRF` mutación sin `X-XSRF-TOKEN`.

| Método | Ruta | Permiso | Respuesta | Prueba RBAC |
|---|---|---|---|---|
| `GET` | `/api/admin/modulos?incluirInactivos=false` | `modules.read` | `IReadOnlyList<ModuloDto>` (incluye `visible` y `token_concurrencia`) | 401, 403 |
| `POST` | `/api/admin/modulos` | `modules.write` | `201 ModuloDto` | 401, 403, 400 CSRF |
| `PUT` | `/api/admin/modulos/{id:guid}` | `modules.write` | `200 ModuloDto` (`versionEsperada`, C14). Valida sin ciclos en `parentId` (409) | 401, 403, 400 CSRF, 409 token viejo |
| `POST` | `/api/admin/modulos/{id:guid}/archivar` | `modules.write` | `200 ModuloDto` (`{versionEsperada, motivo}`, C14). Efecto sobre fichas asociadas: P2 | 401, 403, 400 CSRF, 409 token viejo |
| `POST` | `/api/admin/archivos` | `publications.write` | `200` (duplicado en la misma visibilidad) / `201 ArchivoDto` (`multipart/form-data`, campo `archivo`; campo opcional `codificacion`, y `confirmarCodificacion=true` para Windows-1252, L11). Crea `visibilidad = privado` | 401, 403, 400 CSRF |
| `GET` | `/api/admin/archivos/{id:guid}/vista-previa` | `publications.read` | `VistaPreviaCsvDto`: encabezado, primeras filas, codificación, columnas sensibles marcadas, celdas neutralizadas (L07, L10, L11, C8). Solo admin | 401, 403 |
| `POST` | `/api/admin/archivos/{id:guid}/derivar-csv-publico` | `publications.write` | `201 ArchivoDto` con `visibilidad = publico` y `archivo_origen_id`. Body: columnas a conservar. RECOMENDADO — espera decisión de Dalvi (D1, L07) | 401, 403, 400 CSRF |
| `GET` | `/api/admin/publicaciones?pagina=1&tamano=20&estado=&moduloId=&anioPeriodo=&q=` | `publications.read` | `PagedResult<PublicacionResumenDto>` | 401, 403 |
| `GET` | `/api/admin/publicaciones/{id:guid}` | `publications.read` | `200 PublicacionDetalleDto` (versión de trabajo, `version_publicada`, historial de revisiones con motivos, C19) | 401, 403 |
| `POST` | `/api/admin/publicaciones` | `publications.write` | `201 PublicacionDetalleDto` (`GuardarPublicacionRequest`) | 401, 403, 400 CSRF |
| `PUT` | `/api/admin/publicaciones/{id:guid}` | `publications.write` | `200 PublicacionDetalleDto` (`GuardarPublicacionRequest` + `versionEsperada`). Solo en `draft` y `rejected`; si no, 409 (L06, L28) | 401, 403, 400 CSRF, 409 |
| `POST` | `/api/admin/publicaciones/{id:guid}/nueva-version` | `publications.write` | `200 PublicacionDetalleDto` (`{versionEsperada}`). Solo desde `published`; con trabajo abierto, 409 (L03, C3) | 401, 403, 400 CSRF, 409 |
| `POST` | `/api/admin/publicaciones/{id:guid}/enviar-revision` | `publications.write` | `200 PublicacionDetalleDto` (`{versionEsperada}`) | 401, 403, 400 CSRF |
| `POST` | `/api/admin/publicaciones/{id:guid}/aprobar` | `publications.approve` | `200 PublicacionDetalleDto`. 409 si el actor creó, editó o envió la versión (L01, D2) | 401, 403, 400 CSRF, 409 autoaprobación |
| `POST` | `/api/admin/publicaciones/{id:guid}/rechazar` | `publications.approve` | `200 PublicacionDetalleDto` (`{versionEsperada, motivo}`) | 401, 403, 400 CSRF |
| `POST` | `/api/admin/publicaciones/{id:guid}/publicar` | `publications.approve` hoy; RECOMENDADO `publications.publish` — espera decisión de Dalvi (D3, L02) | `200 PublicacionDetalleDto` (`{versionEsperada, motivo?}`; motivo obligatorio: RECOMENDADO — espera decisión de Dalvi (D2, L24)). 409 si el actor creó, editó o envió la versión (D2, C11). 409 si hay archivos de otra ficha o columnas sensibles (C9, C13). Dos publicar simultáneos: uno 409 (C15) | 401, 403, 400 CSRF, 409 |
| `POST` | `/api/admin/publicaciones/{id:guid}/archivar` | `publications.approve` | `200 PublicacionDetalleDto` (`{versionEsperada, motivo}`) | 401, 403, 400 CSRF |
| `POST` | `/api/admin/publicaciones/{id:guid}/retirar-emergencia` | RECOMENDADO `publications.retire` — espera decisión de Dalvi (D9c) | `200 PublicacionDetalleDto` (`{versionEsperada, motivo}`). Solo si D9 se aprueba (C5) | 401, 403, 400 CSRF |
| `GET` | `/api/admin/publicaciones/{id:guid}/archivos/{archivoId:guid}/descargar` | `publications.read` | Archivo. Solo si el archivo está en la versión de trabajo o en el snapshot publicado de esa misma ficha, y el actor puede verlo (L08, C7). Otro caso: 404. Evento `archivo_descarga_admin` sin contenido (C16) | 401, 403, 404 archivo ajeno |

`GuardarPublicacionRequest` incluye los metadatos de §1, `modulosIds` y `archivos: [{archivoId, orden, etiqueta}]`, además de `versionEsperada`.

### 2.2 Endpoints Públicos Anónimos (`/api/publico/...`, solo fichas `published`, `activo == true` y `version_publicada` vigente)

| Método | Ruta | Respuesta |
|---|---|---|
| `GET` | `/api/publico/modulos` | `IReadOnlyList<ModuloPublicoDto>` (solo `activo` y `visible`; L21) |
| `GET` | `/api/publico/modulos/{slug}` | `200 ModuloPublicoDto` \| `404` |
| `GET` | `/api/publico/publicaciones?pagina=1&tamano=20&moduloSlug=&tipoDocumento=&anioPeriodo=&numeroPeriodo=&dependencia=&q=` | `PagedResult<PublicacionPublicaResumenDto>`. Búsqueda sin acentos sobre título y resumen (L25). Límite de peticiones: P5 (L26) |
| `GET` | `/api/publico/publicaciones/{idOrSlugId}` | `200 PublicacionPublicaDetalleDto` (desde el snapshot de `version_publicada`) \| `404` (también si está archivada, C18). Sin `actorEmail` ni nombres de actores (base). Historial de versiones visible: P6 |
| `GET` | `/api/publico/publicaciones/{id:guid}/archivos/{archivoId:guid}/descargar` | Archivo \| `404`. Solo si el archivo está en el snapshot publicado de esa misma ficha y tiene `visibilidad = publico` (C7). Límite de peticiones: P5 (L26) |

RECOMENDADO — espera decisión de Dalvi (D6, L27): mantener el prefijo `/api` y los verbos del borrador (`PUT`), como en Fase 2. PMP:117 y BACKLOG:79-80 usan `/api/v1/public` y `PATCH`; la desviación queda registrada, no resuelta.

### 2.3 Errores, CSRF y permisos
- `401`: anónimo. `403`: sin permiso o admin sin MFA.
- `400`: validación (período, CSV, tipo de archivo), y mutaciones o carga **sin** `X-XSRF-TOKEN` (L16; el CSRF sigue activo en el endpoint de carga).
- `404`: archivo que no pertenece a la ficha (C7), ficha archivada o no publicada en la API pública.
- `409`: reglas de negocio y concurrencia: transición inválida (incluida `approved -> draft`, C2), `nueva-version` con trabajo abierto (C3), `versionEsperada` distinta en publicaciones o módulos (L06, C14), autoaprobación en aprobar o publicar (L01, D2), archivo o derivada de otra ficha (C13), columnas sensibles (C9), ciclo en `parentId`, edición fuera de `draft`/`rejected`.
- `413`: archivo mayor de 25 MB (PROVISORIO — revisar, §9). `429`: límite de peticiones público (L26; valores en P5).
- Frontend: un `403` no saca al usuario del formulario; un `409` muestra el mensaje de regla de negocio (L28).

---

## 3. Rutas Angular (`web/`)
- **Públicas:** `/`, `/nominas`, `/transparencia/:slug`, `/publicaciones/:slugId`. Si D5 se aprueba, `/publicaciones/:slugId` muestra la ficha retirada con aviso y sin descarga (L22). El texto del aviso: P7.
- **Administrativas:** `/admin/modulos`, `/admin/publicaciones`, `/admin/publicaciones/nueva`, `/admin/publicaciones/:id`. La vista previa CSV, el historial con motivos (C19) y la acción "Nueva versión" viven en `/admin/publicaciones/:id`. La acción "Retirar por emergencia" aparece solo si D9 se aprueba.
- **Permisos en front:** `web/src/app/core/auth/permisos.ts` suma `publications.publish` solo si D3 se aprueba, y `publications.retire` solo si D9 se aprueba (L28).
- **Errores:** `web/src/app/core/http/error.interceptor.ts` deja de expulsar del formulario ante `403` y muestra `409` como mensaje (L28).

---

## 4. Auditoría (L18)
- Acciones nuevas en `src/TransparenciaPuertoAdela.Domain/Auditoria/AccionesAuditoria.cs` (nombres definitivos en la implementación): `modulo_creado`, `modulo_editado`, `modulo_archivado`, `archivo_subido`, `archivo_derivado_publico`, `archivo_descarga_admin` (C16), `publicacion_creada`, `publicacion_editada`, `publicacion_nueva_version`, `publicacion_enviada`, `publicacion_aprobada`, `publicacion_rechazada`, `publicacion_publicada`, `publicacion_reemplazada`, `publicacion_archivada`, `publicacion_retirada_emergencia` (si D9 se aprueba), `autoaprobacion_excepcion_usada` (si P8 lo habilita).
- El cambio y su auditoría van en **la misma transacción**: si uno falla, se revierten los dos.
- `detalle` sin cédulas, correos de terceros, contenido de archivos, nombres de columnas sensibles, Base64 ni tokens (AGENTS.md §5; C8).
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
- **SSRF:** el alcance de Fase 3 no incluye descargas por URL (verificar en la revisión de seguridad).

---

## 6. Plan de pruebas (datos ficticios)

Todas las pruebas son con datos ficticios (C21). Ninguna prueba de este plan fue ejecutada al redactarlo.

- **Unitarias:** transiciones válidas e inválidas, incluidas `approved -> draft` = 409 (C2) y `published -> draft` solo por `nueva-version` (L03); `nueva-version` con trabajo abierto = 409 (C3); `archived` terminal (D9a); período y NULL, incluidos los CHECK de §1.2 (L23); `anual` y `eventual` según P3 (C18); ciclos en `parentId` y slugs; autor distinto de aprobador (L01); regla de dos personas al publicar (D2, C11); `versionEsperada` (L06, C14).
- **Unitarias de archivos:** extensión falsa; ZIP bomb; macros; CSV con `;`, BOM, Windows-1252, NUL, fórmulas, negativos, encabezado y columnas consistentes (L09-L11); CSV con CEDULA o CORREO ELECTRONICO no publica, comparación sin acentos ni mayúsculas (L07, C9); tope de 25 MB en el límite exacto (C18).
- **Integración (PostgreSQL real):** migración EF Core aplicada por `AplicarMigracionesAsync`; hash duplicado sin segundo archivo dentro de la misma visibilidad (L20); dedup no cruza visibilidad (D1, C12); `publicaciones_revisiones` no admite UPDATE, DELETE ni TRUNCATE con el rol de la aplicación (L05); concurrencia devuelve 409 (L06); dos `publicar` en paralelo sobre la misma versión: uno 409 (C15); `PUT` de módulo con token viejo = 409 (C14); reversión conjunta de cambio y auditoría (L18); evento `archivo_descarga_admin` registrado sin contenido, y vista previa sin contenido en logs ni auditoría (C8, C16); corregir una publicada y `nueva-version` no cambian lo público hasta publicar la nueva (L03, L04, C3); derivada de otra ficha = 409 (C13); bytes descargados = bytes guardados (mismo `sha256`); el archivo persiste al recrear la API (L14); adjuntar archivo privado ajeno se rechaza (L08); búsqueda sin acentos (L25); módulo archivado con fichas asociadas según P2 (C18); ficha archivada = 404 en la API pública (C18).
- **RBAC (una prueba por fila de la tabla de §2.1, columna "Prueba RBAC" - C20):** anónimo 401; cada rol sin permiso 403 por endpoint; admin sin MFA 403; mutación y carga sin CSRF 400 (L16); autoaprobación 409 en aprobar y en publicar (L01, D2); permiso de publicar según D3 (L02); responsable de área: lectura, vista previa y descarga limitadas a fichas y archivos propios; rol global ve todo (D4, C6).
- **Privacidad:** borrador, retirado, archivo ajeno o CSV original por ID directo dan 404; descarga admin de un archivo de otra ficha por URL = 404 (C7); descarga pública de un archivo de otra publicación = 404 (C7); las respuestas públicas no traen correos de actores; la derivada pública no contiene columnas sensibles (L07).
- **Carga:** archivo de casi 25 MB pasa por nginx (L15); con CSRF pasa y sin CSRF da 400 (L16).
- **Regresión permanente (`tests/regression/`):** para fallos existentes confirmados en ejecución: L15, L16, L17 si se confirman (sin verificar), y L32.
- **E2E:** cargar, enviar, aprobar con otro usuario, publicar con otro usuario que no sea quien aprobó si D2 es de dos personas, buscar y descargar; misma ficha en Nóminas y en apartados vinculados; corregir una publicada sin cambiar lo público; CSV con CEDULA bloquea la publicación; 360 px, teclado y contraste.

---

## 7. Tareas por rol y orden

Ninguna tarea asume como resuelta una recomendación. La tarea 3 se divide en un núcleo que no espera decisiones (3a) y partes que sí (3b-3d). Cada tarea indica la decisión que espera (C17, C22).

1. **`docs-scribe` (haiku).** Decisión que espera: ninguna. Limpiar `docs/STATE.md` y `docs/BACKLOG.md` (L29, L30) y registrar `docs/CHANGELOG.md`. Marcar Brighter como PROVISORIO en `PLAN_MAESTRO...md` y `docs/PLAN_FASE_2.md` (L31): pendiente, no ejecutado en esta revisión.
2. **Dalvi.** Decidir D1-D9 (§11). Las tareas 4 a 10 esperan las decisiones que se indican en cada una.
3. **`backend-implementer` (sonnet).**
   - **3a. Núcleo.** Decisión que espera: ninguna. Entidades y migración EF Core (`modulos` con `token_concurrencia`, `archivos`, `publicaciones`, `publicaciones_modulos`, `publicaciones_archivos`, `publicaciones_revisiones`); CHECK de períodos mensual/trimestral/cuatrimestral/semestral (L23); trigger y revocación en `publicaciones_revisiones` (L05); índices y `unaccent` (L25); máquina de estados sin permisos (C2, C3); transacción única de `publicar` con comparación de token (C15).
   - **3b. Archivos.** Decisión que espera: D1 para derivación y dedup; D7 solo para exigir escaneo. Validación de magic bytes, CSV y estructura (L09-L12); `storage_key` y `sha256` (L20); volumen y nginx (L14, L15); antiforgery (L16); lista mínima de columnas sensibles (C9); vista previa (C8); validación de vínculo origen (C13).
   - **3c. Permisos, endpoints y auditoría.** Decisión que espera: D2 (dos personas en aprobar y publicar), D3 (`publications.publish`), D4 (responsable de área en lectura, vista previa y descarga), D9 (archivado y retiro de emergencia). Permisos (`MapaPermisos.cs`, `Permisos.cs`); descarga admin con pertenencia (C7); token en `modules` (C14); auditoría incluida `archivo_descarga_admin` (C16); registro de handlers Brighter (L17).
   - **3d. Públicos, búsqueda y límites.** Decisión que espera: P2 para módulos archivados, P3 para anual y eventual, P5 para límites, D5 para ficha retirada. Endpoints públicos, búsqueda (L25), límite de peticiones (L26).
4. **`backend-implementer`: aviso de retiro.** Decisión que espera: D5 y P7. Estado "retirada" en la API pública y texto del aviso (C17). Sin decisión, no se implementa.
5. **`frontend-implementer` (sonnet).**
   - **Núcleo.** Decisión que espera: ninguna. Rutas de §3, contrato de §2, mensajes 409, `error.interceptor.ts` (L28), 360 px, teclado y contraste.
   - **Permisos y roles.** Decisión que espera: D3 (botón de publicar y `publications.publish`), D4 (restricciones por rol), D9 (botón de retiro de emergencia).
6. **`qa-implementer` (sonnet).** Pruebas de §6: integración, RBAC por endpoint (C20), E2E. Decisión que espera: D2-D4 para los casos RBAC; P2, P3 y P5 para casos de módulo, período y límites; D7 para el caso de escaneo. Regresión en `tests/regression/` (L15, L16, L17, L32). Cambiar credenciales de `tests/e2e/run-e2e.sh` a valores generados por corrida (L32).
7. **`test-runner` (haiku).** Decisión que espera: ninguna. Build, tests y `trivy` (dockerizado); resultados reales, sin resumir lo no ejecutado.
8. **`security-qa-reviewer` (opus).** Decisión que espera: D1, D2, D7 y D9 tomadas para dictaminar. Dictamen `APROBADO` o no. Después, **`docs-scribe`:** cierre en `CHANGELOG.md`, `STATE.md` y `RESULTADOS_QA.md`.

Importar el zip histórico queda fuera de esta fase.

---

## 8. Criterios de aceptación

Se derivan de §6; no hay métricas inventadas.
- Solo se ejecutan las transiciones de §1.1; cada transición inválida responde 409 y no cambia el estado. `approved -> draft` responde 409 (C2).
- El actor que creó, editó o envió una versión no puede aprobarla ni publicarla (L01, D2). Con la alternativa de tres personas, quien aprobó tampoco puede publicar.
- `nueva-version` con trabajo abierto responde 409 (C3).
- Corregir una publicada no cambia la ficha pública hasta publicar la nueva versión (L03, L04).
- Un `PUT` o una transición con `versionEsperada` distinta responde 409 (L06); un `PUT` de módulo con token viejo responde 409 (C14).
- Dos publicar simultáneos: uno responde 409 (C15).
- `publicaciones_revisiones` rechaza UPDATE, DELETE y TRUNCATE (L05).
- Un CSV con CEDULA o CORREO ELECTRONICO no puede publicarse con esas columnas (L07, C9).
- Una descarga por URL de un archivo de otra ficha responde 404 (C7).
- Los bytes descargados coinciden con el `sha256` guardado.
- Ninguna carga o mutación sin CSRF prospera (400).
- Un `403` no saca al usuario del formulario; un `409` muestra su motivo (L28).
- Cada endpoint de §2.1 tiene su prueba RBAC en la matriz de §6 (C20).
- Build, tests y `trivy` tienen resultados reales registrados en `docs/RESULTADOS_QA.md`. Sin evidencia, el criterio no se cumple.

---

## 9. Supuestos provisorios

Todas las filas están marcadas como **PROVISORIO — revisar**.

| Supuesto | Valor provisorio | Dónde se usa | Estado |
|---|---|---|---|
| Marca y paleta | Neutral actual, sin logo | `web/src/styles.css`; futuro `docs/DESIGN_SYSTEM.md` | PROVISORIO — revisar |
| Permisos | Mapa actual, más L01, L02 y L13 si se aprueban | `MapaPermisos.cs`, `Permisos.cs`, `permisos.ts` | PROVISORIO — revisar |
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
| Lista mínima de columnas sensibles | CEDULA y CORREO ELECTRONICO, sin acentos ni mayúsculas, hasta cerrar P4 | §1.3, C9 | PROVISORIO — revisar |
| Nombre del evento de descarga admin | `archivo_descarga_admin` | §4, C16 | PROVISORIO — revisar |

---

## 10. Fallos y lagunas detectadas

Filas L01-L32 de la lista del arquitecto, sin cambios. Filas R-C1 a R-C22 de la revisión del plan (las filas de "Gravedad" de la revisión no traen grado; se marca "rev.").

| ID | Grav. | Problema | Tratamiento en este plan | Estado |
|---|---|---|---|---|
| L01 | alta | Quien tiene `write` + `approve` aprueba lo propio | §1.1, §2.1, §6 | RECOMENDADO — espera decisión de Dalvi (D2) |
| L02 | alta | Publicar usa `approve`; no existe `publish` | §1.1, §2.1 | RECOMENDADO — espera decisión de Dalvi (D3) |
| L03 | alta | Lo publicado no se puede corregir | §1, §1.1, §2.1 (`nueva-version`) | Incorporado |
| L04 | alta | Archivos y módulos cuelgan de la publicación; revisión sin contenido | §1 (snapshot), §1.1 | Incorporado |
| L05 | alta | "Append-only" sin garantía técnica | §1, §6 | Incorporado |
| L06 | alta | Sin control de concurrencia | §2.1, §2.3, §8 | Incorporado |
| L07 | alta | Permite publicar CSV con CEDULA y CORREO | §1.3, §2.1 | RECOMENDADO — espera decisión de Dalvi (D1) |
| L08 | alta | Adjuntar cualquier `archivoId`, incluso privado ajeno | §1.3, §2.1, §6 | Incorporado |
| L09 | alta | Exige magic bytes a CSV | §1.3 | Incorporado |
| L10 | media | Sin control de inyección de fórmulas | §1.3 | Incorporado |
| L11 | media | Solo UTF-8; codificación real sin verificar; 10 nombres rotos en el zip | §1.3, §2.1 | Incorporado (codificación sin verificar) |
| L12 | media | XLS OLE2 ambiguo; faltan ZIP bomb, macros, ocultas y antimalware | §1.3 | Incorporado; antimalware: RECOMENDADO — espera decisión de Dalvi (D7) |
| L13 | alta | Responsable de área ve y edita todo | §1.3, §6 (RBAC) | RECOMENDADO — espera decisión de Dalvi (D4) |
| L14 | alta | Sin volumen privado; la API perdería archivos al recrearse | §1.3, §5, §6 | Incorporado |
| L15 | alta | nginx con límite de 1 MB | §1.3, §5, §6 | Incorporado |
| L16 | alta | Carga multipart puede fallar por antiforgery (sin verificar en ejecución) | §2.3, §5, §6 | Incorporado |
| L17 | media | Handlers de Brighter solo se registran desde Security | §5, §7 | Incorporado |
| L18 | media | Faltan acciones de auditoría; cambio y auditoría separados | §4 | Incorporado |
| L19 | media | Faltan `resumen`, referencia, `creado_por`, `aprobado_por`, procedencia | §1 | Incorporado (procedencia: P10) |
| L20 | media | `ruta_relativa` sin nombre aleatorio; se pierde el segundo nombre | §1, §1.3 | Incorporado |
| L21 | media | Oculto confundido con archivado | §1, §2.2 | Incorporado |
| L22 | media | Archivar lo publicado da 404 y rompe el enlace | §1.1, §3 | RECOMENDADO — espera decisión de Dalvi (D5) |
| L23 | media | Período sin reglas de rango | §1.2 | Incorporado (anual y eventual: P3) |
| L24 | media | Motivo de publicación opcional | §1.1, §2.1 | RECOMENDADO — espera decisión de Dalvi (D2) |
| L25 | media | Búsqueda sin índices ni acentos | §2.2, §5, §7 | Incorporado |
| L26 | media | Búsqueda y descarga públicas sin límite | §2.2, §5 | Incorporado (valores: P5) |
| L27 | media | Prefijo y verbos distintos a PMP | §2.2 | RECOMENDADO — espera decisión de Dalvi (D6) |
| L28 | baja | Faltan vista previa y permisos en el front; 403 saca del formulario | §2.3, §3 | Incorporado |
| L29 | baja | STATE dice Fase 2 cerrada y pausada | §7 tarea 1 | Aplicado en `docs/STATE.md` (2026-12-15) |
| L30 | baja | BACKLOG con Ola 1 "Pendiente"; falta W1-05 | §7 tarea 1 | Aplicado en `docs/BACKLOG.md` (2026-12-15) |
| L31 | baja | Brighter: un plan lo adopta y otro lo marca contradicción | §9 | Incorporado (PROVISORIO); PMP y PLAN_FASE_2 pendientes |
| L32 | baja | Contraseñas por defecto en git | §5, §6, §7 | Incorporado (tarea de QA) |
| R-C1 | rev. | Sin regla de salida de `archived`; sin desarchivado | §1.1; D9a | RECOMENDADO — espera decisión de Dalvi (D9) |
| R-C2 | rev. | `approved -> draft` no explícito | §1.1 (fila de `approved -> draft`); §6 | Incorporado |
| R-C3 | rev. | `nueva-version` con trabajo abierto no definido | §1, §1.1, §6 | Incorporado |
| R-C4 | rev. | Archivar no dice qué pasa con la versión de trabajo | §1.1 (congela y registra); D9b | RECOMENDADO — espera decisión de Dalvi (D9) |
| R-C5 | rev. | Sin camino de retiro de emergencia | §1.1 (`retirar-emergencia`), §2.1; D9c | RECOMENDADO — espera decisión de Dalvi (D9) |
| R-C6 | rev. | Vista previa y lecturas sin control por ficha | §2.1 (vista previa); D4 | RECOMENDADO — espera decisión de Dalvi (D4) |
| R-C7 | rev. | Descarga admin y pública por ID sin pertenencia | §2.1, §2.2, §6 | Incorporado |
| R-C8 | rev. | Vista previa expone columnas en pantalla y puede ir a logs | §1.3, §2.1, §4 | Incorporado |
| R-C9 | rev. | Lista de columnas sensibles abierta | §1.3, §6, §9 (provisoria); P4 | Incorporado (provisoria) |
| R-C10 | rev. | `publicar` con D3 pendiente; control de dos pasos débil | §1.1, §7 tarea 3c | RECOMENDADO — espera decisión de Dalvi (D3) |
| R-C11 | rev. | Regla de dos personas no aplica a publicar | §1.1, §2.1, §6 | RECOMENDADO — espera decisión de Dalvi (D2) |
| R-C12 | rev. | Dedup por sha256 puede devolver privado como público | §1.3, §6; D1 | RECOMENDADO — espera decisión de Dalvi (D1); P1 remite a D1 |
| R-C13 | rev. | Derivada sin validación de `archivo_origen_id` | §1.1, §2.1, §6 | Incorporado |
| R-C14 | rev. | Módulos y archivos sin token de concurrencia | §1, §2.1, §9 | Incorporado |
| R-C15 | rev. | Carrera en dos publicar simultáneos | §1.1, §2.1, §6 | Incorporado |
| R-C16 | rev. | Auditoría sin descargas admin ni derivación | §4 | Incorporado |
| R-C17 | rev. | Orden de tareas con D1-D4 antes de migración | §7 (tarea 3 dividida) | Incorporado |
| R-C18 | rev. | Reglas sin prueba | §6, §8 | Incorporado |
| R-C19 | rev. | Revisiones sin endpoint explícito | Ya cubierta: §2.1 línea de `GET /publicaciones/{id}` (historial con motivos) | Ya cubierta |
| R-C20 | rev. | Endpoints sin fila de prueba RBAC | §2.1 (columna "Prueba RBAC") | Incorporado |
| R-C21 | rev. | Pruebas sin indicar datos ficticios | §6 (encabezado) | Ya cubierta |
| R-C22 | rev. | Tareas arrancan con recomendaciones como hecho | §7 (decisión por tarea) | Incorporado |

---

## 11. Preguntas abiertas y decisiones de Dalvi

Todas las decisiones siguen en `RECOMENDADO — espera decisión de Dalvi`. Ninguna está resuelta.

### 11.1 Decisiones (con recomendación)
- **D1 (L07, R-C12):** cédula, correo y deduplicación.
  - Recomendado: original privado y CSV público derivado sin esas columnas, hasta tener revisión legal (sin verificar).
  - Ampliación: la dedup por `sha256` no cruza visibilidad. Recomendación: no cruzar nunca. Cierra P1 en el sentido de la recomendación; P1 remite a D1.
- **D2 (L01, L24, R-C11):** regla de dos personas.
  - Recomendado: quien creó, editó o envió una versión no la aprueba ni la publica. Quien aprobó sí puede publicar. La regla aplica a `aprobar` y a `publicar`. La excepción solo se habilita por P8.
  - Alternativa más estricta: tres personas (quien creó, editó o envió; quien aprobó; quien publica deben ser distintos).
  - Motivo obligatorio al publicar (L24).
- **D3 (L02, R-C10):** permiso de publicar.
  - Recomendado: permiso `publications.publish` separado, dado solo a los dos roles administradores por ahora.
  - Ampliación: publicar deja de exigir `publications.approve` solo. Recomendación: implementar el permiso configurable en un único punto de cambio.
- **D4 (L13, R-C6):** responsable de área.
  - Recomendado: en Fase 3 limita a lo propio no solo la edición, sino también la lectura, la vista previa y la descarga admin. Restringir a fichas y archivos propios; el rol global ve todo.
- **D5 (L22):** fichas retiradas. Recomendado: ficha con aviso y sin descarga.
- **D6 (L27):** rutas. Recomendado: mantener `/api`, como en Fase 2.
- **D7 (L12):** antimalware. Recomendado: dejar `scan_status` ahora y exigir escáner antes de producción. Herramienta y licencia sin verificar.
- **D8:** nómina real para cerrar la fase (PMP:271, BACKLOG:85). Recomendado: desarrollar con datos ficticios y que el municipio autorice una nómina por escrito.
- **D9 (R-C1, R-C4, R-C5):** ciclo de vida del archivado.
  - (a) `archived` terminal, o con desarchivado (permiso y motivo). Recomendado: terminal.
  - (b) Al archivar, la versión de trabajo queda congelada y registrada. Recomendado.
  - (c) Retiro de emergencia por quien no tiene `publications.approve` (por ejemplo, datos personales publicados). Recomendado: permiso `publications.retire`, motivo y auditoría, para dos roles admin.

### 11.2 Preguntas que faltan datos o se contradicen
- **P1:** deduplicación por `sha256` y visibilidad. El borrador exige unicidad global (B:11). Remite a D1: no implementar deduplicación entre visibilidades hasta que D1 se decida.
- **P2:** módulo archivado con fichas asociadas. ¿La ficha pierde el módulo, se bloquea el archivado o se reasigna?
- **P3:** reglas de período para `anual` y `eventual`. ¿`numero_periodo` es obligatorio, NULL o no aplica? L23 solo fija los otros tipos.
- **P4:** lista completa de columnas sensibles y criterio de coincidencia. Hoy hay una lista mínima provisoria (C9): CEDULA y CORREO ELECTRONICO, tomada de la lectura del arquitecto (sin verificar).
- **P5:** límites de peticiones para búsqueda y descarga pública (L26): número de peticiones y ventana. No constan en las fuentes; no se inventan.
- **P6:** ¿la ficha pública muestra historial de versiones (número y fecha de publicación)? Sin actores.
- **P7:** texto público del aviso de retirada (D5) y quién lo aprueba.
- **P8:** excepción de autoaprobación (D2): quién la habilita, dónde se configura y si requiere permiso propio.
- **P9:** escáner antimalware (D7): herramienta y licencia, verificadas contra la política MIT/Apache-2.0 de AGENTS.md §4. Sin verificar.
- **P10:** `procedencia` y `referencia`: ¿obligatorias u opcionales? No constan en las fuentes.
- **P11:** hojas ocultas en XLS y XLSX (L12): ¿rechazar el archivo o aceptarlo con aviso? El borrador y las fuentes no lo fijan.
