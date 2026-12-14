# PLAN MAESTRO — PORTAL DE TRANSPARENCIA DE LA MUNICIPALIDAD DE PUERTO ADELA

**Edición:** 1.0 — 14 de diciembre de 2026  
**Estado:** documento de dirección técnica y ejecución; no implica que el software ya esté desarrollado.  
**Destino:** Claude Code, Antigravity y equipo técnico municipal.  
**Punto de partida:** `Prompt_Portal_Transparencia_Puerto_Adela.md`, preparado el 09/11/2026.  
**Objetivo central:** construir un portal institucional moderno, accesible, seguro, auditable y administrable, con recuperación ordenada de toda la documentación pública histórica del portal anterior.

> **Instrucción principal a Claude:** Lee primero este plan y el repositorio existente. No reescribas ni borres trabajo funcional. Audita el estado actual; propone un backlog verificable; implementa en incrementos pequeños y ejecuta pruebas reales. Los documentos recuperados se importan primero a un entorno de revisión: **no publiques masivamente archivos importados sin aprobación humana de quien tenga competencia institucional**. Nunca inventes documentos, fechas, cumplimiento normativo ni resultados de pruebas.

---

## 1. Propósito, principios y decisiones iniciales

La prioridad es la experiencia del ciudadano: consultar por tema, ley, año y período, leer y descargar documentos oficiales desde un celular sin conocer los códigos legales. Para los funcionarios, una sola persona autorizada debe poder crear módulos, cargar archivos y publicar sin pedir despliegues al programador. El sistema conservará los antecedentes de otras gestiones como archivo histórico, separados visualmente del contenido institucional vigente, **sin modificar sus documentos originales**.

**Principios no negociables:** institución por encima de campaña política; veracidad y procedencia; accesibilidad; mínima exposición de datos personales; preservación de documentos; trazabilidad editorial; SEO y rutas estables; simplicidad operativa; seguridad desde el diseño; no duplicación de archivos; formatos abiertos cuando existan; respaldo restaurable; no dependencia de un proveedor para exportar datos.

**Alcance de la primera entrega operativa:** portada; buscador; ley 5189/2014; ley 5282/2014; nóminas; rendiciones FONACIDE y CGR; documentos/ordenanzas/resoluciones; MECIP; UTA; noticias/avisos; panel; importador histórico; registro de auditoría; preservación de vínculos. Módulos extra como obras públicas, contrataciones y proyectos se crean desde el panel y pueden permanecer ocultos hasta contar con contenido verificado.

**Fuera del primer alcance:** mesa de entrada ciudadana propia, buzón de denuncias, gestión de expedientes, firma electrónica de actos, IA autónoma que publique, integración bidireccional con DNCP/SICCA/MEF o sustitución del portal nacional de solicitudes. Incluir enlaces a plataformas oficiales, sin simular trámites que no existen.

---

## 2. Marco normativo y validación de cumplimiento

**Marco de revisión principal** (confirmar textos consolidados y obligaciones específicas con asesoría jurídica/UTA antes de publicar):

| Norma / referencia | Implicancia para producto |
|---|---|
| Ley N.º 5189/2014 | Estructura documental para información sobre uso de recursos, remuneraciones y retribuciones. Respetar requisitos vigentes y periodicidad aplicable. |
| Ley N.º 5282/2014 | Transparencia activa y derecho de acceso a información pública; navegación por secciones y vínculo al portal nacional. |
| Decreto N.º 4064/2015 | Reglamentación de la Ley 5282; revisión de actualización y acceso comprensible. |
| Ley N.º 7389/2024 y lineamientos de CGR/UTA | Soportar documentos e informes de integridad y transparencia institucional según obligaciones vigentes. |
| Ley N.º 7445/2025 | Evaluar con RR. HH. y legal su incidencia sobre información del servicio civil, nóminas y publicación de datos. |
| Normativa de protección de datos personales, archivo y gestión documental vigente | Minimización y revisión de información no publicable; tratamiento específico de datos sensibles y de menores. |
| WCAG 2.2 AA y OWASP ASVS 5.0 | Objetivos técnicos de accesibilidad y verificación de seguridad; no asumir que son automáticamente obligaciones legales locales. |

**Entregable legal antes de producción:** matriz `docs/MATRIZ_CUMPLIMIENTO.md` con campo `norma`, `artículo`, `información exigida`, `periodicidad/plazo verificado`, `unidad responsable`, `ubicación portal`, `evidencia`, `estado`, `fuente oficial` y `fecha revisión`. Un operador **no debe marcar “cumple”** únicamente porque existe una sección vacía. Períodos faltantes deben aparecer como **no disponible / pendiente de verificación**, nunca como publicados.

