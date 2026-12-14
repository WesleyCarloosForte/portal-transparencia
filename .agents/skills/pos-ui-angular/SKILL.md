---
name: pos-ui-angular
description: Skill auxiliar para diseñar e implementar pantallas de Punto de Venta (POS / Frente de Caja) en Angular con la claridad y fluidez visual de Shopify POS, 100% alineada a angular-modern-craft-ui y AGENTS.md (Signals, OnPush, cero mocks, es-PY, Cross-OS).
---

# Skill Auxiliar: POS UI — Angular (Estilo Shopify POS para FacturacionPy)

> **Relación con la skill principal:** Esta skill **complementa** a `angular-modern-craft-ui` para pantallas de venta rápida / frente de caja (POS). Todas las reglas de `angular-modern-craft-ui` y `AGENTS.md` (Signals, `OnPush`, `@if`/`@for`, `ApiClientService`, `1 tipo por archivo`, cero mocks, `America/Asuncion`, CSS Cross-OS, anti-doble clic) siguen siendo **obligatorias**.

## 1. Objetivo
Construir una experiencia de **frente de caja real** (PC, tablet y móvil) con la misma lógica de venta y un **único estado**, pero con distribución **ergonómica específica por dispositivo**. Inspiración visual: claridad, jerarquía de precios y fluidez operativa de Shopify POS, sin copiar marca, assets ni código propietario.

## 2. Antes de codificar
1. Inspeccionar rutas, componentes `Ui*` existentes (`UiButton`, `UiModal`, `UiConfirmModal`, `UiFinderModal`, `UiActionMenuComponent`), tokens CSS y servicios (`ApiClientService`) para **reutilizar sin duplicar**.
2. Entender el flujo real de caja: productos, listas de precios, stock, IVA/impuestos Paraguay (`5%`, `10%`, `Exenta`), descuentos autorizados, cliente opcional/nominado, medios de pago, emisión SIFEN/comprobante.
3. **Cero mocks / Cero modo DEMO**: toda consulta, cálculo persistido y cobro/emisión consume el backend real vía `ApiClientService`. Si falta un endpoint, reportar la dependencia al Agente Jefe; **jamás** simular cobros ni emitir comprobantes ficticios.
4. Presentar un esquema compacto previo con la distribución para desktop/tablet/móvil, componentes y estados críticos antes de implementar pantallas nuevas.

## 3. Lenguaje visual (Shopify POS + Estándar Minimalista)
- **Superficies limpias y jerarquía fuerte**: fondo neutro, tarjetas blancas con bordes finos (`1px`), tipografía nítida del proyecto y escala de espaciado consistente (`4/8/12/16/24/32`).
- **Prioridad operativa**: datos y acciones por encima de decoración. Sin gradientes estridentes, sombras pesadas ni exceso de modales.
- **Tarjeta de producto**: imagen nítida si existe (con fallback elegante sin foto), nombre, variante/código, precio en `Gs.` (`es-PY`) y estado de stock legible (no solo por color).
- **Resumen de carrito**: subtotal, descuento, desglose de IVA (`5%`, `10%`, `Exenta`), **Total prominentemente legible** y CTA primario **"Cobrar"** siempre accesible.

## 4. Layout obligatorio por dispositivo
### Desktop (`>= 1024 px`)
- **Barra superior compacta**: sucursal/caja, turno/venta activa, usuario, estado de conexión; acciones rápidas (suspender/recuperar venta).
- **Panel principal amplio**: buscador siempre visible (compatible con teclado y lector de barras USB), filtro rápido de categorías y cuadrícula/lista de productos.
- **Panel lateral persistente de carrito (`340–440 px`)**: scroll independiente de ítems y resumen de cobro **fijo en el borde inferior** con CTA **Cobrar** siempre visible. Cero desbordamiento horizontal.

### Tablet (`600–1023 px`)
- Área de productos prioritaria y carrito en split-view (si el ancho útil lo permite) o panel lateral desplegable.
- Acceso permanente al conteo de ítems y total; soporte táctil (`>= 44×44 px`) y teclado físico.

### Móvil (`320–599 px`)
- **Nunca** comprimir el escritorio a dos columnas: usar **una sola columna** de productos con búsqueda y filtros compactos.
- **Barra inferior fija de carrito** con conteo de ítems, total y botón para abrir el carrito; respetar `env(safe-area-inset-bottom)` y `100dvh`.
- El carrito se abre como **vista completa o Bottom Sheet** accesible.
- **Checkout por pasos claros** (`UiStepper`): revisar ítems → cliente/datos fiscales → forma de pago → confirmar (`UiConfirmModal` + `UiButton` con `loading`).
- **Cero acciones críticas ocultas** detrás de `hover`, menús escondidos o scroll lejano.

