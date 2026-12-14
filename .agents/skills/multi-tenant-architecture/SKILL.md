---
name: multi-tenant-architecture
description: Arquitectura y patrones de diseño para sistemas multi-tenant (múltiples municipalidades / organizaciones) con aislamiento estricto de datos, resolución dinámica de contexto, configuraciones por inquilino y cero costo de licencias.
---

# Multi-Tenant Architecture Pattern

Esta skill detalla las directrices y arquitecturas para admitir múltiples organizaciones independientes (ej. municipalidades, gobernaciones o entidades públicas) dentro de una misma plataforma de software, garantizando total seguridad, aislamiento y personalización.

## 1. Estrategia de Aislamiento de Datos
Para soportar despliegues de múltiples municipalidades con eficiencia de costos y simplicidad operativa:
- **Estrategia Híbrida / Discriminator con RLS (Recomendada)**:
  - Base de datos compartida con columna discriminadora obligatoria `TenantId` (`Guid` / `UUID`) en todas las tablas transaccionales y maestras.
  - Interceptores y filtros globales de consulta en EF Core:
    ```csharp
    modelBuilder.Entity<BienPatrimonial>()
        .HasQueryFilter(b => b.TenantId == _currentTenantService.TenantId);
    ```
  - Refuerzo en base de datos mediante **PostgreSQL Row-Level Security (RLS)** como doble barrera de contención contra fugas de información.
- **Soporte para Esquemas Aislados (Database-per-Tenant o Schema-per-Tenant)**:
  - Posibilidad de derivar municipalidades con requerimientos de alta autonomía a esquemas dedicados (`tenant_asuncion`, `tenant_luque`) mediante un enrutador dinámico de `DbContext` sin alterar la lógica de negocio.

## 2. Resolución del Contexto de Tenant
- Detección transparente y determinística en cada solicitud:
  - **Subdominio HTTP**: `asuncion.patrimonio.gov.py`, `sanlorenzo.patrimonio.gov.py`.
  - **Encabezado HTTP**: `X-Tenant-ID` (para integraciones API o desarrollo local).
  - **Claim en JWT**: En solicitudes autenticadas, el `tenant_id` reside firmado en el token del usuario y tiene prioridad de seguridad.
- Middleware de resolución de Tenant (`TenantResolutionMiddleware`):
  - Inyecta `ICurrentTenant` con ciclo de vida `Scoped`.
  - Valida que el tenant exista, esté activo y no suspendido.
  - Aborta la solicitud inmediatamente con HTTP 400 o 403 si el contexto no es válido.

## 3. Seguridad y Prevención de Filtraciones Cruzadas
- **Prohibido deshabilitar filtros globales sin auditoría**: `IgnoreQueryFilters()` solo está permitido en procesos exclusivos de mantenimiento superadministrador o migraciones de base de datos.
- **Inserción automática de Tenant**:
  - En `SaveChangesAsync()`, el interceptor de EF Core sobreescribe automáticamente `entity.TenantId` con el valor del contexto actual antes de guardar, imposibilitando que un usuario guarde registros asignados a otro inquilino.
- **Índices Multi-Tenant**:
  - Todos los índices únicos de negocio (ej. código patrimonial, número de expediente, documento de identidad) deben incluir obligatoriamente el `TenantId` (ej. `CREATE UNIQUE INDEX uq_bien_codigo ON bienes (tenant_id, codigo_inventario)`).

## 4. Configuraciones y Personalización por Tenant
- Cada municipalidad posee parámetros propios almacenados en configuración de tenant:
  - Nombre oficial de la institución, RUC, logo heráldico / escudo municipal.
  - Zona horaria oficial (`America/Asuncion` por defecto).
  - Parámetros de depreciación contable municipal y formatos de codificación QR / código de barras.
  - Estructura jerárquica de dependencias y autoridades firmantes de actas.
