---
name: architecture-enterprise
description: Estándar y directrices de arquitectura de software empresarial modular, escalable y mantenible con DDD táctico, Clean Architecture y mensajería desacoplada. 100% librerías y componentes de código abierto gratuitos.
---

# Enterprise Software Architecture (.NET & Full-Stack)

Esta skill define los principios, estándares y patrones de diseño para sistemas empresariales robustos, mantenibles y preparados para alta concurrencia y crecimiento modular.

## 1. Principio Fundamental: Zero-License Cost (100% Free / Open Source)
- **Cero dependencias comerciales o licencias de pago**: Toda la arquitectura debe construirse sobre librerías permissivas (MIT, Apache 2.0, BSD).
- En .NET: Evitar MediatR v13+ o librerías de pago para exportación de reportes o mediación. Usar **mediadores nativos sobre `IServiceProvider`**, **Wolverine**, o canales nativos de .NET (`System.Threading.Channels`). Para reportes/documentos, usar librerías libres (como `QuestPDF` en modo Community si aplica las reglas gratuitas o motores basados en HTML/Templates a PDF nativos/Puppeteer/SkiaSharp).

## 2. Clean Architecture & Modular Monolith / DDD
La solución debe organizarse bajo separación rigurosa de responsabilidades:
- **Core / Domain**:
  - Entidades de Dominio, Objetos de Valor (Value Objects), Eventos de Dominio (`IDomainEvent`), Enums y Excepciones de Dominio.
  - Independencia total de bases de datos, frameworks web y librerías externas.
  - Invariantes de negocio encapsuladas en métodos de dominio, evitando modelos anémicos en operaciones críticas.
- **Application**:
  - Casos de uso (Commands y Queries) bajo patrón CQRS.
  - DTOs de entrada y salida desacoplados de las entidades de base de datos.
  - Interfaces de abstracción para repositorios, servicios externos, unidades de trabajo (`IUnitOfWork`) y auditoría.
  - Pipelines transversales: Validación (`FluentValidation`), Registro de auditoría, Manejo de excepciones, Medición de métricas.
- **Infrastructure**:
  - Implementación de acceso a datos con **EF Core** y proyecciones de alto rendimiento o **Dapper**.
  - Adaptadores para servicios externos (correo, almacenamiento de archivos, generadores de reportes, códigos QR).
  - Contextos de base de datos (`DbContext`), mapeos Fluent API, migraciones y transaccionalidad.
- **Presentation / API**:
  - Controladores delgados o Minimal APIs.
  - Serialización estricta en JSON (CamelCase, manejo UTC para fechas).
  - Middleware global de excepciones estándar RFC 7807 (`ProblemDetails`).

## 3. Modularidad y Delimitación de Contextos (Bounded Contexts)
- **Módulos desacoplados**: Cada módulo funcional (e.g., Inventario, Auditoría, Configuración, Mantenimiento) mantiene sus propias entidades, contratos y casos de uso.
- **Comunicación entre módulos**:
  - Dentro del mismo proceso: Eventos de dominio o consultas a través de interfaces bien definidas (`Queries` / contratos públicos del módulo).
  - **Consultas cruzadas seguras**: Cuando un módulo requiere datos de otro (ej. Responsables de bienes, Oficinas/Dependencias), se expone un contrato de búsqueda liviano (`IResponsibleLookupService`, `IUnitLookupService`) que retorna únicamente los campos indispensables (ID, Código, Nombre, Cargo, Activo) sin conceder acceso al módulo ni exponer entidades completas.

## 4. Concurrencia y Resiliencia
- **Concurrencia Optimista**:
  - Tokens de concurrencia (`RowVersion` o `xmin` de PostgreSQL) en todas las entidades modificables.
  - Retorno HTTP 409 (Conflict) ante colisiones con mensajes claros para refrescar y reintentar.
- **Idempotencia**:
  - Operaciones críticas (altas de lote, bajas definitivas, transferencias masivas) deben aceptar un encabezado `Idempotency-Key` o token único para evitar duplicaciones por reintentos de red.
- **Transacciones atómicas**: Uso estricto de transacciones de base de datos (`BeginTransactionAsync`) cuando una operación involucre múltiples agregados o genere registros de trazabilidad/actas simultáneas.

