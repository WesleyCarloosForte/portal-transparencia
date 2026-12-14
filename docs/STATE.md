# Estado del proyecto — `TransparenciaPuertoAdela`

- **Última actualización:** `2026-12-14`
- **Rama integradora:** `develop`
- **Estado general:** `KICKOFF CERRADO`
- **Ola actual:** Fase 2 PAUSADA en planificación (sin código); plan en `docs/PLAN_FASE_2.md`

---

## Resumen de avance por ola

| Ola | Descripción | Estado | Rama / Merge |
|---|---|---|---|
| Kickoff | Entrevista inicial y definición de `PLAN_MAESTRO.md` | Completado (2026-12-14) | — |
| Orden 001 | Auditoría, docs iniciales y spike de inventario | Cerrada y pusheada (commit `0264b82`): inventario del zip (384/384 SHA-256 OK, 375 únicos, 62 imágenes `needs_review`); corrida acotada `ley-5189-2014`; candado (hook) y Regla 0; 185/185 tests. Revisión `security-qa-reviewer` iniciada y detenida por pedido del dueño: SIN dictamen, queda para el final | `feat/orden-001` (pusheada a `origin`) |
| Fase 2 | Base técnica: API, Angular, PostgreSQL, migraciones, login, roles, contenedores | PAUSADA en planificación. Sin código. Subagentes Sonnet lanzados y detenidos antes de crear archivos (git limpio). Plan: `docs/PLAN_FASE_2.md` | `feat/fase-2-base` (desde `feat/orden-001`) |
| Ola 0 | Infraestructura base, solución, BD PostgreSQL y validación inicial | Pendiente (absorbida por Fase 2 según plan) | — |

---

## Bloqueos / Decisiones abiertas

- Corrida acotada contra puertoadela.gov.py realizada el 2026-12-14 (`ley-5189-2014`, 200, robots.txt respetado, 2 s entre peticiones); la corrida completa del sitio no está hecha.
- User-Agent de `tools/importer` con contacto PENDIENTE; no usar datos de contacto sin autorización expresa del dueño.
- Nada publicado.
- Dictamen `security-qa-reviewer` PENDIENTE (sin dictamen) para `tools/importer`, el hook `.claude/hooks/block-main-edits.sh` y fase 2. Se hace al final.
- Sin integración continua (CI) por decisión del dueño; no crear `.github/workflows` (prevalece sobre el plan §10).
- Matriz legal (`docs/MATRIZ_CUMPLIMIENTO.md`) sin validar con asesoría ni UTA.
- Marca y paleta definitiva PENDIENTE del dueño; `docs/DESIGN_SYSTEM.md` inexistente (puerta de fase 1 no cerrada).
- Licencias de paquetes NuGet de tests sin verificar por `trivy`.
- `develop` sigue en el commit inicial `b8c5f71` (sin reglas de gobierno ni candado). Cuándo actualizarlo: PENDIENTE.
- Versiones exactas de SDK .NET, Node y Angular minor: PENDIENTE, verificar al retomar fase 2.
- CQRS / Paramore.Brighter en fase 2: PENDIENTE confirmar (el plan de fase 2 propone no usarlo por ahora; 0.1.0 lo registró como decisión previa).

---

## Siguiente paso exacto

Esperar la orden del dueño y lanzar F2-BE y F2-FE en paralelo sobre `feat/fase-2-base`, según `docs/PLAN_FASE_2.md`.
