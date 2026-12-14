---
name: security-auditor
description: Seguridad defensiva empresarial, autorización granular dinámica (RBAC/PBAC), control de acceso a nivel de registro y campo, prevención de fugas de datos en lookups y trazabilidad inmutable de auditoría. 100% de código abierto.
---

# Enterprise Security & Granular Authorization Auditor

Esta skill establece las directrices de seguridad de la información, autenticación, autorización granular por operación y auditoría forense para sistemas gubernamentales y empresariales.

## 1. Autorización Granular Dinámica (RBAC / PBAC)
- **Cero roles hardcodeados**: Prohibido usar `[Authorize(Roles = "Admin")]`.
- **Permisos explícitos por módulo y acción**:
  - Formato: `<modulo>.<entidad>.<accion>` (e.g., `patrimonio.bienes.crear`, `patrimonio.bienes.aprobar_baja`, `auditoria.actas.firmar`).
  - Validación en ASP.NET Core mediante requerimientos de política personalizados (`[HasPermission("patrimonio.bienes.crear")]`).
  - Matriz en base de datos: `Usuarios` → `Roles` → `Permisos`.
  - En Angular: Directiva estructural `*hasPermission="'patrimonio.bienes.crear'"` para elementos visuales y guardas funcionales en rutas (`canActivate: [permissionGuard('patrimonio.bienes.ver')]`).

## 2. Búsqueda y Lookups Seguros (Principio de Mínimo Privilegio con Modal Finder)
- **Problema de Seguridad Común**: Otorgar permiso de lectura al módulo de "Usuarios" o "Proveedores" solo para que el usuario pueda seleccionar un responsable en el formulario de un bien patrimonial mediante un combobox o selector masivo.
- **Solución Obligatoria - Arquitectura de Modal Finder + Endpoint Lookup Paginado**:
  - En la UI se utiliza el componente modal propio `AppEntityFinderModalComponent` (reemplaza cualquier combobox).
  - El modal consulta exclusivamente endpoints de lookup liviano paginados en backend:
    - Ejemplo: `GET /api/lookups/responsables?search=perez&page=1&pageSize=10`
  - Permiso exclusivo de búsqueda liviana (e.g., `lookups.responsables.buscar`).
  - **Proyección mínima estricta (Data Minimization)**: El endpoint solo devuelve `{ id, codigo, nombreCompleto, cargo, documento }`. Bajo ninguna circunstancia retorna contraseñas, emails privados, salarios, roles o metadatos de auditoría interna.
  - La tabla del modal consume la paginación de backend (`PagedResult<T>`) y no permite navegar ni editar el módulo foráneo.

## 3. Trazabilidad y Pista de Auditoría Inmutable
- **Registro Automático de Modificaciones**:
  - Interceptor en EF Core (`AuditSaveChangesInterceptor`) que captura:
    - `Id` de la entidad modificada.
    - Nombre de la tabla / agregado.
    - Acción realizada (`Creacion`, `Modificacion`, `EliminacionLogica`).
    - Valores anteriores (`OldValues` en JSON) y valores nuevos (`NewValues` en JSON).
    - Usuario responsable (`UserId`), Dirección IP de origen, User-Agent, Tenant y Marca de tiempo UTC (`timestamptz`).
- **Inmutabilidad**:
  - Las tablas de auditoría y actas firmadas no admiten actualizaciones (`UPDATE`) ni borrados físicos (`DELETE`). Se protegen mediante permisos restrictivos en la base de datos PostgreSQL o triggers de bloqueo.

## 4. Endurecimiento (Hardening) de API y Protección de Datos
- **Protección contra Inyecciones y Falsificaciones**:
  - Manejo de entradas mediante `FluentValidation` antes de llegar a la lógica de negocio.
  - Sanitización estricta contra XSS y Content Security Policy (CSP).
  - Protección CSRF y encabezados seguros (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Strict-Transport-Security`).
- **Gestión Segura de Secretos**:
  - Cero credenciales, claves JWT o cadenas de conexión en el repositorio de código.
  - Uso de variables de entorno del sistema o almacenes seguros en despliegue.
- **Rate Limiting**:
  - Implementación de `System.Threading.RateLimiting` nativo de ASP.NET Core en endpoints de autenticación y exportación masiva.