## 5. Rendimiento y Escalabilidad
- **Paginación Estricta y Obligatoria en Backend (Prohibida en Frontend)**:
  - **Toda** consulta de listados, catálogos, historiales, auditoría y selectores/finders debe paginarse a nivel de base de datos con `Skip()` y `Take()` (o cursor/keyset pagination).
  - **Bajo ninguna circunstancia** se traen conjuntos completos de datos a memoria o al cliente para que el frontend "filtre o pagine localmente".
  - Límites de seguridad: Tamaño de página predeterminado de 10 a 25 registros; tamaño máximo permitido de 100 registros por solicitud para prevenir denegación de servicio por memoria (OOM).
  - El backend retorna siempre una estructura unificada:
    ```csharp
    public record PagedResult<T>(
        IReadOnlyList<T> Items,
        int PageNumber,
        int PageSize,
        int TotalCount,
        int TotalPages,
        bool HasPreviousPage,
        bool HasNextPage
    );
    ```
- Todas las consultas de solo lectura deben usar `AsNoTracking()`.
- Proyecciones dirigidas con `.Select()` para evitar transferir columnas innecesarias de la base de datos a la memoria.
- Caché distribuida o en memoria con `IMemoryCache` o Redis para catálogos estáticos y configuraciones de tenant.
## 6. Manejo Estricto de Fechas y Zonas Horarias (Paraguay - America/Asuncion)
- **Almacenamiento e Instantes**:
  - Toda fecha y hora en base de datos PostgreSQL se almacena como `timestamptz` en UTC.
  - En C#, se modela con `DateTimeOffset` inyectando `TimeProvider` del sistema (prohibido `DateTime.Now` o `DateTime.UtcNow`).
  - La zona horaria legal de negocio es la de Paraguay: IANA `America/Asuncion` (`TimeZoneInfo.FindSystemTimeZoneById("America/Asuncion")`), soportando automáticamente los cambios de horario de verano/invierno oficiales.
  - Para fechas de calendario puras (ej. fecha de compra, fecha de vencimiento de garantía): usar `date` en PostgreSQL y `DateOnly` en .NET.
  - Rango de reportes y consultas por fecha: convertir las fechas locales a rangos semiabiertos UTC (`>= 00:00 local UTC` y `< (hasta + 1 día) 00:00 local UTC`).

## 7. Biblioteca de Bloques Reutilizables (Shared Kernel / Common Building Blocks)
- **Principio DRY Empresarial**: Toda función, utilidad, componente o cálculo con potencial de reutilización transversal NO se duplica entre módulos.
- Se centralizan en un bloque compartido (`Shared` o `Common`) de alcance backend y frontend:
  - **Backend**:
    - Abstracciones de paginación (`PagedResult<T>`, `PaginationFilter`).
    - Extensiones para proyecciones y consultas dinámicas de EF Core.
    - Generadores y validadores criptográficos o de códigos QR.
    - Envoltorios de resultados de operación (`Result<T>`, `Error`).
    - Conversor centralizado de zonas horarias de Paraguay.
  - **Frontend**:
    - **Clase Única de Llamados API (`ApiClientService`)**: Todo llamado HTTP pasa por una única clase base que inyecta automáticamente el token Bearer y el `X-Tenant-Id`, serializa parámetros de paginación y centraliza el tratamiento de errores.
    - Servicios utilitarios de formateo de moneda paraguaya (`Guaraníes - PYG` con separadores de miles de puntos).
    - Pipes y utilidades de fechas formateadas a hora paraguaya.
    - Componentes atómicos y moleculares reutilizables: Modales de búsqueda (`Finders`), escáneres QR, cards adaptativas, badges de estado patrimonial, etc.

## 8. Estándar de Organización de Archivos (1 Clase / 1 Interfaz por Archivo)
- **Regla Estricta (Single Type Per File)**:
  - Tanto en Backend (.NET C#) como en Frontend (TypeScript / Angular), cada clase, interfaz, record, enum, DTO, Command, Query o Handler debe residir en su propio archivo individual nombrado exactamente igual al tipo que contiene.
  - Queda prohibido agrupar múltiples clases, interfaces o DTOs dentro de un mismo archivo monolítico.