**Fuentes de comprobación:** `https://www.bacn.gov.py/`, `https://informacionpublica.paraguay.gov.py/`, `https://puertoadela.gov.py/ley-5189-2014/`, `https://puertoadela.gov.py/ley-5282-2014/`, `https://puertoadela.gov.py/uta/`.

---

## 3. Identidad visual institucional y experiencia de usuario

### 3.1 Posicionamiento

**Nombre público:** Municipalidad de Puerto Adela.  
**Nombre funcional del módulo:** Portal de Transparencia y Acceso a la Información Pública.  
**Texto de portada sugerido:** «Información pública clara, organizada y accesible».  
**Criterio de marca:** usar el escudo/logotipo municipal oficial entregado por la institución. Evitar crear escudos inventados. Si se solicita un segundo identificador de gestión, mantener subordinado, claramente separado y sujeto a aprobación municipal. No transformar el portal en una página de campaña ni destacar colores partidarios.

### 3.2 Paleta propuesta (pendiente de validación de marca)

| Token | Color | Hex | Uso |
|---|---|---|---|
| `--brand-navy` | Azul institucional profundo | `#112D43` | Cabecera, pie, títulos destacados |
| `--brand-blue` | Azul público | `#185B7B` | Navegación y acciones principales |
| `--brand-teal` | Verde azulado sobrio | `#0E6B62` | Acciones secundarias, acentos |
| `--brand-gold` | Oro discreto | `#A88140` | Detalles, filetes y señalética puntual (no texto pequeño en blanco) |
| `--surface` | Blanco | `#FFFFFF` | Tarjetas y contenido |
| `--background` | Blanco humo | `#F4F7F9` | Fondo general |
| `--border` | Gris piedra | `#DCE4E9` | Divisores, bordes |
| `--text` | Azul pizarra | `#223445` | Texto principal |
| `--muted` | Gris profundo | `#526575` | Ayuda, metadatos |
| `--success` | Verde estado | `#166534` | Publicación exitosa |
| `--danger` | Rojo estado | `#B42318` | Errores y alertas |

La combinación de colores final debe superar pruebas WCAG AA para cada tamaño de texto y estado; no dar por contrastada una combinación sin medirla. Evitar usar solo color para indicar estados.

**Tipografía recomendada:** `Inter` o `Source Sans 3` para interfaz; fuentes web con carga eficiente y alternativas del sistema. Tamaños base 16 px, interlineado 1.5, escala clara de encabezados; botones/tarjetas táctiles accesibles.

**Estética:** institucional moderna, sobria, limpia, sin exceso de degradados/sombras/íconos decorativos, sin carruseles automáticos. Cabecera con logo, buscador, acceso directo a Transparencia, Noticias y Contacto institucional cuando exista información verificable; pie con enlace al portal nacional, datos institucionales validados, políticas de privacidad y accesibilidad. En móvil, búsqueda y acceso a documentos arriba de todo.

### 3.3 Pantallas mínimas

1. **Inicio:** hero breve institucional + buscador, tarjetas de acceso a Ley 5189, Ley 5282, Nóminas, FONACIDE, Resoluciones, Noticias, publicaciones recientes y enlace a Solicitar Información.
2. **Índice de transparencia:** navegación por obligación legal y por tema ciudadano; filtros año, tipo, área, palabra clave.
3. **Módulo documental:** título, descripción simple, controles año/período, tabla en escritorio y tarjetas en móvil. Mostrar nombre humano, período informado, fecha real de publicación, tipo y tamaño, botones «Ver» y «Descargar».
4. **Ficha estable de documento:** identificador, fuente, dependencia, fechas separadas, versión, historial de correcciones cuando sea público, archivos, apartados donde se encuentra y enlaces relacionados.
5. **Noticias:** fecha, categoría, editor responsable, texto, adjuntos y archivo histórico por año; distinguir claramente el contenido histórico.
6. **Panel administrativo:** tablero de pendientes y cargas recientes; botones «Nuevo módulo» y «Nueva publicación»; agenda de vencimientos de obligaciones como ayuda interna (sin inventar plazos).
7. **Importaciones:** lotes, archivos hallados, descargados, repetidos, fallidos, pendientes de clasificación, revisados, aprobados y publicados.
8. **Auditoría y estado técnico:** accesible solo para perfiles autorizados, con filtros y exportación.

### 3.4 Diseño del sistema

Componentes reutilizables: `InstitutionalHeader`, `PrimaryNavigation`, `SectionIndex`, `DocumentFilters`, `DocumentTable`, `DocumentCard`, `FileActions`, `PublicationDetails`, `HistoricalNotice`, `EmptyState`, `StatusChip`, `YearSelector`, `PeriodSelector`, `UploadDropzone`, `ImportBatchSummary`, `AuditTimeline`, `ConfirmDialog`. Estados: carga/esqueleto, vacío, error, sin permisos, borrador, publicado, archivado y documento pendiente. No mostrar enlaces de descarga si no se ha comprobado el archivo.

