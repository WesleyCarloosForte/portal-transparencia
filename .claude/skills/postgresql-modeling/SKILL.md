---
name: postgresql-modeling
description: Modela PostgreSQL, migraciones y consultas del portal
---

# Objetivo

Diseñá esquema normalizado con publicaciones, archivos, módulos, leyes, relaciones muchos a muchos, revisiones, lotes de importación, redirecciones y auditoría. Documentá claves únicas y restricciones. Separá fechas de documento, período, publicación, descubrimiento e importación; NULL cuando se desconocen. Implementá idempotencia de lote y deduplicación por SHA-256 + identidad lógica de publicación. Migraciones reversibles cuando sea viable y pruebas sobre PostgreSQL real. Añadí índices con evidencia de consultas; no preoptimices. No sobrescribas históricos ni elimines registros de auditoría.

## Regla común

Leer el Plan Maestro, entregar un cambio mínimo demostrable, registrar archivos y comandos usados, ejecutar las pruebas pertinentes y reportar límites sin fingir resultados.
