# Resultados de QA — `TransparenciaPuertoAdela`

Registro de evidencia **real** de build, pruebas, escaneos y revisiones. No se registran resultados que no se hayan ejecutado. Cada entrada distingue: verificación local/unitaria, integración con PostgreSQL real y pruebas contra servicios externos reales (`AGENTS.md` §6).

## Plantilla por tarea

```
## <ID de tarea> — <título>
- Fecha (UTC):
- Rama / commit:
- Entorno: (cloud / máquina del dueño; versiones de herramientas)
- Comandos ejecutados y resultado real:
  - `<comando>` → <resumen: N pasan / N fallan / error exacto>
- Unitarias:
- Integración (PostgreSQL real):
- Servicios externos reales (si aplica):
- Licencias (`trivy fs --scanners license .`):
- Dictamen security-qa-reviewer: APROBADO / OBSERVADO / PENDIENTE
- Pendientes / no verificado:
```

---

## OR1 — Orden 001 (auditoría y spike de inventario)

- **Herramienta:** `tools/importer` (consola .NET 10). Pruebas en `tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests`.
- **Fecha (UTC):** 2026-12-14
- **Rama / commit:** `feat/orden-001`
- **Entorno:** cloud, contenedor Docker `mcr.microsoft.com/dotnet/sdk:10.0`.
- **Comando:** `docker run --rm -v <repo>:/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests` (en el entorno cloud se agregó `--network host`, CA del proxy y variables de proxy solo para el restore NuGet).
- **Resultado final 2026-12-14:** Passed 175, Failed 0, Skipped 0, Total 175.
- **Unitarias / integración local:** tipo unitarias e integración local en loopback (servidores TCP/TLS propios). Sin PostgreSQL (no aplica a este módulo).
- **Servicios externos reales:** sin red externa. NO se ejecutó contra `puertoadela.gov.py`.
- **Historia:**
  - 1ª corrida: 107/107.
  - Revisión de seguridad 1 (`security-qa-reviewer`): APROBADO CON CAMBIOS, 12 hallazgos corregidos; corrida 157/157.
  - Revisión 2: APROBADO CON CAMBIOS, 6 hallazgos corregidos; corrida 174/175 (el test de regresión detectó que no se bloqueaba `::ffff:0:0/96`); corregido → 175/175.
- **Licencias (`trivy fs --scanners license .`):** no ejecutado (trivy no instalado en el entorno).
- **Corrida real del inventario:** no ejecutada.
- **Nota:** los tests de regex que expiran dependen de que el patrón supere 100 ms en la máquina (no medido).
- **Dictamen security-qa-reviewer:** APROBADO CON CAMBIOS en las dos revisiones; hallazgos corregidos (ver Historia). Dictamen final: PENDIENTE.
- **Pendiente:** el dueño ya descargó archivos del portal con Codex en su máquina; la siguiente corrida será inventario/hash de esa copia local, no descarga.
- **Actualización 2026-12-14:** la corrida real sobre el zip y el sitio se registra en OR1c.

---

## OR1b — Gobierno: delegación y hook de bloqueo

- **Fecha (UTC):** 2026-12-14
- **Rama / commit:** `feat/orden-001` (sin commit).
- **Entorno:** no informado.
- **Comandos ejecutados y resultado real:**
  - Auditoría de `model` en `.claude/agents/` → 8/8 agentes con el modelo correcto.
  - Hook `.claude/hooks/block-main-edits.sh`, casos manuales → 5/5 con el exit code esperado.
  - Bloqueo real de Edit/Write desde la sesión principal dentro del repo → verificado.
- **Unitarias:** no aplica.
- **Integración (PostgreSQL real):** no aplica.
- **Servicios externos reales:** no aplica.
- **Licencias (`trivy fs --scanners license .`):** no ejecutado.
- **Dictamen security-qa-reviewer:** PENDIENTE.
- **Pendientes / no verificado:** el hook no cubre escrituras vía Bash. Revisión de `security-qa-reviewer` pendiente.