Objetivos verificables: móvil 360 px sin desplazamiento horizontal; teclado completo; etiquetas accesibles, navegación semántica; enfoque visible; lector de pantalla; WCAG 2.2 AA; LCP de página inicial y listados ≤ 2.5 s como objetivo de medición en condiciones definidas (no garantía), paginación de resultados y carga diferida de adjuntos.

---

## 4. Arquitectura técnica propuesta

**Elección recomendada:** monolito modular y despliegue sencillo al inicio, sin microservicios prematuros.

| Capa | Tecnología | Decisión |
|---|---|---|
| Frontend público/admin | **Angular 22** estable y soportado, TypeScript estricto, Angular CDK / biblioteca de componentes accesible | Rutas lazy, diseño responsive, formularios validados, renderizado amigable a indexación según necesidad. |
| API | **ASP.NET Core .NET 10 LTS** | API REST OpenAPI, versionado `/api/v1`, manejo uniforme de errores, modularidad. |
| Persistencia | PostgreSQL soportado + EF Core / Npgsql | Migraciones, transacciones, índices por búsqueda, permisos por recurso. |
| Archivos | Almacenamiento compatible S3 o volumen privado persistente (MVP) | Archivos fuera del directorio web; referencias y hashes en BD; descarga autorizada desde API. |
| Trabajos largos | BackgroundService con cola persistente en BD (MVP) | Importación asíncrona y reintentos controlados; cola desacoplada si el volumen lo exige. |
| Caché | Caché HTTP controlada; Redis opcional en escala | Invalidar al publicar/corregir. Nunca cachear borradores públicos. |
| Infraestructura | Docker Compose en local/staging; Linux + TLS/reverse proxy en producción | Entradas de entorno, backup y rollback; CI/CD con aprobaciones. |
| Observabilidad | logs estructurados, métricas, health checks, alertas | Sin secretos ni datos innecesarios en logs. |
| Búsqueda | PostgreSQL full-text y trigram al inicio | Texto indexado de títulos/descripciones y, si es lícito/seguro, contenido extraído de PDF. |

Angular 22 y .NET 10 fueron verificados como líneas soportadas a 14/12/2026. Si el repositorio existente ya tiene una versión soportada y migrarla demora el primer resultado, justificar conservar temporalmente la versión y programar actualización. **Antes de crear código, inspeccionar el repositorio actual.**

**Módulos backend:** Identity & RBAC; Organization; Navigation; Publications; Documents; Storage; Import; LegalCatalog; News; Audit; Search; Notifications (internas); Settings. Separar `Domain`, `Application`, `Infrastructure`, `Api` únicamente cuando aporte claridad; evitar capas vacías y abstracciones genéricas sin uso.

**Rutas públicas sugeridas:** `/`, `/transparencia`, `/transparencia/ley-5189`, `/transparencia/ley-5282`, `/nominas`, `/rendiciones/fonacide`, `/rendiciones/cgr`, `/documentos`, `/noticias`, `/publicaciones/{slug}-{id}`. Panel `/admin`, siempre autenticado. Los slugs y categorías deben ser datos configurables en BD, no condicionales codificados por ley.

**API mínima:** `GET /api/v1/public/modules`, `GET /api/v1/public/publications`, `GET /api/v1/public/publications/{id}`, `GET /api/v1/public/files/{id}/download`; `POST/PATCH /api/v1/admin/modules`, `POST/PATCH /api/v1/admin/publications`, `POST /api/v1/admin/publications/{id}/publish`, `POST /api/v1/admin/import-batches`, `POST /api/v1/admin/import-batches/{id}/validate`, `POST /api/v1/admin/import-batches/{id}/approve`, `GET /api/v1/admin/audit`. Validar contrato, errores, paginación y autorización.

**Autenticación:** ASP.NET Core Identity o equivalente maduro, contraseñas seguras, MFA preferente para editores y obligatorio para administradores en producción, cookies seguras HTTP-only con protección CSRF para panel web, sesiones con caducidad, limitación de intentos y cierre administrativo. No guardar tokens persistentes en localStorage. Permisos y estado de publicación verificados **en servidor**, no solo por Angular.

---

## 5. Modelo de datos y reglas de negocio

Tablas/entidades conceptuales (Claude debe diseñar migraciones e índices reales y documentar decisiones):

