# Plan Maestro — `TransparenciaPuertoAdela`

> **Estado:** Kickoff cerrado (2026-12-14). Este archivo resume el plan de la plantilla; el contenido detallado del producto está en [`PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md`](PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md), que manda ante cualquier diferencia. Los ítems marcados **PENDIENTE** esperan confirmación del dueño.

---

## §0. Gobernanza y reglas de trabajo

- Las reglas operativas, roles exclusivos, política de licencias, ingeniería y flujo Git se rigen por [`AGENTS.md`](AGENTS.md).
- Ninguna tarea de código inicia sin asignación clara (ID, dueño, resultado observable, rutas permitidas, contrato, entradas/errores, pasos y criterio de aceptación).
- Todo cambio integrado en `develop` requiere pruebas reales en verde, escaneo `trivy fs --scanners license .` limpio y actualización de `docs/STATE.md` y `docs/CHANGELOG.md`.

---

## §1. Alcance y objetivos del proyecto

- **Propósito:** Portal de Transparencia y Acceso a la Información Pública de la Municipalidad de Puerto Adela: consulta ciudadana por tema, ley, año y período; publicación autónoma por funcionarios autorizados; rescate auditable del histórico del portal anterior.
- **Locale / Zona horaria:** `es-PY` / `America/Asuncion` (persistencia interna siempre en UTC).
- **Alcance MVP (v1)** (plan del portal §1):
  - Portada y buscador.
  - Ley 5189/2014, Ley 5282/2014, nóminas, rendiciones FONACIDE y CGR, documentos/ordenanzas/resoluciones, MECIP, UTA, noticias/avisos.
  - Panel administrativo con módulos configurables, flujo editorial y registro de auditoría.
  - Importador histórico con staging, revisión humana y preservación de vínculos (redirecciones).
- **Primer hito funcional:** vertical completo de una nómina (cargar → aprobar → publicar → buscar → descargar).
- **Fuera de alcance en v1:** mesa de entrada ciudadana, buzón de denuncias, expedientes, firma electrónica, IA que publique, integración bidireccional con DNCP/SICCA/MEF y sustitución del portal nacional de solicitudes (solo enlaces).

---

## §2. Dominio y reglas de negocio

### Entidades principales
- `Module`: apartado navegable configurable en BD (slug único, jerarquía sin ciclos). Ocultar no borra documentos ni rutas.
- `Publication`: estados `draft → in_review → approved → published → archived`, con rechazo/corrección explícitos. Fechas de documento, período, publicación, captura e importación separadas; desconocidas = NULL. Cada cambio crea revisión.
- `File`: deduplicado por SHA-256, almacenado fuera del webroot; un archivo puede estar en varias publicaciones.
- `PublicationModule`: muchos-a-muchos; una nómina aparece en varias leyes con una sola ficha.
- `LegalRequirement`: obligación legal **verificada** (nunca inferida) para la matriz de cumplimiento.
- `ImportBatch` / `ImportItem` / `LegacySource` / `RedirectMapping`: rescate histórico idempotente; nada se publica sin aprobación.
- `AuditEvent`: append-only, sin secretos.
- Detalle completo: plan del portal §5.

### Integraciones externas
- Portal anterior `https://puertoadela.gov.py/`: solo lectura, inventario/descarga responsable con allowlist de dominio, robots.txt, límites de peticiones y protección SSRF.
- Portal nacional de acceso a la información y demás plataformas oficiales: solo enlaces, sin integración.

---

## §3. Arquitectura, tenencia y seguridad

- **Capas .NET:**
  - `TransparenciaPuertoAdela.Contracts`: contratos públicos y DTOs comunes (`PagedResult<T>`).
  - `TransparenciaPuertoAdela.Domain`: entidades, reglas de negocio, casos de uso y puertos.
  - `TransparenciaPuertoAdela.Persistence`: EF Core + PostgreSQL, migraciones y adaptadores.
  - `TransparenciaPuertoAdela.Security`: autenticación, autorización RBAC y auditoría inmutable.
  - `TransparenciaPuertoAdela.Api`: host HTTP, endpoints y configuración.
  - `TransparenciaPuertoAdela.Worker`: jobs asíncronos y colas.
- **Frontend:** Angular (`web/`) con arquitectura `core/http/`, `shared/` y `features/`.
- **Tenencia:** single-tenant (una municipalidad).
- **Autenticación y roles iniciales:** ASP.NET Core Identity con cookies HTTP-only + CSRF para el panel, MFA obligatorio para administradores en producción; sin tokens en localStorage. Roles: superadministrador técnico, administrador institucional, editor/publicador, responsable de área, auditor/UTA y visitante público. Permisos finos `modules.*`, `publications.*`, `imports.*`, `audit.view`, `users.manage`, siempre verificados en la API.
- **Nota sobre capas:** el plan del portal pide evitar capas vacías. Se mantienen los 6 proyectos de la plantilla, pero solo se crea código en cada uno cuando haga falta.
- **Stack:** .NET 10, Angular 22, PostgreSQL 17; CQRS con Paramore.Brighter (MIT).
- **Entorno:** todo dockerizado con Docker Compose (PostgreSQL 5432, API 5080, Angular 4200). Sin CI por ahora.

---

## §4. Plan de olas de entrega

### Fase previa — Orden 001 (auditoría y spike de inventario)
- Documentos de estado inicial, backlog, matriz de cumplimiento y plan de importación; spike aislado de inventario de una página (`docs/ORDEN_001_CLAUDE.md`).

### Ola 0 — Infraestructura y esqueleto verificable
- Solución `.sln`, proyectos `.csproj`, `docker-compose.yml` con PostgreSQL real, migración inicial vacía con `AplicarMigracionesAsync()` (`pg_advisory_lock`), esqueleto Angular (si aplica) y suite mínima de verificación (`dotnet build`, `dotnet test`, `trivy`).

### Ola 1 — Seguridad base, auditoría y catálogos maestros
- Identity, roles y permisos, MFA, auditoría append-only, catálogo de módulos y requisitos legales (fase 2 del plan del portal).

### Ola 2 — Núcleo de negocio
- Vertical completo de una nómina (fase 3) y luego documentos, leyes, FONACIDE, CGR, noticias y búsqueda (fase 4).

### Ola 3 — Interfaz de usuario e integraciones
- Rescate histórico: inventario, descarga, staging, revisión y lote aprobado (fases 5 y 6), seguido de preproducción y producción con aprobación institucional (fases 7 y 8).

---

## §5. Criterios de aceptación globales

- 100 % de pruebas unitarias, integración (PostgreSQL real) y regresión pasando.
- Cero dependencias con licencias prohibidas (`trivy fs --scanners license .`).
- Auditoría inmutable verificada sin fuga de secretos ni payloads sensibles.
- `docs/STATE.md` y `docs/CHANGELOG.md` actualizados al cierre de cada ola.