---

## OR1c — Zip público, recuperación de metadatos y corrida acotada

- **Herramienta:** `tools/importer` (`zip-inventory`, `recover-metadata`), commit `da81e10`.
- **Fecha (UTC):** 2026-12-14
- **Rama / commit:** `feat/orden-001` (sin push).
- **Entorno:** no informado. Tests en Docker `mcr.microsoft.com/dotnet/sdk:10.0`.
- **Comandos ejecutados y resultado real:**
  - `zip-inventory` sobre "Puerto Adela - archivo publico.zip" (lectura en streaming, sin extraer) → 384 archivos + 7 manifiestos; 384/384 SHA-256 recalculados coinciden con el declarado; 0 discrepancias de tamaño; 375 contenidos únicos (8 grupos de duplicado, 17 filas); 62 filas sin título ni año (todas imágenes).
  - `recover-metadata` sobre las 62 → 22 páginas HTML consultadas (22×200, sin adjuntos); títulos recuperados 62 (61 heredados del encabezado de la entrada, 1 del texto del enlace); fecha de la entrada 61; período del documento 0.
  - Corrida acotada `https://puertoadela.gov.py/ley-5189-2014/` → 200, robots.txt respetado, 2 s entre peticiones; 47 documentos; 46 URLs coinciden con el zip; 1 solo en zip (banner png, no clasificado como documento); 27 solo en sitio (páginas/enlaces externos, ningún archivo).
  - `dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests` (Docker) → Passed 185, Failed 0 (antes 175/175). Bug corregido: nombres con ".." dentro del nombre de archivo daban falso "faltante"; con test de regresión.
- **Unitarias:** 185 pasados, 0 fallidos. Sin red.
- **Integración (PostgreSQL real):** no aplica a este módulo.
- **Servicios externos reales:** sí. Corrida acotada contra `puertoadela.gov.py` (ver arriba).
- **Licencias (`trivy fs --scanners license .`):** no ejecutado.
- **Dictamen security-qa-reviewer:** PENDIENTE.
- **Pendientes / no verificado:** User-Agent con contacto PENDIENTE. Nada publicado. Sin push. Las 62 filas se conservan y son publicables (decisión del dueño); año NULL; las de título heredado quedan `needs_review` (ajuste en curso). Corrida completa del sitio no realizada.


---

## F2-CLOSE — Fase 2 Base Técnica + Orden 001 (cierre de ola)

- **Fecha (UTC):** 2026-12-16
- **Rama / commit:** `feat/fase-2-base` → merge `--no-ff` a `develop`
- **Entorno:** macOS host + contenedores Docker (`mcr.microsoft.com/dotnet/sdk:10.0`, `postgres:17-alpine`, `node:24-alpine`, `nginx-unprivileged:1.28`, Playwright Chromium).
- **Comandos ejecutados y resultado real:**
  - `dotnet test TransparenciaPuertoAdela.slnx --nologo` (Docker `sdk:10.0` + `postgres:17` real):
    - `TransparenciaPuertoAdela.UnitTests`: **17/17** (`Passed: 17, Failed: 0, Skipped: 0`)
    - `TransparenciaPuertoAdela.IntegrationTests`: **60/60** (`Passed: 60, Failed: 0, Skipped: 0`)
    - `TransparenciaPuertoAdela.RegressionTests`: **4/4** (`Passed: 4, Failed: 0, Skipped: 0`)
  - `dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests/TransparenciaPuertoAdela.Importer.Tests.csproj` (Docker `sdk:10.0`): **185/185** (`Passed: 185, Failed: 0, Skipped: 0`)
  - `npm run build` (`ng build` en `node:24-alpine` aislado): **0 errores** (`Initial total: 282.51 kB`, `2.436 s`)
  - `npm test -- --watch=false` (Vitest en `node:24-alpine` aislado): **4/4 archivos, 21/21 tests en verde** (`fecha-py.pipe.spec.ts`: 2, `guards.spec.ts`: 6, `auth.service.spec.ts`: 6, `interceptors.spec.ts`: 7)
  - `tests/e2e/run-e2e.sh` (Playwright Chromium contra stack completo `postgres` + `api` + `web` con puertos efímeros aislados `15432`/`15080`/`14200` y `ASPNETCORE_ENVIRONMENT=Development`): **2/2 corridas idempotentes en verde** (Corrida 1: `1 passed`; Corrida 2 sobre mismo volumen: `1 passed (1.9s)`).
