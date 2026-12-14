# Mapa de Arquitectura — `TransparenciaPuertoAdela`

Este documento sirve como índice rápido de módulos, rutas y responsabilidades para evitar recorridos innecesarios de archivos.

---

## 1. Proyectos Backend (`src/`)

| Proyecto | Capa / Rol | Dueño en `AGENTS.md` | Estado |
|---|---|---|---|
| `src/TransparenciaPuertoAdela.Contracts/` | DTOs, contratos HTTP y `PagedResult<T>` | Seguridad/Core / Dominio | Esqueleto |
| `src/TransparenciaPuertoAdela.Domain/` | Entidades, invariantes, casos de uso y puertos | Dominio Backend | Esqueleto |
| `src/TransparenciaPuertoAdela.Persistence/` | `DbContext`, migraciones EF Core, `pg_advisory_lock`, repositorios | BD/Docs | Esqueleto |
| `src/TransparenciaPuertoAdela.Security/` | Autenticación, RBAC, políticas y auditoría inmutable | Seguridad/Core | Esqueleto |
| `src/TransparenciaPuertoAdela.Api/` | Host ASP.NET Core, endpoints, middlewares y Swagger/OpenAPI | Dominio Backend | Esqueleto |
| `src/TransparenciaPuertoAdela.Worker/` | Workers en segundo plano y colas | Dominio Backend | Esqueleto |

---

## 2. Frontend (`web/`)

| Ruta | Responsabilidad | Dueño |
|---|---|---|
| `web/src/app/core/http/` | Clientes HTTP tipados, interceptores y manejo de sesión | Frontend UX/UI |
| `web/src/app/shared/` | Componentes reutilizables, pipes y utilidades UI | Frontend UX/UI |
| `web/src/app/features/` | Vistas y flujos por módulo funcional | Frontend UX/UI |

---

## 3. Pruebas (`tests/`)

| Carpeta | Propósito | Regla clave |
|---|---|---|
| `tests/unit/` | Reglas de dominio, validadores y lógica pura | Sin acceso a BD ni red |
| `tests/integration/` | Persistencia, seguridad y endpoints reales | PostgreSQL real (sin mocks) |
| `tests/regression/` | Un test permanente por cada bug corregido | Debe fallar antes del fix |
| `tests/e2e/` | Flujos completos de extremo a extremo | Entorno integrado real |

---

## 4. Herramientas (`tools/`)

| Ruta | Propósito | Dueño | Estado |
|---|---|---|---|
| `tools/init-project.sh` | Inicialización de la plantilla (ya ejecutado) | — | Existente |
| `tools/importer/` | Inventario del portal legado `puertoadela.gov.py` (solo lectura): spike de una página → `manifest.jsonl` / `manifest.csv`. Reglas en `docs/PLAN_DE_IMPORTACION.md`. Herramienta local independiente; no escribe en la BD ni publica. | Importador (`importer-implementer`) | A crear en OR1 (OR1-04) |
| Pruebas de `tools/importer/` | Allowlist, SSRF (incl. redirecciones), robots.txt, duplicados, pausa/concurrencia, timeout y tamaño máximo, contra servidor HTTP local (sin red externa). Ubicación propuesta: `tests/unit/` (subcarpeta del importador); definitiva según lenguaje elegido. | QA (`qa-implementer`) | A crear en OR1 (OR1-05) |

Las salidas de corridas reales (manifiestos, bitácoras) no se versionan sin revisión de privacidad.
