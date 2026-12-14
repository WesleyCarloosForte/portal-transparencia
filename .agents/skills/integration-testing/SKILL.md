---
name: integration-testing
description: Estrategias de pruebas automatizadas, pruebas de integración con Testcontainers (PostgreSQL), xUnit, WebApplicationFactory en .NET y pruebas unitarias/e2e en Angular. 100% librerías gratuitas y de código abierto.
---

# Enterprise Integration & Automated Testing Expert

Esta skill establece la metodología de pruebas automatizadas para garantizar la estabilidad, resiliencia y no regresión en sistemas con .NET 10, PostgreSQL y Angular.

## 1. Stack Tecnológico de Pruebas (100% Free / MIT / Apache 2.0)
- **Backend (.NET 10)**:
  - `xUnit`: Framework de pruebas de ejecución concurrente y estructurada.
  - `WebApplicationFactory<Program>`: Pruebas de integración sobre el pipeline HTTP real de ASP.NET Core en memoria.
  - `Testcontainers.PostgreSql`: Contenedores Docker efímeros para ejecutar pruebas de integración contra instancias reales de PostgreSQL, evitando diferencias de dialecto frente a InMemory/SQLite.
  - `FluentAssertions`: Aserciones legibles y expresivas.
  - `NSubstitute` o `Moq`: Mocking desacoplado para servicios externos (e.g., SMTP, almacenamiento S3/local).
  - `Respawn` o transacciones rollback: Limpieza o reseteo ultra-rápido de la base de datos entre pruebas.
- **Frontend (Angular)**:
  - Pruebas unitarias de componentes, servicios y pipes con `Vitest` o `Karma/Jasmine` nativo de Angular CLI.
  - Pruebas de integración de componentes con `Harnesses` de Angular CDK y Testing Library.

## 2. Niveles de Prueba de la Pirámide

### A. Pruebas Unitarias de Dominio (Domain Unit Tests)
- Pruebas de lógica pura e invariantes de negocio (e.g., validación de transiciones de estado de un bien, cálculo de depreciación lineal, reglas de bajas patrimoniales).
- Cero dependencias externas, ejecución instantánea (milisegundos).

### B. Pruebas de Integración de Casos de Uso y API (Integration Tests)
- Verificación de extremo a extremo de comandos y consultas (`Commands` / `Queries`):
  1. El cliente HTTP simula una llamada autenticada con token JWT y permisos específicos.
  2. El middleware de autorización evalúa el permiso.
  3. El pipeline de validación ejecuta reglas de `FluentValidation`.
  4. El handler interactúa con el `DbContext` real levantado en `Testcontainers`.
  5. Se verifican las mutaciones en PostgreSQL, los registros de auditoría generados y el código de respuesta HTTP devuelto.
- Validación de aislamiento multi-tenant: Comprobar que un usuario del Tenant A no pueda consultar ni modificar bajo ninguna circunstancia registros pertenecientes al Tenant B.

### C. Pruebas de Concurrencia
- Simulación de múltiples llamadas paralelas sobre el mismo recurso para validar el control de concurrencia optimista y la respuesta HTTP 409 Conflict ante colisiones.

## 3. Directrices de Ejecución y Aislamiento
- **Aislamiento absoluto**: Cada suite de pruebas debe ser autónoma y no depender del orden de ejecución.
- **Fixtures compartidos**: Uso de `IAsyncLifetime` y `IClassFixture` en xUnit para inicializar el contenedor PostgreSQL una sola vez por colección de pruebas, maximizando la velocidad de ejecución.
- **Datos representativos (Bogus / Data Builders)**: Creación de builders fluidos para generar bienes, responsables y dependencias de prueba sin datos sensibles reales.