- `users`, `roles`, `permissions`, `user_role`, `role_permission`.
- `modules` (`id`, `parent_id`, `name`, `slug`, `kind`, `menu_order`, `visible`, `archived_at`, `legal_section_id`). Evitar ciclos y colisión de rutas.
- `legal_requirements` (`code`, `law`, `section`, `description`, `periodicity_rule`, `responsible_department`, `verified_at`, `reference_url`).
- `publications` (`id`, `title`, `summary`, `status`, `document_date`, `publication_date`, `period_kind`, `period_year`, `period_number`, `reference_number`, `reference_year`, `department`, `created_by`, `approved_by`, `provenance`, `version`, timestamps). Fechas desconocidas permanecen NULL; no confundir fecha del acto, período informado, captura y publicación.
- `publication_modules` (relación muchos-a-muchos) para que una nómina se encuentre desde varias leyes con **una ficha única**.
- `files` (`id`, `sha256`, `original_name`, `mime_detected`, `bytes`, `storage_key`, `status`, `source_url`, `scan_status`, `created_at`). Mantener `original_name` y conservar evidencia del origen.
- `publication_files` (orden, archivo, versión lógica); `publication_revisions` (cambios, editor, fecha, motivo).
- `legacy_sources` (URL canónica, sección, estado HTTP, último rastreo, hash, etiqueta original, ruta nueva, error); `import_batches`, `import_items`, `import_events`, `redirect_mappings`.
- `news_posts`, `audit_events`, `settings`.

**Reglas:** las publicaciones tienen estados `draft -> in_review -> approved -> published -> archived` y rechazo/corrección explícitos. Un usuario puede preparar y publicar en entornos pequeños **solo si su rol lo permite**; conservar razón de publicación y auditoría. Una modificación documental crea una nueva revisión, no sobreescribe silenciosamente los bytes anteriores. Ocultar un menú **no borra** documentos ni rutas existentes. Archivar no equivale a borrar por política de retención. Un mismo archivo por hash puede referenciarse desde múltiples publicaciones sin duplicar almacenamiento.

**Métricas de gestión de contenido:** cobertura por ley/apartado/ejercicio/período, pendientes, documentos sin clasificar, documentos sin archivo, disponibilidad de enlaces, días desde última actualización, lista de tareas. Ningún indicador de cumplimiento legal debe calcularse con reglas inferidas: usar matriz validada.

---

## 6. Rescate del portal anterior y migración histórica — PRIORIDAD ALTA

**Origen a inspeccionar:** `https://puertoadela.gov.py/` y secciones públicas históricas. No asumir que todo está accesible ni que los resultados reflejan el estado actual de los archivos.

### 6.1 Inventario de fuentes

Empezar por un explorador en **modo solo lectura**, con límites de dominio y ritmo, respetando `robots.txt` y las restricciones del sitio; no realizar bypass de controles de acceso, WAF, CAPTCHA o autenticación, ni generar carga excesiva. Contemplar sitemap, navegación interna, años, páginas WordPress, vínculos de adjuntos, redirecciones y paginación.

Semillas iniciales verificadas/históricas:

```
https://puertoadela.gov.py/
https://puertoadela.gov.py/ley-5189-2014/
https://puertoadela.gov.py/ley-5282-2014/
https://puertoadela.gov.py/nominas/
https://puertoadela.gov.py/fonacide-2019/
https://puertoadela.gov.py/fonacide-2020/
https://puertoadela.gov.py/fonacide-2021/
https://puertoadela.gov.py/fonacide-2022/
https://puertoadela.gov.py/fonacide-2023/
https://puertoadela.gov.py/fonacide-2024/
https://puertoadela.gov.py/cgr/
https://puertoadela.gov.py/documentos/
https://puertoadela.gov.py/mecip/
https://puertoadela.gov.py/uta/
```

Extender a todas las páginas públicas encontradas y años nuevos. Capturar noticias, adjuntos y metadatos contextualizados. **No descargar/copiar bases de datos privadas** ni acceder a paneles sin autorización institucional. Si hay exportación oficial/backup legítimo, priorizarla frente a forzar el rastreo.

### 6.2 Pipeline de extracción (herramienta local independiente)

`DISCOVER -> CRAWL -> INVENTORY -> DOWNLOAD -> VERIFY -> CLASSIFY -> STAGE -> REVIEW -> IMPORT -> PUBLISH`

