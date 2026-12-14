---
name: postgresql-expert
description: Especialista en diseño, modelado, optimización y administración avanzada de PostgreSQL para aplicaciones empresariales en .NET y Entity Framework Core (Npgsql). 100% de código abierto.
---

# PostgreSQL Enterprise Database Expert

Esta skill proporciona las mejores prácticas para el diseño de esquemas, rendimiento, seguridad a nivel de filas, tipos avanzados y consultas de alta eficiencia en PostgreSQL utilizando .NET 10 y Npgsql.

## 1. Integración con .NET 10 y Npgsql
- **Mapeo nativo de tipos**:
  - Fechas y Horas: Uso obligatorio de `timestamptz` mapeado a `DateTimeOffset` o `DateTime` en UTC.
  - Fechas de calendario: `date` mapeado a `DateOnly`.
  - Horas: `time without time zone` mapeado a `TimeOnly`.
  - UUIDs: `uuid` nativo mapeado a `Guid`.
  - JSON / JSONB: Uso de `jsonb` para metadatos dinámicos, especificaciones técnicas de bienes, atributos personalizados y logs de cambios históricos.
  - Full-Text Search: `tsvector` y `tsquery` con soporte para español (`spanish` dictionary) para búsquedas rápidas sobre descripciones, marcas y series de bienes.
- **Concurrencia Optimista con Npgsql**:
  - Mapear el atributo de concurrencia a la columna de sistema `xmin` de PostgreSQL:
    ```csharp
    modelBuilder.Entity<BienPatrimonial>()
        .UseXminAsConcurrencyToken();
    ```

## 2. Estrategias de Indexación y Optimización
- **Índices Estratégicos**:
  - Índices B-Tree compuestos en claves foráneas y columnas de filtro frecuente (e.g., `(tenant_id, dependencia_id, estado)`).
  - Índices parciales (`Partial Indexes`): Ideales para exclusión lógica (`WHERE deleted_at IS NULL`) o estados críticos (`WHERE estado = 'Activo'`).
  - Índices GIN sobre columnas `jsonb` y columnas de búsqueda textual `tsvector`.
- **Análisis de Rendimiento**:
  - Uso riguroso de `EXPLAIN (ANALYZE, BUFFERS)` para diagnosticar escaneos secuenciales innecesarios (`Seq Scan`) y optimizar consultas complejas.
  - Configuración de pool de conexiones optimizado en Npgsql (`Pooling=true; Minimum Pool Size=5; Maximum Pool Size=100; Connection Idle Lifetime=300`).

## 3. Row-Level Security (RLS) y Aislamiento de Datos
- Implementación de **Row-Level Security** nativa de PostgreSQL como capa de defensa en profundidad para esquemas multi-inquilino o políticas de visibilidad de datos sensibles:
  ```sql
  ALTER TABLE bienes ENABLE ROW LEVEL SECURITY;
  CREATE POLICY tenant_isolation_policy ON bienes
      USING (tenant_id = current_setting('app.current_tenant_id')::uuid);
  ```
- Configuración de variables de sesión en tiempo de conexión mediante interceptores de EF Core (`DbConnectionInterceptor`) o funciones de contexto.

## 4. Particionamiento y Manejo de Históricos
- Particionamiento declarativo por rango (`PARTITION BY RANGE (created_at)`) para tablas de auditoría, logs de trazabilidad o eventos patrimoniales de alto crecimiento anual.
- Estrategias de retención y archivado histórico sin impacto en el rendimiento de transacciones operativas.

## 5. Convenciones y Buenas Prácticas
- Nomenclatura en minúsculas y `snake_case` para tablas, columnas, esquemas y restricciones (`idx_`, `fk_`, `chk_`).
- Claves primarias estándar basadas en `uuid` v7 (ordenables cronológicamente) o claves compuestas claras donde sea indispensable.
- Restricciones de integridad (`CHECK constraints`) a nivel de base de datos para validar rangos de montos, estados permitidos y coherencia de fechas.
