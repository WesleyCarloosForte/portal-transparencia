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