1. **Discover:** enumerar páginas y enlaces con URL normalizada, URL final, título, jerarquía, contexto, sección, fecha de rastreo, estado HTTP, `Content-Type` declarado y reglas `robots.txt`.
2. **Inventory:** guardar cada referencia en `manifest.jsonl` y `manifest.csv`, incluso si falla. Clasificar fuente/ejercicio/período/apartado mediante reglas configurables; marcar inferencias como `needs_review`.
3. **Download:** descargar por streaming, tamaño máximo configurable, timeouts y reintentos con backoff; encabezado User-Agent institucional identificable; concurrencia baja configurable; ETag/Last-Modified solo como optimización. Rechazos 403/429 o controles anti-bot => registrar y detener/reducir actividad, no evadir.
4. **Verify:** comprobar longitud, firma/MIME real, hash SHA-256, archivo abrible cuando posible y guardar estado. Nunca ejecutar documentos descargados. Antivirus/clasificación para adjuntos potencialmente peligrosos; conversión de oficina solo en ambiente aislado si se aprueba.
5. **Classify:** inferir ley, sección A–I/A–Q, FONACIDE por cuatrimestre, nóminas por mes y ejercicio; solicitar revisión cuando hay duda. Mantener nombre original y nombre descriptivo por separado.
6. **Stage:** guardar bytes originales inmutables en `imports/raw/{source-id}/{sha256}--{safe-original-name}`; guardar manifiestos y reportes; no modificar archivos originales ni reemplazar formatos.
7. **Review:** detectar duplicados por SHA-256, mismo enlace con cambio de contenido, archivos idénticos bajo varias páginas, datos personales no adecuados, fechas contradictorias, documentos incompletos y vínculos rotos.
8. **Import:** crear lote con previsualización en panel y prueba seca (`dry-run`); aplicar transacción para metadatos y referencias a almacenamiento; importación idempotente y reanudable.
9. **Publish:** publicar **solo** elementos aprobados; mantener fecha de publicación histórica si existe evidencia verificable; si no, diferenciar claramente «fecha original desconocida», `imported_at` y fecha de publicación nueva. Registrar quién aprobó y cuándo.

**Campos obligatorios del manifiesto por línea:** `source_page_url`, `file_source_url`, `final_url`, `context_title`, `original_filename`, `mime_type`, `size_bytes`, `sha256`, `http_status`, `discovered_at`, `downloaded_at`, `source_section`, `law_code`, `law_subsection`, `period_kind`, `period_year`, `period_value`, `source_publication_date`, `classification_confidence`, `review_status`, `file_path`, `error_code`. Ausencias expresadas como `null`, no rellenar con fechas actuales.

**Ejemplo mínimo de un registro** (datos ilustrativos, NO evidencia real):

```json
{
  "source_page_url": "https://puertoadela.gov.py/fonacide-2024/",
  "file_source_url": "https://puertoadela.gov.py/wp-content/uploads/EJEMPLO.pdf",
  "context_title": "Ejecución de egresos — primer cuatrimestre 2024",
  "original_filename": "EJEMPLO.pdf",
  "sha256": null,
  "downloaded_at": null,
  "period_kind": "cuatrimestre",
  "period_year": 2024,
  "period_value": 1,
  "review_status": "needs_review",
  "http_status": null,
  "file_path": null
}
```

**Reportes obligatorios:** `INVENTARIO.csv`, `DESCARGAS_EXITOSAS.csv`, `DUPLICADOS.csv`, `FALLIDOS.csv`, `CLASIFICACION_PENDIENTE.csv`, `ENLACES_HISTORICOS.csv`, `RECONCILIACION.md`; totales por categoría y fuente, `hashes.txt` (checksums), bitácora JSON estructurada. Incluir discrepancias entre cantidad de enlaces inventariados, archivos realmente descargados, bytes verificados, importados y publicados. Las métricas deben ser derivables y auditables.

**Criterios de idempotencia:** volver a ejecutar el lote no debe duplicar `files` por hash ni `publications` por identidad estable/clave de origen; permitir que el mismo PDF aparezca en apartados distintos mediante vínculos. Si un enlace cambia su contenido, crear nueva versión o revisión; nunca borrar evidencia previa silenciosamente.

**Plan de redirecciones:** inventariar rutas antiguas y mapear 301 a páginas/fichas nuevas si están verificadas; si el antiguo enlace es descarga directa, mantener el archivo accesible bajo el destino exacto cuando sea posible; evitar cadenas y bucles. Para enlaces faltantes, generar lista de restauración y aviso interno.

**Cumplimiento y privacidad:** datos publicados históricamente no equivalen automáticamente a autorización para cualquier tratamiento. Antes de republicación, revisar con UTA/legal información personal, firmas, documentos de identidad, domicilios, menores y retenciones aplicables. No falsear ni editar el archivo histórico; si requiere reserva, limitar acceso a copia pública y preservar original en custodia institucional, documentando la decisión.

**Si no se puede descargar:** jamás declarar que se recuperó el 100 %. Registrar URL, motivo y evidencia. Solicitar exportación municipal o copia de respaldo autorizada y reingestar con el mismo pipeline.

---

## 7. Administración y flujo editorial

**Roles por defecto:** superadministrador técnico (configuración, usuarios, recuperación), administrador institucional (módulos y aprobación), editor/publicador (borradores y publicación según autorización), responsable de área (carga/revisión por área), auditor/UTA (consulta de bitácoras y estados), visitante público (solo publicados). Separar permisos finos: `modules.create`, `modules.edit`, `publications.create`, `publications.review`, `publications.publish`, `publications.archive`, `imports.run`, `imports.approve`, `audit.view`, `users.manage`. Probar autorización del lado API para cada ruta y cada registro.

