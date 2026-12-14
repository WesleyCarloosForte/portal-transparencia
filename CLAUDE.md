# Reglas de este repositorio para Claude Code

> **Regla 0 — Reparto obligatorio de trabajo (se aplica en cada sesión):** la sesión principal (`opus`) no lee ni escribe código: solo planifica y delega con `Agent` a los subagentes de `.claude/agents/`. Lo simple (buscar, leer, listar, resumir, correr build/tests, registrar en CHANGELOG/STATE) va **siempre** a un subagente `haiku` (`Explore`, `docs-scribe`, `test-runner`); programar y pruebas a `sonnet`; arquitectura y seguridad a `opus`. Prohibido `general-purpose`. Anunciar "▶ subagente (modelo): tarea" y "✔ subagente: resultado". Todo dockerizado. Detalle en `AGENTS.md` §1.1.

1. **Fuente maestra**: `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md`. Leer antes de implementar.
2. Primero inspeccionar el repositorio; no reiniciar ni sobrescribir un producto funcional.
3. Desarrollar un portal institucional neutral, independiente de campañas; logo oficial solo con material aprobado.
4. Stack preferente: .NET 10, Angular 22 soportado, PostgreSQL; justificar desviaciones basadas en código existente.
5. Prioridad inicial: vertical completo de una nómina (admin -> aprobación -> publicación -> búsqueda/descarga).
6. Histórico: inventario y descarga responsable, hashes y manifest; staging, revisión y aprobación humana antes de publicar.
7. Nunca inventar fechas, leyes, obligaciones, URLs, archivos ni resultados de tests; NULL y pendientes ante incertidumbre.
8. Seguridad: permisos en API, borrar nada histórico por defecto, MFA admin, archivos privados, CSRF y SSRF; no credenciales en git.
9. Mantener `docs/STATE.md`, `docs/ARCHITECTURE_MAP.md`, `docs/CHANGELOG.md`, `docs/RESULTADOS_QA.md`.
10. Cambios pequeños y revisables: describir alcance -> codificar -> build/test -> revisión -> commit.
11. El agente principal coordina y delega; no ejecutar grandes equipos de subagentes sin necesidad.
12. Nada de cambios en dominios, DNS, hosting y producción sin autorización expresa.
13. Para las primeras tareas seguir `docs/ORDEN_001_CLAUDE.md`.

---

## Integración con la plantilla (agregado al instalar el kit)

- Este repositorio nació de la plantilla Enterprise .NET + Angular. Sus reglas de gobierno están en @AGENTS.md (roles, licencias MIT/Apache-2.0, flujo Git `main`/`develop`/`feat/*`, regresión por bugfix) y siguen vigentes donde no contradigan este archivo.
- Skills: las del kit viven en `.claude/skills/`; las de la plantilla que aplican están en `.agents/skills/` y enlazadas (symlink) desde `.claude/skills/`. Lista y mapeo de subagentes por rol en `AGENTS.md` §1.1 y §5.
- `PLAN_MAESTRO.md` quedó completado en el kickoff (2026-12-14) y resume; el detalle está en `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md`.
- Documento de estado único: `docs/STATE.md` (donde el kit diga `docs/ESTADO_DEL_PROYECTO.md`, usar `docs/STATE.md`).
- Delegación por costo: lo simple (buscar, leer, listar, resumir, tests, changelog) siempre a un subagente `haiku`; ver regla permanente en `AGENTS.md` §1.1. No usar `general-purpose`.
