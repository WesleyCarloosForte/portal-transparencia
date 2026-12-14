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