## 5. Arquitectura y Componentización Angular
- **1 tipo por archivo (`.ts`)**, `Standalone`, `ChangeDetectionStrategy.OnPush`, Signals (`signal`, `computed`, `effect`), `@if` / `@for` con `track`.
- **Un único estado de venta/carrito** (Signal Store / servicio de estado del módulo POS) compartido entre desktop, tablet y móvil. **Prohibido** duplicar lógica de precios, IVA o descuentos entre layouts, o calcular totales desde texto formateado del DOM.
- Componentes orientativos (adaptar a nombres del repo):
  - `PosShellComponent` (estructura, responsividad con `BreakpointObserver` + `toSignal`).
  - `PosProductSearchComponent`, `PosCategoryFilterComponent`, `PosProductGridComponent`, `PosProductCardComponent`.
  - `PosCartPanelComponent`, `PosCartLineComponent`, `PosCartSummaryComponent`.
  - `PosCheckoutComponent`, `PosPaymentMethodSelectorComponent`, `PosSaleConfirmationComponent`.
- Selección de cliente o entidades relacionadas: usar `UiFinderModal` paginado en backend (prohibido `<select>` pesado).

## 6. Flujos mínimos funcionales
1. **Búsqueda y escáner USB**: buscar por nombre, SKU y código de barras. Un escáner USB funciona como entrada de texto terminada en `Enter` (agregar directo si hay coincidencia única exacta).
2. **Gestión de carrito**: agregar, acumular cantidades, modificar, quitar, vaciar (con `UiConfirmModal`).
3. **Control de stock**: mostrar disponibilidad real y bloquear cantidades inválidas según política del negocio.
4. **Descuentos e impuestos**: aplicar descuentos solo si el permiso RBAC (`*hasPermission`) y la lógica de negocio lo permiten; recalcular subtotales, IVA y total en un único `computed()`.
5. **Cobro y emisión**: elegir medio(s) de pago, revisar, confirmar con `UiConfirmModal` y bloquear envíos duplicados con `UiButton` (`loading` + anti-doble clic).
6. **Estados obligatorios de UI**: `vacío`, `buscando`, `sin resultados`, `cargando` (skeleton), `error`, `desconectado`, `venta suspendida`, `procesando`, `éxito` y `error recuperable` (mensajes amigables en `es-PY`, sin códigos HTTP).

## 7. Accesibilidad, teclado y calidad
- **Targets táctiles**: mínimo `44 × 44 CSS px`; foco visible y navegación completa por teclado.
- **Diálogos accesibles**: etiqueta ARIA, cierre con `Esc` y **restauración de foco** al elemento que abrió el modal al cerrar.
- **Atajos de teclado opcionales y documentados** (ej. `F2` enfocar buscador, `F4` iniciar cobro, `Esc` cerrar panel/modal) verificando que no interfieran cuando el foco está en un `<input>` ni choquen con atajos del navegador/SO.
- **Estados no solo por color**: acompañar siempre con texto o ícono.
- **Sin dependencia de `hover`** para acciones principales.
- **Matriz de verificación responsive obligatoria**: antes de dar una pantalla POS por terminada, verificar en `320, 375, 390, 600, 768, 1024, 1366 y 1920 px` (retrato y paisaje) que no haya overflow horizontal, recortes de `z-index`, ni pérdida de acceso al CTA **Cobrar**, considerando teclado virtual móvil y `dvh`.
- **Rendimiento**: `track` en `@for`, imágenes diferidas, virtualización (`@angular/cdk/scrolling`) si el catálogo es grande.


## Prevención de solapamiento en CSS Grid/Flex (obligatorio)
- `box-sizing: border-box` global.
- `min-width: 0` obligatorio en hijos de Grid/Flex.
- Prohibido `position: sticky` con `max-height` que tape ítems vecinos.
- `flex-wrap: wrap` en controles/selectores.
- `overflow-wrap: break-word` y `line-height >= 1.4`.

## Estándar Visual y UX SmartCode (Permanente)
- **Tokens `--fp-*` unificados (`styles.scss`)**: inputs `40px`, botones táctiles `40–44px`, `focus-visible`, `.fp-tabular`, `.fp-page-header`, `.fp-empty-state`, `es-PY`, `Gs.`.
- **Jerarquía de 5 etapas en flujos transaccionales**:
  - Split escritorio con resumen siempre visible; en móvil 1 columna con barra inferior `Ver carrito (N)` conservando estado al volver.
  - Búsqueda/alta inline sin perder contexto.
  - Cobro con validación de efectivo/vuelto.
  - Confirmación separando estado operativo vs fiscal SIFEN + idempotencia contra doble clic.
- **Matriz responsive obligatoria**: `360×800`, `768×1024`, `1024×768` y `1366×768` (soporte táctil + teclado/lector de barras).

## Identidad Oficial de Marca · Facturayo (SmartCode)
- **Marca y tagline:** **Facturayo** — *"Vendé. Facturá. Seguí."* · Una solución de **SmartCode**.
- **Paleta oficial:** Grafito `#1B2226`, Cobre `#D37846`, Cobre profundo `#92451F`, Papel `#FBF7F1`, Pizarra `#4E5C63`, Arena `#F2E3D7`, estados `#206448` / `#795310` / `#A43734`.
- **Tipografía:** `Rubik` (OFL).
- **Assets y guía:** `web/public/brand/` y `docs/brand/BRAND_GUIDE.md`.
