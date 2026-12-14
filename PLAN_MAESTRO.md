# Plan Maestro — `{{PROJECT_NAME}}`

> **Estado:** Pendiente de Kickoff. Completar este documento siguiendo `docs/KICKOFF_GUIDE.md` antes de iniciar la Ola 0.

---

## §0. Gobernanza y reglas de trabajo

- Las reglas operativas, roles exclusivos, política de licencias, ingeniería y flujo Git se rigen por [`AGENTS.md`](AGENTS.md).
- Ninguna tarea de código inicia sin asignación clara (ID, dueño, resultado observable, rutas permitidas, contrato, entradas/errores, pasos y criterio de aceptación).
- Todo cambio integrado en `develop` requiere pruebas reales en verde, escaneo `trivy fs --scanners license .` limpio y actualización de `docs/STATE.md` y `docs/CHANGELOG.md`.

---

## §1. Alcance y objetivos del proyecto

- **Propósito:** `{{PROJECT_DESCRIPTION}}`
- **Locale / Zona horaria:** `{{LOCALE}}` / `{{TIMEZONE}}` (persistencia interna siempre en UTC).
- **Alcance MVP (v1):**
  - `{{MVP_ITEM_1}}`
  - `{{MVP_ITEM_2}}`
- **Fuera de alcance en v1:**
  - `{{OUT_OF_SCOPE_1}}`

---

## §2. Dominio y reglas de negocio

### Entidades principales
- `{{ENTITY_1}}`: descripción breve e invariantes.
- `{{ENTITY_2}}`: descripción breve e invariantes.

### Integraciones externas
- `{{INTEGRATION_1}}`: ambiente test/prod, protocolo, restricciones.

---

## §3. Arquitectura, tenencia y seguridad

- **Capas .NET:**
  - `{{PROJECT_NAME}}.Contracts`: contratos públicos y DTOs comunes (`PagedResult<T>`).
  - `{{PROJECT_NAME}}.Domain`: entidades, reglas de negocio, casos de uso y puertos.
  - `{{PROJECT_NAME}}.Persistence`: EF Core + PostgreSQL, migraciones y adaptadores.
  - `{{PROJECT_NAME}}.Security`: autenticación, autorización RBAC y auditoría inmutable.
  - `{{PROJECT_NAME}}.Api`: host HTTP, endpoints y configuración.
  - `{{PROJECT_NAME}}.Worker`: jobs asíncronos y colas.
- **Frontend:** Angular (`web/`) con arquitectura `core/http/`, `shared/` y `features/`.
- **Tenencia:** `{{TENANCY_MODEL}}`
- **Autenticación y roles iniciales:** `{{AUTH_AND_ROLES}}`

---

## §4. Plan de olas de entrega

### Ola 0 — Infraestructura y esqueleto verificable
- Solución `.sln`, proyectos `.csproj`, `docker-compose.yml` con PostgreSQL real, migración inicial vacía con `AplicarMigracionesAsync()` (`pg_advisory_lock`), esqueleto Angular (si aplica) y suite mínima de verificación (`dotnet build`, `dotnet test`, `trivy`).

### Ola 1 — Seguridad base, auditoría y catálogos maestros
- `{{WAVE_1_SCOPE}}`

### Ola 2 — Núcleo de negocio
- `{{WAVE_2_SCOPE}}`

### Ola 3 — Interfaz de usuario e integraciones
- `{{WAVE_3_SCOPE}}`

---

## §5. Criterios de aceptación globales

- 100 % de pruebas unitarias, integración (PostgreSQL real) y regresión pasando.
- Cero dependencias con licencias prohibidas (`trivy fs --scanners license .`).
- Auditoría inmutable verificada sin fuga de secretos ni payloads sensibles.
- `docs/STATE.md` y `docs/CHANGELOG.md` actualizados al cierre de cada ola.