**Recorrido de una publicación:** crear módulo/apartado si falta -> cargar PDF/CSV/XLS/XLSX/imagen autorizada -> validar -> título descriptivo -> documento y número/año si corresponde -> período separado de fecha publicación -> vista previa -> revisión -> aprobación -> publicación -> aparición en buscador, leyes correspondientes y enlace estable -> auditoría.

**Diseño del panel:** modo de trabajo en español, asistentes breves y mensajes claros, carga masiva con reporte fila por fila, plantillas según documentos (nómina, resolución, rendición, noticia), historial y restauración de revisión. Cambiar menú sin deploy; las rutas nuevas se generan en BD. Evitar publicar por accidente desde un botón único ambiguo; doble confirmación para publicación masiva.

---

## 8. Seguridad, continuidad y operaciones

**Seguridad mínima:** controles OWASP ASVS, revisión de dependencias, protección XSS/CSRF/IDOR/SQLi, CSP y encabezados de seguridad, TLS, CORS limitado, autenticación sólida y MFA, secretos fuera del repositorio, consultas parametrizadas, autorización por archivo, rate limiting, límites de carga, whitelist de tipos verificados por firmas, escaneo antimalware, nombres de almacenamiento aleatorios, protección ZIP bomb y SSRF en importador (allowlist de dominios/hosts, bloquear IP internas y redirecciones a destinos no autorizados), sandbox para extracción de texto. Eventos de auditoría append-only lógico y con retención documentada; registrar actor, acción, id, timestamp UTC y resultado, sin contraseñas/tokens.

**Resiliencia:** health/readiness checks, logs JSON, alertas de fallos, backups periódicos de PostgreSQL y almacén de archivos, cifrado y restauraciones ensayadas; procedimientos de emergencia; staging separado; CI con lint/test/build y análisis de dependencias; promoción manual a producción y rollback ensayado. En infraestructura que administrará el municipio, documentar responsables de dominio, DNS, hosting, certificados, backup y accesos. No desplegar a dominio oficial sin autorización explícita.

**Datos y gobierno:** definición de custodio institucional, responsable de publicación, aprobador histórico y técnico. Versiones y hash SHA-256 para detectar alteraciones; exportación de base documental y metadatos sin lock-in. Si se usa una CDN, no permitir que sirva borradores ni documentos sujetos a revisión.

---

## 9. Estrategia de pruebas y criterios de aceptación

- **Unitarias:** reglas de período, deduplicación, slugs, transiciones, autorización y clasificación.
- **Integración:** PostgreSQL real en contenedor; migraciones, integridad referencial, almacenamiento, API, bitácora, reanudación tras error del importador.
- **E2E:** Playwright para casos ciudadanos y funcionarios; pruebas móvil y teclado; búsqueda, filtros, descarga, publicación y navegación histórica.
- **Seguridad:** usuario anónimo no descarga borradores; editor no puede publicar sin permiso; un archivo de otro módulo no se filtra mediante ID; URLs no habilitadas no se rastrean; carga maliciosa rechazada.
- **Accesibilidad:** contraste, orden de foco, lector de pantalla, mensajes de error, formularios, labels, responsividad.
- **Rendimiento:** medir volumen realista, enlaces grandes, rutas frecuentadas y navegadores móviles; declarar hardware y condiciones de medición.
- **Restauración:** base y archivos de backup recuperables y reindexación coherente.

**Pruebas de aceptación institucional (obligatorias antes de lanzamiento):**

1. Crear «Obras municipales» desde panel y publicar PDF visible en móvil sin cambiar código ni desplegar.
2. Cargar una nómina una sola vez y verla en Nóminas y en los dos apartados legales que correspondan con la **misma ficha**.
3. Consultar FONACIDE 2024 primer cuatrimestre y ver solo los documentos de ese período, con año y tipo legibles.
4. Reejecutar un lote importado y obtener cero duplicados nuevos; si cambia contenido, crear revisión trazable.
5. Registrar una descarga fallida sin detener el lote; en revisión ver origen, motivo, pendiente y posibilidad de adjuntar copia autorizada.
6. Archivo histórico accesible con URL antigua redirigida a la ficha verificada, sin enlaces 404 en muestra completa de enlaces críticos.
7. Usuario no autorizado no accede a panel, borradores, adjuntos privados ni funciones administrativas.
8. Las fechas originales no se reemplazan automáticamente por fecha de importación; información dudosa es `needs_review`.
9. Auditor y responsable validan matriz de cumplimiento y lista de pendientes; nadie declara cobertura total sin reconciliación.
10. Compilación de producción, pruebas automatizadas y restauración pasan con evidencia en `docs/RESULTADOS_QA.md`.