- **Unitarias:** `17/17` (.NET) + `185/185` (`Importer.Tests`) + `21/21` (Vitest Angular).
- **Integración (PostgreSQL 17 real):** `60/60` (`IntegrationTests`) + `4/4` (`RegressionTests`).
- **E2E navegador (stack real):** `2/2` corridas idempotentes en Chromium (login, activación MFA TOTP, re-login con MFA, alta de usuario y visualización de auditoría).
- **Licencias (`trivy fs --scanners license .`):** Exit `0` (`UNKNOWN: 0, MEDIUM: 0, HIGH: 0, CRITICAL: 0`). Auditoría `.nuspec` NuGet: `100 %` `MIT`/`Apache-2.0` + `Npgsql` (`PostgreSQL`).
- **Dictamen `security-qa-reviewer` (`F2-SEC`):** **APROBADO** (Orden 001 + Fase 2). Observación informativa: `web/package-lock.json` contiene `45` paquetes `devDependencies` de build de Angular CLI (`MPL-2.0` `lightningcss`, `ISC`, `BSD-*`, `CC-BY-4.0`, `BlueOak-1.0.0`) que **no entran al runtime de Nginx**; pendiente de eventual registro informativo en `AGENTS.md` §4 si el dueño lo requiere.

---

## F3-PAUSA — Fase 3 vertical de nómina (corrida al pausar; NO cerrada)

- **Fecha:** 2026-12-16 (hora de Paraguay).
- **Rama / commit:** `feat/fase-3-nomina`, último commit de código `e691755` (wip). No hay merge.
- **Entorno:** Docker `mcr.microsoft.com/dotnet/sdk:10.0`, `postgres:17` propio en red de Docker, `node:24-alpine`.
- **Comandos ejecutados y resultado real:**
  - `dotnet test TransparenciaPuertoAdela.slnx --nologo` (Docker `sdk:10.0` + `postgres:17`): unitarias **130/130**; regresión **5/5**; integración **113/115**, **2 fallan**.
  - `npm run build` y `npm test -- --watch=false` (Docker `node:24-alpine`): build sin errores; Vitest **73/73**.
- **Unitarias:** `130/130`.
- **Integración (PostgreSQL 17 real):** `113/115`. Fallas en `EndpointsFase3Tests`:
  1. `Modulos_slug_repetido_ciclo_y_token_viejo...`: PUT de módulo con ciclo responde **500** en lugar de **409**.
  2. `Conflictos_409_version_vieja...`: PUT de ficha con `versionEsperada` vieja responde **500** en lugar de **409**.
  - Las 2 pasan cuando se corren aisladas; en la clase o en la suite completa fallan. Resultados no del todo consistentes.
  - Causa **sin confirmar**. Hipótesis: excepción no capturada en el PUT que `UseExceptionHandler` no registra en el log.
- **Regresión:** `5/5`.
- **Angular contra API real:** no probado.
- **Servicios externos reales:** no ejecutado.
- **Licencias (`trivy fs --scanners license .`):** no ejecutado en esta fase.
- **Dictamen `security-qa-reviewer`:** **PENDIENTE**. No es APROBADO.
- **Pendientes / no verificado:**
  - Arreglar las 2 fallas y confirmar la causa con la excepción real.
  - No ejecutado: E2E, `trivy`, accesibilidad, compose completo, nóminas reales del zip, dictamen de seguridad.
  - Siguiente paso exacto: ver `docs/STATE.md`, sección "Cómo retomar".
