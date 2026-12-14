# Estado del proyecto — `TransparenciaPuertoAdela`

- **Última actualización:** `2026-12-14`
- **Rama integradora:** `develop`
- **Estado general:** `KICKOFF CERRADO`
- **Ola actual:** Fase 2 (base técnica) CERRADA EN PUNTO ESTABLE, PARCIAL: F2-BE y F2-FE hechos; F2-QA, F2-RUN y F2-SEC pendientes. **PAUSA** hasta la orden del dueño. Sin commits de fase 2 en `feat/fase-2-base` (cambios sin commitear). Plan: `docs/PLAN_FASE_2.md`

---

## Resumen de avance por ola

| Ola | Descripción | Estado | Rama / Merge |
|---|---|---|---|
| Kickoff | Entrevista inicial y definición de `PLAN_MAESTRO.md` | Completado (2026-12-14) | — |
| Orden 001 | Auditoría, docs iniciales y spike de inventario | Cerrada y pusheada (commit `0264b82`): inventario del zip (384/384 SHA-256 OK, 375 únicos, 62 imágenes `needs_review`); corrida acotada `ley-5189-2014`; candado (hook) y Regla 0; 185/185 tests. Revisión `security-qa-reviewer` iniciada y detenida por pedido del dueño: SIN dictamen, queda para el final | `feat/orden-001` (pusheada a `origin`) |
| Fase 2 | Base técnica: API, Angular, PostgreSQL, migraciones, login, roles, contenedores | PARCIAL, en punto estable y PAUSADA. Hecho: F2-BE (API, EF Core, Identity, MFA, auditoría, Docker) y F2-FE (Angular login/MFA/admin). Tests: unitarios 17/17, integración 57/57, `tools/importer` 185/185; `docker compose up` real OK. Pendiente: F2-QA, F2-RUN, F2-SEC. Sin commits de fase 2 | `feat/fase-2-base` (desde `feat/orden-001`); sin commits propios aún |
| Ola 0 | Infraestructura base, solución, BD PostgreSQL y validación inicial | Absorbida por Fase 2 según plan (solución, PostgreSQL y compose ya creados) | — |

---

## Bloqueos / Decisiones abiertas

- **Orden del dueño:** Fase 2 PAUSADA hasta su orden. No lanzar F2-QA, F2-RUN ni F2-SEC sin ella.
- Corrida acotada contra puertoadela.gov.py realizada el 2026-12-14 (`ley-5189-2014`, 200, robots.txt respetado, 2 s entre peticiones); la corrida completa del sitio no está hecha.
- User-Agent de `tools/importer` con contacto PENDIENTE; no usar datos de contacto sin autorización expresa del dueño.
- Nada publicado.
- Dictamen `security-qa-reviewer` PENDIENTE (sin dictamen) para `tools/importer`, el hook `.claude/hooks/block-main-edits.sh` y fase 2 (F2-SEC). Se hace al final.
- Sin integración continua (CI) por decisión del dueño; no crear `.github/workflows` (prevalece sobre el plan §10).
- Matriz legal (`docs/MATRIZ_CUMPLIMIENTO.md`) sin validar con asesoría ni UTA.
- Marca y paleta definitiva PENDIENTE del dueño; la fase 2 usa paleta neutral provisional sin logo. `docs/DESIGN_SYSTEM.md` inexistente (puerta de fase 1 no cerrada).
- Mapa rol→permisos (`Security/Autorizacion/MapaPermisos.cs`) PROVISIONAL: validar por el dueño.
- Licencias de paquetes NuGet y npm de fase 2 (incluidas transitivas de Brighter: Polly, Newtonsoft.Json, NJsonSchema, OpenTelemetry; y NuGet de tests) sin verificar por `trivy` (F2-RUN).
- `develop` sigue en el commit inicial `b8c5f71` (sin reglas de gobierno ni candado). Cuándo actualizarlo: PENDIENTE del dueño.
- CQRS / Paramore.Brighter: IMPLEMENTADO en fase 2 (Brighter 10.8.2, MIT) para comandos de Security (login, logout, configurar/activar MFA, crear usuario); lecturas sin Brighter. Contradice el plan §3 (que decía sin Brighter). PENDIENTE confirmación del dueño.
- Versiones: resueltas en fase 2 (.NET SDK 10.0, EF Core 10.0.16, Npgsql 10.0.4, Angular 22.3.3, TypeScript 6.0.3, Node 24, Vitest 5.1.2). Ver `docs/PLAN_FASE_2.md` §2.
- Campos de `POST /api/admin/usuarios` resueltos (`{email, nombre, password, roles[]}`, password inicial provisional). Filtros de `GET /api/auditoria` definidos en `docs/API_FASE2.md`.
- Discrepancia a resolver en F2-QA: nombre de la cookie de sesión. `Security/Identidad/SeguridadServiceCollectionExtensions.cs` define `NombreCookieSesion = "portal.sid"`; `Api/Program.cs` fija `portal.af`; `docs/API_FASE2.md` usa `portal.af`. Verificar cuál se emite y unificar.

### Riesgos conocidos de fase 2 (no bloquean la pausa)

- Tests de integración intermitentes en paralelo (posible estado estático de Brighter, no verificado; mitigado con `DisableTestParallelization`).
- Sin recuperación de MFA (códigos de respaldo ni reinicio).
- Sin protección de replay TOTP; clave del autenticador sin cifrar.
- `ForwardedHeaders` confía en redes privadas: no publicar el puerto de la API en producción.
- Mensajes de Identity en inglés.
- Sin endpoints para desactivar ni editar usuarios.
- Migración inicial con SQL de trigger de inmutabilidad agregado a mano.
- Contraste de colores y accesibilidad (WCAG 2.2 AA) no medidos con herramienta.
- CSP con `style-src 'unsafe-inline'` (necesario por Angular).

---

## Siguiente paso exacto

Esperar la orden del dueño. Luego, en este orden: **F2-QA** (E2E front+API en navegador: login, MFA, alta de usuario, auditoría; tests de expiración de sesión de 30 min y del filtro desde/hasta de auditoría; regresión) → **F2-RUN** (`trivy fs --scanners license .`, build y tests) → **F2-SEC** (`security-qa-reviewer`, dictamen `APROBADO`) → merge `--no-ff` a `develop`, según `docs/PLAN_FASE_2.md` §8.
