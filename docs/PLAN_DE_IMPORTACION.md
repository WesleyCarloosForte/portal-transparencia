# Plan de importación histórica — `TransparenciaPuertoAdela`

Basado en el plan detallado §6 y la skill `public-records-crawler`. Este documento cubre **solo el spike de Orden 001** (inventario de metadatos de una página) y fija las aprobaciones necesarias para avanzar. No autoriza descargas masivas, importación ni publicación.

---

## 1. Alcance autorizado del spike (OR1-04)

| Parámetro | Valor |
|---|---|
| Dominio permitido (allowlist) | **Únicamente** `puertoadela.gov.py` (coincidencia exacta de host; subdominios **no** incluidos salvo aprobación) |
| Esquema | `https` (redirección `http→https` del mismo host aceptada) |
| Página semilla | **Una sola:** `https://puertoadela.gov.py/fonacide-2024/` (figura en el plan §6.1 y en sus referencias). Su existencia y respuesta actual **se verificarán en la corrida**; no se asume que esté accesible. |
| Profundidad | 0: se analiza la página semilla y se registran sus enlaces; **no** se rastrean las páginas enlazadas. |
| Operaciones sobre enlaces | `HEAD` para metadatos; `GET` limitado (solo encabezados / corte por tamaño máximo) si el servidor no admite `HEAD`. **No se guardan cuerpos de archivos.** |
| Dónde se corre | El sitio no es accesible desde el entorno cloud (ver `docs/STATE.md`). Pruebas automatizadas: contra un servidor HTTP **local** de prueba. Corrida real: en la máquina del dueño, registrada en `docs/RESULTADOS_QA.md` solo si efectivamente se ejecuta. |

## 2. Reglas obligatorias

1. **robots.txt:** se descarga `https://puertoadela.gov.py/robots.txt` antes de cualquier otra petición y se respeta para el User-Agent usado. Si no se puede obtener: registrar el error y **detenerse** (comportamiento conservador; cambiar solo con aprobación).
2. **User-Agent identificable:** `TransparenciaPuertoAdela-Inventario/<versión> (+contacto: PENDIENTE)`. El contacto institucional lo define el dueño; no se inventa.
3. **Concurrencia:** 1 petición a la vez.
4. **Pausa:** ≥ 2 s entre peticiones (configurable solo hacia arriba sin aprobación). Respetar `Crawl-delay` si es mayor.
5. **Timeout:** por petición, configurable (valor por defecto propuesto: 15 s de conexión+respuesta).
6. **Tamaño máximo:** de la página semilla y de cualquier cuerpo leído, configurable (valor por defecto propuesto: 5 MiB); si se supera se corta y se registra `error`.
7. **Allowlist estricta:** enlaces a otros hosts se **registran** en el manifiesto con `error = "fuera_de_allowlist"` pero **no se solicitan**.
8. **Anti-SSRF:** resolver DNS y **bloquear** destinos en rangos privados, loopback, link-local, multicast, no enrutables y equivalentes IPv6 (`10/8`, `172.16/12`, `192.168/16`, `127/8`, `169.254/16`, `0/8`, `100.64/10`, `::1`, `fc00::/7`, `fe80::/10`, IPv4 mapeadas). La validación se repite **en cada salto de redirección** (redirecciones seguidas manualmente, máximo propuesto: 5) y sobre la IP efectivamente conectada.
9. **Errores 403/429 o controles anti-bot:** registrar y **detener**; no reintentar agresivamente ni evadir (sin rotar User-Agent, IP, ni resolver CAPTCHA).
10. **Sin autenticación:** no se usan cookies de sesión, credenciales ni paneles.
11. **Normalización de URL:** esquema/host en minúsculas, sin fragmento, puerto por defecto eliminado; la URL original también se conserva.
12. **Bitácora:** registro estructurado (JSON) de cada petición: URL, método, estado, duración; sin contenido de archivos.

## 3. Qué NO se hace en el spike

