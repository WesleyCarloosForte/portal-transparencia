# API Fase 2 (contrato HTTP implementado)

Prefijo `/api`, JSON camelCase, errores `application/problem+json`. Fechas en UTC (ISO 8601); la UI convierte a America/Asuncion.

## Flujo CSRF
1. `GET /api/auth/csrf` -> 204 + cookie `portal.af` (HttpOnly) y `XSRF-TOKEN` (legible).
2. Toda mutacion (POST/PUT/PATCH/DELETE, incluido login) envia el header `X-XSRF-TOKEN` con el valor de la cookie. Falta o invalido -> 400.
3. El token queda atado a la identidad: login y logout reemiten `XSRF-TOKEN` en su respuesta; la SPA debe releer la cookie despues.

## Endpoints
| Metodo | Ruta | Entrada | Respuesta | Acceso |
|---|---|---|---|---|
| GET | /api/health | - | 200 `{estado, baseDatos, version, horaUtc}` / 503 | anonimo |
| GET | /api/auth/csrf | - | 204 | anonimo |
| POST | /api/auth/login | `{email, password, codigoMfa?}` | 200 `{requiereMfa, requiereConfigurarMfa, usuario}`; 400; 401; 423 bloqueado; 429 rate limit | anonimo |
| POST | /api/auth/logout | - | 204 | autenticado |
| GET | /api/auth/me | - | 200 `{id,email,nombre,roles[],permisos[],mfaHabilitado}`; 401 | autenticado |
| POST | /api/auth/mfa/configurar | - | 200 `{claveCompartida, uriAutenticador}`; 409 si MFA ya activo | autenticado |
| POST | /api/auth/mfa/activar | `{codigo}` | 204; 400 | autenticado |
| GET | /api/admin/usuarios?pagina=1&tamano=20 | - | `PagedResult<UsuarioDto>` | `users.manage` |
| POST | /api/admin/usuarios | `{email, nombre, password, roles[]}` | 201 `UsuarioDto`; 400; 403; 409 | `users.manage` |
| GET | /api/auditoria?pagina&tamano&accion&actor&resultado&desde&hasta | - | `PagedResult<AuditoriaEventoDto>` (mas reciente primero) | `audit.view` |

`PagedResult {items,total,pagina,tamano}`; pagina base 1, tamano 1..100 (fuera de rango -> 400).

Semantica de login: credenciales validas con MFA activo y sin `codigoMfa` -> 200 `requiereMfa=true`, `usuario=null`, sin sesion. Rol con MFA obligatorio sin MFA -> sesion limitada (`requiereConfigurarMfa=true`): sin permisos hasta `mfa/activar`.

## Decisiones donde el plan no alcanzaba
- Alta de usuario: el admin define la contrasena inicial (minimo 12 caracteres, 4 caracteres distintos); roles >= 1; solo un superadministrador puede asignar `superadministrador_tecnico`.
- Permisos concretos (mapa en `Security/Autorizacion/MapaPermisos.cs`): modules.read/write, publications.read/write/approve, imports.read/write/approve, audit.view, users.manage. Provisional hasta validacion del dueño.
- Acciones de auditoria: auth.login, auth.login_fallido, auth.login_bloqueado, auth.logout, auth.mfa_configurado, auth.mfa_activado, auth.mfa_activacion_fallida, usuarios.creado, usuarios.creacion_rechazada, seed.superadmin_creado.

## Pruebas
```
docker compose up -d postgres
docker run --rm --network portal-transparencia_default \
  -e TEST_POSTGRES="Host=postgres;Username=postgres;Password=$POSTGRES_PASSWORD;Database=postgres" \
  -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet test TransparenciaPuertoAdela.slnx
```
