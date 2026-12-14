# Estado del proyecto — `TransparenciaPuertoAdela`

- **Última actualización:** `2026-12-14`
- **Rama integradora:** `develop`
- **Estado general:** `KICKOFF CERRADO`
- **Ola actual:** Ola 0 (sin iniciar)

---

## Resumen de avance por ola

| Ola | Descripción | Estado | Rama / Merge |
|---|---|---|---|
| Kickoff | Entrevista inicial y definición de `PLAN_MAESTRO.md` | Completado (2026-12-14) | — |
| Orden 001 | Auditoría, docs iniciales y spike de inventario | En curso: `tools/importer` con `zip-inventory` y `recover-metadata` (185/185 tests, commit `da81e10`); zip público (384 archivos) verificado; corrida acotada de `ley-5189-2014` (47 documentos); pendiente revisión de seguridad/QA | `feat/orden-001` (sin push) |
| Ola 0 | Infraestructura base, solución, BD PostgreSQL y validación inicial | Pendiente | — |

---

## Bloqueos / Decisiones abiertas

- Corrida acotada contra puertoadela.gov.py realizada el 2026-12-14 (`ley-5189-2014`, 200, robots.txt respetado, 2 s entre peticiones); la corrida completa del sitio no está hecha.
- User-Agent de `tools/importer` con contacto PENDIENTE; no usar datos de contacto sin autorización expresa del dueño.
- Nada publicado; sin `git push` a `origin`.
- Dictamen `security-qa-reviewer` PENDIENTE para `tools/importer` y para el hook `.claude/hooks/block-main-edits.sh`.
- Sin commit (`feat/orden-001`): AGENTS.md §1.1, CLAUDE.md (Regla 0), `.gitignore`, `.claude/hooks/` y `.claude/settings.json`.
- Ajuste en curso: las 62 filas con título heredado quedan `needs_review`. Año NULL en las 62 (nunca inferido).

---

## Siguiente paso exacto

1. Revisión `security-qa-reviewer` de los cambios de `tools/importer` y del hook `.claude/hooks/block-main-edits.sh`.
2. Luego, definir con el dueño la importación a staging de los 384 archivos con su manifiesto.
