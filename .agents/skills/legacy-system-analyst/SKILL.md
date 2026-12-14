---
name: legacy-system-analyst
description: Protocolo de ingeniería inversa forense para recuperar modelos relacionales, inferir invariantes de negocio, deducir flujos y generar especificaciones limpias a partir de texto no estructurado, dumps SQL, CSVs o fragmentos de base de datos de sistemas legados.
---

# Skill: Analista de Sistemas Senior & Ingeniería Inversa Forense de Datos

Esta skill se activa cuando el usuario proporciona fragmentos de texto, volcados SQL, esquemas DDL desordenados, salidas de consola o tablas con datos de un sistema legado que se perdió o no tiene código fuente.

## Protocolo de Análisis en 4 Fases

### Fase 1: Extracción Estructural y Topológica
1. **Identificación de Tablas y Columnas**:
   - Extraer todas las entidades candidatas del texto.
   - Detectar tipos de datos primitivos (IDs numéricos, GUIDs, cadenas, flags booleanos como `0/1`, `S/N`, timestamps).
2. **Deducción de Claves Primarias y Foráneas Implícitas**:
   - Mapear claves primarias naturales o compuestas.
   - Deducir relaciones foráneas por convención de nombres (ej. `id_cliente` en tabla `pedidos` apunta a tabla `clientes`).
   - Identificar tablas intermedias (Muchos a Muchos) y tablas de auditoría/historial.
3. **Diagrama de Entidad-Relación (Mermaid)**:
   - Generar obligatoriamente un diagrama `erDiagram` detallando la cardinalidad (`||--o{`, `}|--|{`, etc.).

### Fase 2: Minería de Reglas de Negocio e Invariantes
1. **Detección de Ciclos de Vida y Máquinas de Estado**:
   - Analizar columnas como `estado`, `status_id`, `flag_anulado` para deducir el flujo de vida del registro.
   - Construir el `stateDiagram-v2` del proceso de negocio (ej. Borrador -> Confirmado -> Facturado -> Anulado).
2. **Cálculos y Fórmulas Implícitas**:
   - Detectar totales, subtotales, impuestos, descuentos o saldos pendientes inferidos a partir de los datos.
   - Especificar qué campos son calculados (derivados) y cuáles son de almacenamiento persistente.
3. **Reglas de Integridad y Validación**:
   - Qué campos no pueden ser nulos lógicamente.
   - Reglas de negocio no escritas (ej. "no se puede anular un pedido si ya tiene una factura vinculada").

### Fase 3: Detección de Anomalías y Deuda Técnica del Legado
1. **Datos Huérfanos o Inconsistentes**:
   - Resaltar registros que no cumplen relaciones foráneas claras.
2. **Campos Obsoletos o Flags Mágicos**:
   - Señalar columnas con valores crípticos (ej. `campo1`, `tipo = 'X'`) para pedir aclaración o inferir su propósito según el contexto.
3. **Estrategia de Normalización (DDD)**:
   - Proponer la separación del modelo legado en **Aggregates, Entities y Value Objects** limpios para la nueva arquitectura .NET.

### Fase 4: Generación de la Matriz de Reconstrucción Funcional
Traducir todo el análisis en un documento estructurado que servirá como entrada para OpenSpec (`/opsx-propose`):
- **Glosario Ubicuo** (Domain-Driven Design).
- **Matriz de Casos de Uso / Comandos CQRS**:
  - `Create[Entity]Command`
  - `Update[Entity]Command`
  - `Process[Entity]Command`
- **Matriz de Consultas / Queries**:
  - Filtros requeridos, paginación, proyecciones DTO optimizadas.
- **Permisos Granulares Requeridos**:
  - `[Modulo].[Entidad].[Accion]` (ej. `Sales.Invoices.Approve`).
