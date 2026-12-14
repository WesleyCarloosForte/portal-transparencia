---
name: erp-analisis-funcional
description: Protocolo de análisis funcional de circuito cerrado para FacturacionPy (complemento de /swarm y AGENTS.md). Obliga a verificar configuración, origen, vínculos, saldos, visibilidad UI, reversión/repetición, contratos JSON 1:1 y regresión PG 17 antes de delegar o aprobar.
---

# Análisis Funcional de Circuito Cerrado (`FacturacionPy`)

Esta skill complementa a `/swarm` y `AGENTS.md` (conservando intactos los roles, ramas `feat/...`, QA PostgreSQL 17 real y flujo Git). Debe leerse **antes de diseñar o delegar cualquier módulo o funcionalidad nueva**.

## 1. Protocolo obligatorio antes de delegar (Checklist de 6 preguntas)

Antes de escribir código o delegar tareas, responder estas 6 preguntas para garantizar un circuito cerrado de punta a punta:

1. **¿Dónde se configura?** (Pantalla de administración/configuración, permisos, límites de plan).
2. **¿Qué operación la origina?** (Flujo principal del usuario, validaciones, defaults).
3. **¿Qué entidades existentes vincula?** (Foreign keys, Finders obligatorios, lookups acotados).
4. **¿Qué saldos o movimientos cambia?** (Efectivo, stock, CxC, CxP, Kardex, arqueo).
5. **¿Dónde debe verse el resultado?** (Tablas, modales de detalle/movimientos, badges, reportes CSV/PDF).
6. **¿Qué ocurre al repetirla o anularla?** (Idempotencia, exclusividad, reversión con contra-asiento, baja lógica).

> **Regla:** Si falta una pieza del circuito, incorporarla al alcance antes de programar. Si una regla comercial no está definida, consultarla al dueño mediante entrevista breve antes de asumirla.

---

## 2. Relevamiento base de los 3 circuitos cerrados

### Circuito 1 — Caja / Punto de Expedición / Sesión / Arqueo
- **Configuración:** ABM de Cajas 1:1 con Punto de Expedición (respetando límite `MaxPuntosExpedicion` del plan activo).
- **Operación:** Login / POS con Finder de Cajas (`Disponible` / `En uso por <usuario>` + Cierre autorizado por Administrador).
- **Movimientos:** Ventas en efectivo/tarjeta/otros + Ingresos y Egresos manuales (validando efectivo disponible en caja).
- **Resultado:** Arqueo exacto (`Inicial + VentasEfectivo + IngresosManuales - EgresosManuales = Esperado`) + Modal de Movimientos de Sesión en POS y Reportes.

### Circuito 2 — Ventas Crédito/Mixtas ↔ Cuentas por Cobrar ↔ Recibos ↔ Reversión
- **Origen:** Factura Electrónica a Crédito (`sumaPagos == 0`) o Pago Mixto (`0 < entregaInicial < TotalOperacion`).
- **Vínculos y Saldos:** CxC automática vinculada a `DocumentoId` + Recibo #1 correlativo (`REC-000001`) si hubo entrega inicial.
- **Pagos y Reversión:** Cobros parciales/totales con recibo imprimible + Reversión con contra-asiento, motivo obligatorio, usuario y recálculo automático de saldo/estado.
- **Visibilidad:** Deuda destacada + Modal "Ver Cuentas" en Clientes.

### Circuito 3 — Compras ↔ Stock Trazable ↔ Kardex ↔ Paquetes/Unidades ↔ Cuentas por Pagar
- **Origen:** Registro de Compra a Proveedor con líneas, lote, vencimiento y CxP opcional vinculada por `CompraId`.
- **Trazabilidad:** Lotes trazables por proveedor/compra/lote/vencimiento (`LoteStockProveedorEntity`) + movimientos en Kardex (`KardexMovimientoEntity`).
- **Consumo y Ajustes:** Descuento FEFO/FIFO automático en ventas + Ajustes manuales (alta/baja) con motivo + Conversión Paquete → Unidad conservando proveedor, lote, vencimiento y costo prorrateado.
- **Visibilidad:** Deuda destacada + Modal "Ver Cuentas" en Proveedores, Kardex sin UUID desde Productos y Reportes, KPIs e Informes (CSV y PDF).

---

## 3. Reglas obligatorias de QA y UX

- **Regresión permanente en PG 17:** Todo bug corregido debe quedar cubierto por un test automatizado permanente en `tests/regression/` o `tests/integration/` contra PostgreSQL 17 real.
- **Verificación integral:** Confirmar efectos reales en BD, contratos JSON 1:1 backend↔frontend (camelCase) y pantallas involucradas antes de emitir `APROBADO`.
- **Estándar UX:** ABMs con barra de filtros + botón Agregar + tabla paginada (10x10 real) + modal crear/editar + modal de confirmación + `UiEntityFinderComponent` (nunca `<select>` para entidades relacionadas), sin UUIDs visibles ni botones encimados.

---

## 4. Arranque y Smoke Test Local Pre-Merge (Obligatorio)

Antes del dictamen `APROBADO` de QA y del merge `--no-ff` a `develop`, el equipo **SIEMPRE** debe:

1. **Detener instancias viejas o duplicadas y levantar el entorno local compilado con los cambios de la rama `feat/...`:**
   - **1** instancia de `FacturacionPy.Api` en `http://127.0.0.1:5080` (`cwd = src/FacturacionPy.Api`, `ASPNETCORE_ENVIRONMENT=Development`).
   - **1** sola instancia de `FacturacionPy.Worker` (`cwd = src/FacturacionPy.Worker`, prohibido dejar múltiples workers viejos).
   - **1** instancia de Frontend Angular en `http://localhost:4200` **siempre con `proxy.conf.json`** (`ng serve --proxy-config proxy.conf.json` / `proxyConfig` en `angular.json`).
2. **Ejecutar smoke test local en vivo y exigir evidencia real:**
   - `http://127.0.0.1:5080/v1/auth/me` → HTTP `401` (API activo en `5080`).
   - `http://localhost:4200/` → HTTP `200` (Frontend compilado y sirviendo).
   - Proxy Angular → Backend verificado: `http://localhost:4200/v1/auth/me` → HTTP `401` y `http://localhost:4200/connect/token` → HTTP `400` (NUNCA `404` ni fallback HTML `200`).
   - Logs de arranque (`/tmp/facturacionpy-api.log`, `/tmp/facturacionpy-worker.log`, `/tmp/facturacionpy-web.log`) revisados sin errores fatales ni fuga de secretos.
3. **Dejar los servicios locales corriendo** y listos para que el dueño pruebe en `http://localhost:4200` antes/al cierre de la actividad.
