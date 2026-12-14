---
name: fechas-paraguay-py
description: Reglas obligatorias de manejo de fechas, zonas horarias y visualización para Paraguay (America/Asuncion, UTC-3/UTC-4) en Frontend (Angular) y Backend (.NET / PostgreSQL).
---

# Manejo de Fechas y Zonas Horarias · Paraguay (`America/Asuncion`)

Esta skill es de lectura y cumplimiento obligatorio para todos los agentes (`Frontend UX/UI`, `Dominio Backend`, `BD/Docs`, `QA`) al trabajar con fechas en `FacturacionPy`.

## 1. Reglas de Prohibición (Errores Críticos)

- **Prohibido** concatenar `T00:00:00Z` a fechas provenientes de `<input type="date">` (`YYYY-MM-DD`), porque en Paraguay (`UTC-3` / `UTC-4`) retroceden al día anterior a las `21:00` (o `20:00`) hora local.
- **Prohibido** usar `new Date().toISOString().slice(0, 10)` para calcular "hoy" en UI, porque desde las `21:00` hora de Paraguay ya devuelve el día siguiente en UTC.

## 2. Obligatorio en Frontend (Angular)

- Usar `FechaParaguayUtil` (`web/src/app/shared/utils/FechaParaguayUtil.ts`):
  - `FechaParaguayUtil.hoyLocalYmd()` para inicializar inputs `<input type="date">` con la fecha local actual (`YYYY-MM-DD`).
  - `FechaParaguayUtil.fechaCalendarioAUtcIso(ymd, usarHoraActualSiHoy)` para convertir fechas de calendario a ISO-8601 UTC:
    - Si `usarHoraActualSiHoy` es `true` y `ymd` coincide con `hoyLocalYmd()`, envía el instante actual (`new Date().toISOString()`).
    - En caso contrario, usa el mediodía local (`new Date(y, m - 1, d, 12, 0, 0).toISOString()`), evitando cualquier corrimiento de día al convertir a UTC.

## 3. Obligatorio en Visualización (`es-PY`)

- **Fechas calendario puras** (vencimientos, fechas de emisión/compra sin hora relevante): formatear como `dd/MM/yyyy` en zona horaria local / `es-PY`.
- **Timestamps reales** (ej. `fechaCompraUtc`, `fechaCreacionUtc`, movimientos de caja): formatear con fecha y hora local `es-PY` (`dd/MM/yyyy HH:mm`).

## 4. Obligatorio en Backend (.NET / PostgreSQL)

- Almacenar siempre instantes en UTC (`DateTimeOffset`).
- Nunca asumir que `00:00:00Z` representa el inicio de un día calendario en Paraguay.
- Al filtrar rangos por fecha local de Paraguay, convertir los límites (`inicioDia` y `finDia`) usando la zona horaria `America/Asuncion` antes de consultar en PostgreSQL.