- No se descargan archivos (PDF, XLS, etc.) ni se calcula SHA-256 de contenidos.
- No se rastrean otras páginas, sitemap ni paginación.
- No se escribe en la base de datos ni se crea ningún lote de importación.
- No se publica nada ni se copian archivos al repositorio. Los manifiestos generados por corridas reales **no** se versionan sin revisión (posibles datos personales en nombres/textos de enlaces).
- No se accede a dominios distintos de `puertoadela.gov.py` ni a IPs internas.
- No se infiere ley, período ni fecha de publicación: el spike solo registra lo observado.

## 4. Formato del manifiesto del spike

Archivos de salida: `manifest.jsonl` (un objeto JSON por línea) y `manifest.csv` (mismas columnas, UTF-8, encabezado). Un registro por enlace encontrado, **incluso si falla**. Ausencias = `null` (JSONL) / celda vacía (CSV); nunca se rellenan con valores supuestos.

| Campo | Tipo | Descripción |
|---|---|---|
| `source_page` | string | URL de la página semilla analizada. |
| `link_url` | string | URL del enlace tal como figura (resuelta a absoluta). |
| `final_url` | string\|null | URL tras redirecciones permitidas; `null` si no se solicitó o falló. |
| `link_text` | string\|null | Texto visible del enlace (espacios normalizados). |
| `context` | string\|null | Sección/encabezado más cercano en la página (p. ej. último `h1–h4` previo). |
| `http_status` | int\|null | Estado HTTP final. |
| `content_type` | string\|null | `Content-Type` **declarado** por el servidor (no verificado). |
| `content_length` | int\|null | `Content-Length` declarado, en bytes. |
| `filename` | string\|null | Nombre de archivo desde `Content-Disposition` o último segmento de la ruta. |
| `discovered_at` | string | Instante UTC ISO 8601 (`2026-…Z`) en que se registró el enlace. |
| `error` | string\|null | Código de error: `fuera_de_allowlist`, `ssrf_bloqueado`, `robots_denegado`, `timeout`, `tamano_excedido`, `http_error`, `demasiadas_redirecciones`, `esquema_no_permitido`, etc. |
| `duplicate_of` | string\|null | `link_url` normalizada del primer registro idéntico (mismo enlace normalizado); `null` si es el primero. |

**Correspondencia con el manifiesto completo del plan §6.2 (fase 5):** `source_page`→`source_page_url`, `link_url`→`file_source_url`, `link_text`/`context`→`context_title`/`source_section`, `content_type`→`mime_type` (declarado; el real se verifica al descargar), `content_length`→`size_bytes`, `filename`→`original_filename`, `error`→`error_code`. Campos del plan que el spike deja fuera por no descargar ni clasificar: `sha256`, `downloaded_at`, `law_code`, `law_subsection`, `period_*`, `source_publication_date`, `classification_confidence`, `review_status`, `file_path`.

## 5. Pruebas exigidas al spike (OR1-05)

Con servidor HTTP local de prueba (sin red externa): allowlist (host ajeno no solicitado), SSRF (IP privada/loopback/link-local, también vía redirección desde un host permitido), robots.txt denegado, duplicados (`duplicate_of`), pausa ≥ 2 s y concurrencia 1 (medidas), timeout y tamaño máximo. Para probar allowlist/SSRF de forma local, la herramienta debe permitir inyectar el resolvedor DNS y la allowlist solo en modo prueba.

## 6. Ubicación

Código en `tools/importer/` y pruebas según `docs/ARCHITECTURE_MAP.md` §4. Lenguaje: PENDIENTE de decisión del Jefe.

## 7. Aprobaciones requeridas antes de ampliar

| Paso | Requisito previo |
|---|---|
| Inventario de todas las semillas del plan §6.1 (W3-01) | Spike `APROBADO` por `security-qa-reviewer` + aprobación escrita del dueño del método y alcance. |
| Descarga de archivos (W3-02) | Aprobación del **responsable institucional** del método, alcance y **revisión de privacidad**; consulta previa sobre exportación oficial/backup legítimo (preferible al rastreo). |
| Importación a staging/BD (W3-04) | Lote con dry-run y reconciliación revisados. |
| Publicación de material histórico (W3-06) | Control UTA/legal por lote; aprobación humana registrada (quién y cuándo). |

Nunca se declarará recuperado el 100 % sin reconciliación auditable.
