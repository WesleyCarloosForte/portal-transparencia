# Estado del proyecto — `TransparenciaPuertoAdela`

- **Última actualización:** `2026-12-15` (hora de Paraguay)
- **Rama integradora:** `develop`
- **Estado general:** `FASE 3 EN PLANIFICACIÓN — PLAN REDACTADO Y REVISADO, SIN CÓDIGO`
- **Ola actual:** Fase 3 (vertical completo de una nómina). Plan: `docs/PLAN_FASE_3.md` (estado PROPUESTA, pendiente de decisiones D1-D9 de Dalvi). Rama de trabajo: `feat/fase-3-nomina` desde `develop` `4e5ad8a`.
- **Fase 2:** `CERRADA E INTEGRADA` en `develop` (merge `--no-ff` `4e5ad8a`), dictamen `F2-SEC` APROBADO (`docs/RESULTADOS_QA.md`, sección F2-CLOSE). La pausa anterior queda superada.

---

## Resumen de avance por ola

| Ola | Descripción | Estado | Rama / Merge |
|---|---|---|---|
| Kickoff | Entrevista inicial y definición de `PLAN_MAESTRO.md` | Completado (2026-12-14) | — |
| Orden 001 | Auditoría, docs iniciales y spike de inventario | Cerrada con dictamen F2-SEC APROBADO (`docs/RESULTADOS_QA.md`, F2-CLOSE). Detalle de cada tarea OR1-01 a OR1-08 en `docs/BACKLOG.md`: sin cambios en esta actualización | `feat/orden-001`; integrada en `develop` vía Fase 2 |
| Fase 2 | Base técnica: API, Angular, PostgreSQL, migraciones, login, roles, contenedores | **Completada, aprobada e integrada en `develop`** (`F2-BE`, `F2-FE`, `F2-QA`, `F2-RUN`, `F2-DOC`, `F2-SEC: APROBADO`). `.NET` `17/17` unit + `60/60` int + `4/4` reg + `185/185` importer; `web` build 0 err + `21/21` Vitest; E2E Playwright `2/2` idempotentes; `trivy` 0 hallazgos prohibidos | `feat/fase-2-base` → merge `--no-ff` `4e5ad8a` en `develop` |
| Fase 3 | Vertical completo de una nómina (admin -> aprobación -> publicación -> búsqueda/descarga) | **Plan PROPUESTA redactado y revisado, sin código**; pendiente D1-D9 | `feat/fase-3-nomina` (desde `develop` `4e5ad8a`) |
| Ola 0 | Infraestructura base, solución, BD PostgreSQL y validación inicial | Absorbida por Fase 2 según plan (solución, PostgreSQL y compose ya creados) | — |

---

## Bloqueos / Decisiones abiertas

- **Decisiones de Dalvi pendientes (Fase 3):** D1-D9 en `docs/PLAN_FASE_3.md` §11. Todas están `RECOMENDADO — espera decisión de Dalvi`; ninguna resuelta. Preguntas P1-P11 abiertas en el mismo apartado.
- Corrida acotada contra puertoadela.gov.py realizada el 2026-12-14 (`ley-5189-2014`, 200, robots.txt respetado, 2 s entre peticiones); la corrida completa del sitio no está hecha.
- User-Agent de `tools/importer` con contacto PENDIENTE; no usar datos de contacto sin autorización expresa del dueño.
- Nada publicado.
- Sin integración continua (CI) por decisión del dueño; no crear `.github/workflows` (prevalece sobre el plan §10).
- Matriz legal (`docs/MATRIZ_CUMPLIMIENTO.md`) sin validar con asesoría ni UTA.
- Marca y paleta definitiva PENDIENTE del dueño; la fase 2 usa paleta neutral provisional sin logo. `docs/DESIGN_SYSTEM.md` inexistente (puerta de fase 1 no cerrada).
- Mapa rol→permisos (`Security/Autorizacion/MapaPermisos.cs`) PROVISIONAL: validar por el dueño. Fase 3 propone cambios de permisos (`publications.publish`, `publications.retire`) pendientes de D3 y D9.
- CQRS / Paramore.Brighter: IMPLEMENTADO en fase 2 (Brighter 10.8.2, MIT) para comandos de Security (login, logout, configurar/activar MFA, crear usuario); lecturas sin Brighter. Contradice el plan §3 de fase 2 (que decía sin Brighter). PROVISORIO — revisar; pendiente confirmación del dueño.
- `develop` integra la fase 2 (merge `4e5ad8a`). El commit `b8c5f71` que figuraba como inicial ya no es el estado de `develop`.
- Versiones: resueltas en fase 2 (.NET SDK 10.0, EF Core 10.0.16, Npgsql 10.0.4, Angular 22.3.3, TypeScript 6.0.3, Node 24, Vitest 5.1.2). Ver `docs/PLAN_FASE_2.md` §2.
- Campos de `POST /api/admin/usuarios` resueltos (`{email, nombre, password, roles[]}`, password inicial provisional). Filtros de `GET /api/auditoria` definidos en `docs/API_FASE2.md`.
- Discrepancia de cookies resuelta en `docs/API_FASE2.md` (`portal.sid` sesión, `portal.af` secreto Antiforgery, `XSRF-TOKEN` solicitud) y `TimeProvider` cableado en `portal.sid` y `SecurityStampValidator`.

### Pendientes provisorios (para Fase 3 y registros)

- `docs/PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md` (línea 60) y `docs/PLAN_FASE_2.md` (línea 40): marcar Brighter como PROVISORIO (L31). No aplicado en esta actualización.
- `docs/BACKLOG.md` W2-04 y W2-05 usan `/api/v1/...` y `PATCH`; el plan usa `/api/admin/...` y `/api/publico/...` con `PUT` (D6 pendiente). Sin cambiar hasta D6.
- `docs/BACKLOG.md` W2-04 exige `publications.publish`; D3 está pendiente.
- Fecha de cierre de Fase 2: `docs/RESULTADOS_QA.md` (F2-CLOSE) y `docs/CHANGELOG.md` 0.2.0 registran `2026-12-16` (UTC). Esta actualización usa `2026-12-15` (hora de Paraguay). Revisar la coherencia de fechas.
- `docs/RESULTADOS_QA.md` secciones OR1, OR1b y OR1c dicen "Dictamen PENDIENTE" en algún punto; el dictamen F2-SEC (F2-CLOSE) cubre Orden 001 y Fase 2. Revisar la contradicción.
- Observación informativa de F2-SEC: 45 paquetes `devDependencies` de build de Angular CLI con licencias MPL-2.0, ISC, BSD, CC-BY-4.0 y BlueOak-1.0.0, fuera del runtime de Nginx. Registro en `AGENTS.md` §4 pendiente si el dueño lo requiere.
- Nómina real autorizada por el municipio: PENDIENTE (D8; PMP:271; BACKLOG W2-10).

### Riesgos conocidos de fase 2 (no bloquean)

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

Dalvi decide D1-D9 (`docs/PLAN_FASE_3.md` §11). Después, `backend-implementer` arranca el **núcleo de Fase 3** (tarea 3a de `docs/PLAN_FASE_3.md` §7, sin decisiones previas: entidades, migración EF Core, máquina de estados). Las tareas que dependen de D1-D9 no arrancan antes de su decisión.