---

## 10. Fases y puertas de control (ejecutar en este orden)

| Fase | Trabajo | Entregables medibles | Puerta para continuar |
|---|---|---|---|
| **0. Auditoría** | Inspeccionar repo, dependencias, arquitectura, sitio anterior y documentos existentes; detectar riesgos | `docs/ESTADO_INICIAL.md`, mapa de dependencias, backlog, prueba de arranque | Decidir reutilizar/refactorizar/iniciar con justificación |
| **1. Gobierno y diseño** | Confirmar marca, esquema legal preliminar, UX y diseño de datos | `docs/DESIGN_SYSTEM.md`, `docs/MATRIZ_CUMPLIMIENTO.md`, wireframes, ADRs | Aprobación de identidad y catálogo mínimo |
| **2. Base técnica** | API, Angular, PostgreSQL, migraciones, login, roles, CI, contenedores | Aplicación local con login y migraciones; pruebas de permisos | Usuarios/permisos verificados |
| **3. Vertical completo** | Crear módulo, cargar nómina, aprobar, publicar, buscar, ver, descargar | Una nómina real autorizada visible desde ruta pública y apartados adecuados | End-to-end + seguridad + persistencia |
| **4. Documentos y navegación** | Leyes, FONACIDE, CGR, resoluciones, noticias, búsqueda, SEO | Plantillas, filtros, fichas, enlaces estables y panel completo | Pruebas de consulta ciudadana |
| **5. Rescate histórico** | Inventario/crawler/downloader, hashes, reportes, lotes, dry-run, revisión | Manifiesto de URLs, archivos verificados, lote sin duplicados | Reconciliación y aprobación humana |
| **6. Importación aprobada** | Cargar originales y metadatos validados, URLs antiguas, fallos pendientes | Lote aprobado, reporte de cobertura real, mapa redirecciones | Control UTA/legal y pruebas integridad |
| **7. Preproducción** | Seguridad, performance, accesibilidad, backup, capacitación, recuperación | Evidencias QA, guía de administración y despliegue | Acta de aprobación institucional |
| **8. Producción** | Corte controlado, redirecciones, observabilidad, capacitación | Portal publicado autorizado, plan de rollback, responsables | Monitoreo y mantenimiento definido |

**Orden recomendado para no desperdiciar tokens:** Claude orquesta tareas, pero solo delega trabajos definidos; agentes en paralelo únicamente en archivos/módulos independientes y con contrato acordado; primero `plan -> implementación mínima -> test -> revisión -> commit`. Nada de reconstruir todo de una vez ni modificar un proyecto existente sin inventario.

---

## 11. Claude Code — qué instalar y qué debe hacer

### 11.1 Realidad de las skills

En Claude Code las skills de proyecto son carpetas `.claude/skills/<nombre>/SKILL.md`. Los subagentes se guardan en `.claude/agents/*.md`, y las reglas globales del repositorio van en `CLAUDE.md`. **No es necesario comprar ni descargar paquetes de terceros desconocidos**; este plan adjunta un kit de skills propio que se puede revisar/versionar. Revisar `/skills` y `/agents` dentro de Claude Code. La documentación oficial establece esas rutas; el comportamiento preciso puede variar por versión.

### 11.2 Skills recomendadas para este proyecto

| Skill | Responsabilidad | Prioridad |
|---|---|---|
| `portal-architect` | Contratos, módulos, ADR, disciplina de cambios | Alta |
| `dotnet-api` | API .NET 10, Identity, archivos, RBAC, OpenAPI | Alta |
| `angular-design-system` | Angular 22, accesibilidad, UX institucional, componentes | Alta |
| `postgresql-modeling` | Modelo relacional, índices, migraciones, idempotencia | Alta |
| `public-records-crawler` | Inventario público, descarga cautelosa, hashes, errores | Alta |
| `historical-importer` | Manifiestos, clasificación, staging, aprobación, versiones | Alta |
| `security-compliance` | ASVS, permisos, privacidad y matriz legal verificable | Alta |
| `qa-accessibility` | Unit/integration/e2e, WCAG, informes medidos | Alta |
| `deployment-operations` | CI, Docker, backups, restauración, despliegue seguro | Media |

**Subagentes de proyecto:** `architect-reviewer`, `backend-implementer`, `frontend-implementer`, `importer-implementer`, `security-qa-reviewer`. El **agente principal** decide, asigna, integra y comprueba; un revisor de seguridad/QA no debe autorizar su propio cambio crítico sin validación adicional. Si se busca eficiencia de tokens, no crear un enjambre grande para cada archivo.

**Se adjunta un ZIP instalable en el repositorio** con `CLAUDE.md`, skills y agentes de ejemplo, además de este plan. Copiar el contenido del ZIP a la raíz del proyecto, revisando cualquier archivo del mismo nombre antes de reemplazarlo. Si ya hay skills semejantes, fusionar y no duplicar.

