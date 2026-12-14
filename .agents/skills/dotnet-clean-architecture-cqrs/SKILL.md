---
name: dotnet-clean-architecture-cqrs
description: Estándar para desarrollo en .NET (C#) con Clean Architecture, CQRS (Mediator Nativo/Zero-License o Wolverine), manejo estricto de concurrencia optimista/pesimista, optimización de rendimiento y sistema dinámico de permisos RBAC.
---

# Skill: Backend .NET Core / Clean Architecture, CQRS & RBAC Dinámico

Aplica los siguientes patrones de nivel empresarial en cualquier desarrollo de backend .NET:

## 1. Clean Architecture & Separación de Capas (100% Gratuito en Producción)
- **Domain**: Entidades, Value Objects, Enums, Interfaces de Repositorio de Dominio, Excepciones de Dominio (cero dependencias externas ni ORM).
- **Application**: Casos de uso implementados mediante CQRS:
  - **Patrón Mediator Nativo / Zero-License**: NO usar MediatR v13+ (modelo comercial/dual). Se implementa un mediator ligero desacoplado sobre `IServiceProvider` de .NET (o frameworks 100% MIT/Apache 2.0 como `Wolverine`).
  - **Commands**: Creación, actualización, mutación de estado con validaciones en pipeline (`FluentValidation`).
  - **Queries**: Consultas directas, DTOs de lectura desacoplados y proyecciones optimizadas.
  - Pipeline Behaviors: Logging, validación, transaccionalidad y control de excepciones.
- **Infrastructure**: Implementación de repositorios (Entity Framework Core), llamadas a proveedores externos, DbContext, migraciones, autenticación JWT/OpenID.
- **WebAPI / Presentation**: Controllers delgados o Minimal APIs, inyección de dependencias, middlewares de auditoría y manejo global de errores.

## 2. Control Estricto de Concurrencia
- **Concurrencia Optimista**:
  - Uso obligatorio de tokens de concurrencia (`byte[] RowVersion` o `Guid ConcurrencyStamp`).
  - Detección y manejo explícito de `DbUpdateConcurrencyException`, devolviendo respuestas HTTP 409 Conflict o resolviendo estrategias de reintento.
- **Concurrencia Pesimista / Bloqueos Críticos**:
  - Uso de bloqueos distribuidos o transacciones con aislamiento (`IsolationLevel.ReadCommitted` / `Serializable` o `SELECT ... FOR UPDATE` según el motor de BD) en operaciones financieras o inventario.

## 3. Alta Eficiencia y Prevención de Cuellos de Botella (No Lentitud)
- Consultas de lectura con `AsNoTracking()` en EF Core.
- Paginación obligatoria a nivel de base de datos (`Skip/Take` o cursor-based) para evitar traer datasets masivos a memoria.
- Proyecciones directas (`.Select(x => new Dto { ... })`) para no cargar grafos innecesarios.
- Índices de base de datos estratégicos y reducción del problema N+1 usando `.Include()` explícito o queries divididas (`AsSplitQuery()`).
- Cache distribuido o en memoria (`IMemoryCache` / Redis) para catálogos y datos de solo lectura frecuentes.

## 4. Seguridad & RBAC Dinámico (Permisos Granulares)
- Matriz de Roles y Permisos dinámicos gestionados en base de datos:
  - Estructura: `Users` ↔ `UserRoles` ↔ `Roles` ↔ `RolePermissions` ↔ `Permissions`.
  - Permisos basados en recursos y acciones (ej. `Orders.Create`, `Orders.Approve`, `Reports.Financial.Export`).
- Implementación en .NET mediante `IAuthorizationHandler` y requerimientos de autorización personalizados (`[HasPermission("Orders.Approve")]`), sin roles cableados ("hardcoded") en el código.


## 5. Fechas y Zonas Horarias (obligatorio)
- Instantes: `timestamptz` + `DateTimeOffset`/`DateTime` UTC. Fechas de calendario: `date` + `DateOnly`. Horas: `time` + `TimeOnly`.
- Nunca `DateTime.Now`/`UtcNow`: inyectar `TimeProvider`. Nunca `timestamp` sin zona horaria ni `EnableLegacyTimestampBehavior`.
- Zona horaria IANA por tenant (`TimeZoneInfo.FindSystemTimeZoneById("America/Asuncion")`), nunca offsets fijos.
- Rangos de reportes: convertir `DateOnly desde/hasta` a UTC semiabierto `>= desde 00:00 local` y `< (hasta+1) 00:00 local`. Prohibido `BETWEEN ... 23:59:59` y `columna::date` en el WHERE.
- Agrupar por día con `(col AT TIME ZONE tz)::date` solo en el SELECT/GROUP BY.
