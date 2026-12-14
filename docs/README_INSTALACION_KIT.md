# Kit para Claude Code — Puerto Adela

Contiene un **plan maestro** (documento rector), `CLAUDE.md` (reglas del repositorio), **9 skills** específicas (`.claude/skills/*/SKILL.md`), **5 subagentes** (`.claude/agents/*.md`) y la primera orden de trabajo. No contiene aplicación desarrollada ni datos descargados del portal.

## Instalación

1. Crear copia de seguridad/commit del repositorio del portal.
2. Descomprimir el ZIP aparte y revisar su contenido.
3. Copiar `PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` a la raíz del repositorio.
4. Fusionar `CLAUDE.md` con el existente, si lo hay; no reemplazar reglas útiles del proyecto.
5. Copiar `.claude/skills/*` y `.claude/agents/*`; resolver colisiones de nombres.
6. Copiar `docs/ORDEN_001_CLAUDE.md`.
7. Abrir el repositorio con Claude Code. Comprobar con `/skills`, `/agents` y `/doctor` si esa versión los admite.
8. Primer mensaje: «Leé el Plan Maestro y `docs/ORDEN_001_CLAUDE.md`; ejecutá solo la auditoría y el inventario de una página, sin modificar producción».

## Advertencias

No ejecutar scripts de terceros sin revisarlos. No cargar credenciales en el chat o repositorio. No descargar datos en masa sin autorización y respeto a las políticas del sitio. No publicar información histórica de manera indiscriminada; la aprobación es institucional.

Documentación oficial: https://code.claude.com/docs/en/skills y https://code.claude.com/docs/en/sub-agents
