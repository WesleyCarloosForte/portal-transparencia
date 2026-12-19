# Mapa de Arquitectura — `TransparenciaPuertoAdela`

Este documento sirve como índice rápido de módulos, rutas y responsabilidades para evitar recorridos innecesarios de archivos.

---

## 1. Proyectos Backend (`src/`)

| Proyecto | Capa / Rol | Dueño en `AGENTS.md` | Estado |
|---|---|---|---|
| `src/TransparenciaPuertoAdela.Contracts/` | DTOs, contratos HTTP y `PagedResult<T>`. Carpetas: `Admin/`, `Auditoria/`, `Auth/`, `Common/`, `Seguridad/` | Seguridad/Core / Dominio | Implementado (fase 2 base) |
| `src/TransparenciaPuertoAdela.Domain/` | Entidades, invariantes, casos de uso y puertos. Carpetas: `Auditoria/`, `Comandos/`, `Resultados/` | Dominio Backend | Implementado (fase 2 base) |
| `src/TransparenciaPuertoAdela.Persistence/` | EF Core (`PortalDbContext`), migraciones `Migrations/` (`20261214185415_Inicial`, `20261216180000_ArchivosPptxMp4Svg`, `20261218120000_GruposDeModulos`), `pg_advisory_lock`, configuraciones y repositorios. Carpetas: `Auditoria/`, `Configuraciones/`, `Identidad/`, `Migracion/`; `DesignTimePortalDbContextFactory.cs` | BD/Docs | Implementado (fase 2 base) |
| `src/TransparenciaPuertoAdela.Security/` | Identity, RBAC (`Autorizacion/MapaPermisos.cs`, PROVISIONAL), casos de uso de Brighter (`Casos/`), identidad (`Identidad/`), cookie y MFA TOTP | Seguridad/Core | Implementado (fase 2 base) |
| `src/TransparenciaPuertoAdela.Api/` | Host ASP.NET Core: `Program.cs`, `Endpoints/`, `Infraestructura/`, `Dockerfile` (aspnet:10.0-alpine, no root, healthcheck), `appsettings.json`. Contrato en `docs/API_FASE2.md`. Swagger/OpenAPI no confirmado | Dominio Backend | Implementado (fase 2 base) |
| `src/TransparenciaPuertoAdela.Worker/` | Workers en segundo plano y colas | Dominio Backend | Esqueleto (solo `.gitkeep`; no hace falta aún) |

### 1.1 Dependencias entre proyectos

Lectura: `A ← B` significa que B depende de A.

`Contracts` ← `Domain` ← `Persistence` ← `Security` ← `Api`

- Cada proyecto de `src/` tiene su `.csproj` propio (`TransparenciaPuertoAdela.<Proyecto>.csproj`).
- `Worker` no participa en la cadena (sin `.csproj`).
- Pruebas: `tests/unit/TransparenciaPuertoAdela.UnitTests/` y `tests/integration/TransparenciaPuertoAdela.IntegrationTests/` (PostgreSQL real).
- Brighter 10.8.2 (MIT) se usa solo en los comandos de `Security/Casos/`; las lecturas no pasan por Brighter.

### 1.2 Contenedores (`docker-compose.yml`)

| Servicio | Imagen / build | Puerto publicado | Rol |
|---|---|---|---|
| `postgres` | `postgres:17-alpine` | 5432 (local) | Base de datos; contraseña desde `.env` (`POSTGRES_PASSWORD`, ignorado por git; plantilla `.env.example`) |
| `api` | `src/TransparenciaPuertoAdela.Api/Dockerfile` | 127.0.0.1:5080→8080 (`API_PORT` opcional) | API; aplica migraciones al arrancar |
| `web` | `web/Dockerfile` (nginx-unprivileged 1.28) | 127.0.0.1:4200→8080 (`WEB_PORT` opcional) | Angular; proxy `/api` → `api:8080`; CSP |

No publicar el puerto de la API en producción (`ForwardedHeaders` confía en redes privadas). Sin CI por decisión del dueño.

---

## 2. Frontend (`web/`)

| Ruta | Responsabilidad | Dueño |
|---|---|---|
| `web/src/app/core/http/` | Clientes HTTP tipados, interceptores y manejo de sesión | Frontend UX/UI |
| `web/src/app/shared/` | Componentes reutilizables, pipes y utilidades UI | Frontend UX/UI |
| `web/src/app/shared/visor/` | Visor modal responsivo de documentos publicados y lectores diferidos (PDF, CSV en tabla, imagen, video) | Frontend UX/UI |
| `web/src/app/shared/ui/` | Controles de icono del visor (`boton-icono`, `iconos-visor`) | Frontend UX/UI |
| `web/src/app/features/` | Vistas y flujos por módulo funcional: login, MFA, `/admin`, `/admin/usuarios`, `/admin/auditoria`, inicio "Portal en construcción" | Frontend UX/UI |

Angular 22.3.3 (standalone, zoneless, Vitest 5.1.2), Node 24 (`node:24-alpine`), TypeScript 6.0.3. `web/Dockerfile` con nginx-unprivileged 1.28 en 8080. Sesión solo por cookies + XSRF nativo; sin tokens en storage. Visor: `pdfjs-dist` 6.5.438 (Apache-2.0); `@napi-rs/canvas` transitiva opcional (MIT).

---

## 3. Pruebas (`tests/`)

| Carpeta | Propósito | Regla clave |
|---|---|---|
| `tests/unit/` | Reglas de dominio, validadores y lógica pura | Sin acceso a BD ni red |
| `tests/integration/` | Persistencia, seguridad y endpoints reales | PostgreSQL real (sin mocks) |
| `tests/regression/` | `TransparenciaPuertoAdela.RegressionTests/`: un test permanente por cada bug corregido | Debe fallar antes del fix |
| `tests/e2e/` | Flujos completos de extremo a extremo (`docker-compose.e2e.yml`, `run-e2e.sh`, Playwright) | Entorno integrado real |

---

## 4. Herramientas (`tools/`)

| Ruta | Propósito | Dueño | Estado |
|---|---|---|---|
| `tools/init-project.sh` | Inicialización de la plantilla (ya ejecutado) | — | Existente |
| `tools/importer/` | Inventario del portal legado `puertoadela.gov.py` (solo lectura): spike de una página → `manifest.jsonl` / `manifest.csv`. Reglas en `docs/PLAN_DE_IMPORTACION.md`. Herramienta local independiente; no escribe en la BD ni publica. | Importador (`importer-implementer`) | A crear en OR1 (OR1-04) |
| Pruebas de `tools/importer/` | Allowlist, SSRF (incl. redirecciones), robots.txt, duplicados, pausa/concurrencia, timeout y tamaño máximo, contra servidor HTTP local (sin red externa). Ubicación propuesta: `tests/unit/` (subcarpeta del importador); definitiva según lenguaje elegido. | QA (`qa-implementer`) | A crear en OR1 (OR1-05) |

Las salidas de corridas reales (manifiestos, bitácoras) no se versionan sin revisión de privacidad.
