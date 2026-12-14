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