### 11.3 Convenciones de trabajo con Claude

- Empezar la sesión diciendo: «Leé `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` y `CLAUDE.md`. Solo auditoría, sin modificar el proyecto todavía. Entregá mapa y backlog para fase 0».
- Exigir para cada tarea: alcance, archivos implicados, decisiones, migraciones, pruebas ejecutadas, evidencia, riesgos, pendientes y commit.
- No aceptar «implementado» si no corrió build/test; si no se pudo correr, informar por qué y qué queda sin verificar.
- Mantener `docs/ESTADO_DEL_PROYECTO.md`, `docs/ARCHITECTURE_MAP.md`, `docs/CHANGELOG.md`, `docs/RESULTADOS_QA.md` actualizados con cambios reales.
- No editar archivos de configuración productiva ni usar credenciales reales en prompts. Usar `.env.example` y secretos locales fuera del control de versiones.
- Proteger `main`, aislar cambios grandes en ramas, probar migraciones sobre copia de base y conservar scripts de rollback cuando apliquen.

---

## 12. Primera orden que debe recibir Claude

> **ORDEN 001 — AUDITORÍA Y PREPARACIÓN, SIN IMPLEMENTACIÓN MASIVA**  
> Leé el Plan Maestro y `CLAUDE.md`. Inspeccioná el repositorio real con permiso de lectura; listá stack, versiones, árbol, funcionalidades existentes, base de datos, autenticación, panel, estructura de archivos y pruebas. Contrastá el sitio institucional público únicamente mediante accesos legítimos de solo lectura. Revisá la lista de skills y agentes que incluye el kit y proponé conflictos con los que existan. Generá `docs/ESTADO_INICIAL.md`, `docs/ARCHITECTURE_MAP.md`, `docs/BACKLOG.md`, `docs/MATRIZ_CUMPLIMIENTO.md` (sin afirmar obligaciones no verificadas) y `docs/PLAN_DE_IMPORTACION.md`. No modifiques funciones existentes, no descargues todavía miles de archivos y no despliegues nada. Luego implementá únicamente un *spike* de inventario: una URL de ejemplo, metadatos, un manifiesto y reporte de errores, con límite de peticiones y sin publicar datos. Ejecutá pruebas y mostrá resultados. Esperá mi instrucción explícita antes de una descarga masiva, migración o publicación a producción.

## 13. Definición de finalización del proyecto

El proyecto solo se considerará terminado cuando: (a) municipio apruebe diseño y matriz legal; (b) módulos y panel estén en producción controlada; (c) existan reportes de cobertura histórica con números auditables, fallos explícitos y originales preservados; (d) controles de acceso y pruebas estén verificados; (e) el despliegue, dominios, backups, restauración y responsables estén documentados; (f) se haya capacitado a los operadores; y (g) se mantengan enlaces históricos críticos y procedimientos de actualización.

---

## Referencias oficiales comprobadas al 14/12/2026

- Portal municipal de referencia: https://puertoadela.gov.py/
- Ley 5189 en portal municipal: https://puertoadela.gov.py/ley-5189-2014/
- Ley 5282 en portal municipal: https://puertoadela.gov.py/ley-5282-2014/
- FONACIDE 2024 (ejemplo): https://puertoadela.gov.py/fonacide-2024/
- UTA municipal: https://puertoadela.gov.py/uta/
- Portal nacional de acceso a información: https://informacionpublica.paraguay.gov.py/
- Ley 7389/2024: https://www.bacn.gov.py/leyes-paraguayas/12911/ley-n-73892024-que-establece-el-regimen-nacional-de-integridad-transparencia-y-prevencion-de-la-corrupcion-de-la-republica-del-paraguay
- Ley 7445/2025: https://www.bacn.gov.py/leyes-paraguayas/12637/ley-n-74452025-de-la-funcion-publica-y-del-servicio-c
- Claude Code skills: https://code.claude.com/docs/en/skills
- Claude Code subagentes: https://code.claude.com/docs/en/sub-agents
- Claude Code plugins: https://code.claude.com/docs/en/plugins/overview
- Angular versiones soportadas: https://angular.dev/reference/releases
- .NET ciclo de vida: https://learn.microsoft.com/en-us/dotnet/core/releases-and-support
- OWASP ASVS: https://asvs.owasp.org/
- WCAG 2.2: https://www.w3.org/TR/WCAG22/

**Advertencia de implementación:** este plan no reemplaza revisión jurídica, designación institucional de responsables, derechos de acceso al hosting ni aprobación de producción. Antes de programar, verificar las necesidades reales de personal, infraestructura, almacenamiento y contratación. Nunca suponer que el proyecto se puede publicar en un dominio que no se administra.
