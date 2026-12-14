---
name: enterprise-changelog-docs
description: Estándar para documentación técnica viva, registro histórico de cambios (ADR, Changelog funcional), trazabilidad total y preparación de portal de documentación moderna sin costos de licencias en producción.
---

# Skill: Documentación Técnica Empresarial, ADRs & Registro Histórico Continuo

Esta skill define el protocolo de documentación técnica que cualquier agente o desarrollador debe seguir rigurosamente al realizar cambios en el sistema.

## 1. Política de Cero Costos de Licencias (100% Open Source / Free for Production)
- **Regla Estricta**: Queda terminantemente prohibido incorporar librerías, frameworks, paquetes NuGet, dependencias npm o herramientas que requieran pagos de licencias para entornos comerciales/producción (ej. prohibido Quartz.NET con licencias restrictivas si aplican, AutoMapper comercial si cambia, Syncfusion/Telerik/DevExpress de pago, etc.).
- Todo el stack debe apoyarse en licencias permisivas tipo **MIT, Apache 2.0, BSD-2/3 o PostgreSQL/Linux Foundation**.

## 2. Registro Histórico de Cambios (Changelog de Funciones)
Cada modificación, creación o refactorización de funciones debe quedar documentada en `/docs/changelog/` siguiendo la convención:

### Estructura de Registro:
1. **Archivo Maestro**: `/docs/CHANGELOG.md` basado en formato [Keep a Changelog](https://keepachangelog.com/es-ES/1.0.0/).
2. **Entradas Granulares por Función**:
   - **ID de la Función / Requerimiento**: Ej. `FUNC-ORD-001`.
   - **Tipo de Cambio**: `[ADDED]`, `[MODIFIED]`, `[DEPRECATED]`, `[FIXED]`, `[SECURITY]`.
   - **Justificación de Negocio / Técnica**: Por qué cambió la función.
   - **Impacto en Capas**: (Domain, Application CQRS, Infrastructure, UI Angular).
   - **Firma / Autor / Fecha**: Timestamp ISO-8601 y autor del cambio.

## 3. Decisiones de Arquitectura (ADR - Architecture Decision Records)
- Ubicación: `/docs/adr/XXXX-titulo-decision.md`
- Plantilla estricta:
  - **Estado**: Propuesto / Aceptado / Reemplazado.
  - **Contexto**: Problema o requerimiento del sistema legado.
  - **Decisión adoptada**: Enfoque de Clean Architecture, concurrencia o UI seleccionado.
  - **Consecuencias**: Beneficios, compensaciones y riesgos mitigados.

## 4. Arquitectura de Documentación Visual Futura
- Toda la documentación debe escribirse en **Markdown estándar con frontmatter YAML** y diagramas **Mermaid**.
- Debe estructurarse lista para ser compilada en portales modernos estáticos de alto rendimiento (como Astro Starlight, Docusaurus o VitePress, todos 100% gratuitos y de código abierto).

