---
name: angular-modern-craft-ui
description: Guía de arquitectura frontend en Angular moderno (v17/v18+) con componentes Standalone, Signals, OnPush y diseño UI minimalista artesanal, evitando plantillas genéricas de IA.
---

# Skill: Angular Moderno & Diseño UI Minimalista de Alta Calidad

## 1. Arquitectura Angular Moderna
- **Standalone Components & Directives**: Sin `NgModules` innecesarios.
- **Angular Signals & Reactividad Fina**:
  - Estado local y global manejado con `signal()`, `computed()`, y `effect()`.
  - Estrategia de detección de cambios estricta: `changeDetection: ChangeDetectionStrategy.OnPush` en todos los componentes.
  - Consumo reactivo de APIs con `toSignal()` o `rxResource()`.
- **Nuevas directivas de control de flujo**: Uso exclusivo de `@if`, `@for`, `@switch` (reemplazando `*ngIf`, `*ngFor`).
- **Control de Permisos Dinámicos (RBAC) en Frontend**:
  - Directiva estructural `*hasPermission="'orders.create'"` para renderizado condicional de acciones UI.
  - Functional Route Guards (`canActivate: [permissionGuard('orders.view')]`).

## 2. Principios de Diseño: Minimalista, Moderno y No Genérico
- **Identidad Visual Limpia**:
  - Evitar los clichés de diseño de IA (gradientes morado-neón saturados, tarjetas con sombras exageradas `box-shadow: 0 20px 25px rgba(0,0,0,0.5)`, bordes redondeados desmedidos `rounded-3xl` en todo).
  - Adoptar estética tipo Linear, Vercel, Stripe o GitHub: tipografía nítida con jerarquía sutil (`Inter`, `Geist` o sans-serif neutral), paleta de colores contenida (grises neutros, bordes finos de 1px como `border-zinc-200 / border-zinc-800`), acentos de color deliberados.
- **Micro-interacciones y Estados de Carga**:
  - Skeletons estructurados acordes a la carga real en lugar de spinners genéricos en pantalla completa.
  - Manejo elegante de estados vacíos (empty states) con llamados a la acción claros.
- **Rendimiento Frontend**:
  - Lazy loading de rutas y componentes diferidos con `@defer (on viewport)`.
  - Virtual scrolling para tablas o listas de gran volumen (`@angular/cdk/scrolling`).


- **Consumo Reactivo de APIs Paginadas**:
  - **Prohibido paginar en memoria en el cliente**: El frontend jamás descarga colecciones masivas para segmentarlas en pantalla.
  - El estado de la UI (número de página, tamaño de página, término de búsqueda, filtros de ordenamiento) se modela mediante Signals (`page = signal(1)`, `search = signal('')`).
  - Cada cambio de página o filtro dispara reactivamente la petición paginada al backend (vía `rxResource` o efecto desacoplado), recibiendo únicamente el chunk correspondiente (`PagedResult<T>`).
- **Componente Propio Modal Finder (`AppEntityFinderModalComponent`) - Reemplazo Total de Combobox**:
  - **Prohibido usar combobox/dropdowns pesados o selectores tipo `<select>` para entidades foráneas**: En sistemas empresariales con miles de responsables, dependencias o proveedores, un combobox degrada el rendimiento y bloquea la UI.
  - **Patrón Modal / Bottom-Sheet Finder**:
    - Un componente modal propio reutilizable (que en móvil se transforma en Bottom Sheet táctil).
    - Campo de entrada visible en el formulario con: el valor seleccionado actual (ej. `Juan Pérez - D.N.I. 1.234.567`), botón para limpiar selección y botón "Buscar / Cambiar" con ícono que abre el modal.
    - Dentro del modal:
      1. **Búsqueda Explícita (Nunca automática al tipear)**:
         - El usuario escribe el término y ajusta filtros sin disparar peticiones automáticas.
         - La búsqueda **solo se ejecuta al presionar explícitamente el botón "Buscar" (o presionar `Enter` en el input)**.
         - Al presionar "Buscar", el botón pasa a estado **Loading** (spinner/indicador visual, texto "Buscando..."), deshabilitándose inmediatamente para evitar clics repetitivos.
      2. **Filtros contextuales rápidos** (ej. filtrar por dependencia o estado activo).
      3. **Tabla/Lista con paginación 100% en backend**: Muestra columnas claras (Código, Nombre/Descripción, Documento/Cargo, Estado), botones de paginación (`Anterior`, `Siguiente`, total de registros) y estado de carga (`skeleton loader`).
      4. **Selección inmediata**: Al hacer clic/tap en una fila o presionar `Enter`, emite el objeto seleccionado `{ id, label, data }`, cierra el modal y enfoca el siguiente campo del formulario.
      5. **Soporte de accesibilidad por teclado**: Teclas de flecha `Arriba`/`Abajo`, `Enter` para seleccionar, `Esc` para cancelar/cerrar.
      6. **Zero dependencias externas**: Construido 100% de forma artesanal con Angular Signals y Tailwind / CSS puro.
- **Lector y Generador de Códigos QR Nativo**:
  - Renderizado SVG/Canvas de QR liviano sin dependencias pesadas.
  - Visor y escáner de cámara con selector de cámara trasera en móviles/tablets para relevamiento en campo.
- **Visor / Tarjeta de Detalle Patrimonial Adaptativa (`AppAssetCardComponent`)**:
  - En móviles: formato tarjeta táctil compacta tipo credencial con QR miniatura, estado con badge semántico y botón de acción flotante.
  - En desktop: fila expandible o panel lateral (drawer) de alta densidad.
- **Diseño de Formularios y Controles Especializados**:
  - Selectores jerárquicos de dependencias en árbol plegable.
  - Carga y previsualización de imágenes de bienes y documentos adjuntos de actas con compresión en el cliente antes de subir.

## 4. Control Estricto Anti-Doble Clic y Protección Global de Botones
- **Regla Inviolable para Toda la Aplicación**:
  - **Prohibido el spam o clics múltiples en cualquier botón**: Ningún botón interactivo (`Guardar`, `Buscar`, `Aprobar`, `Eliminar`, `Firmar Acta`, `Paginación`) puede presionarse repetidamente mientras haya una operación o petición HTTP en curso.
  - **Mecanismo Reutilizable (`<app-button>` / Directiva `[appPreventDoubleClick]`)**:
    - Al presionar el botón: se deshabilita de inmediato (`disabled = true`), activa su estado visual de carga (`loading = true` con spinner sutil) y bloquea cualquier nuevo clic hasta que finalice la solicitud.
    - Se añade un tiempo de guarda (cooldown anti-rebote de 400ms) para neutralizar dobles clics accidentales del mouse o toques múltiples en pantallas táctiles.
  - **Desbloqueo Seguro y Resiliente**:
    - Ante cualquier finalización (éxito o error HTTP 400/409/500/red), el estado de carga finaliza (`loading = false`) y el botón vuelve a habilitarse de forma limpia para que el usuario pueda corregir datos y reintentar si fue un error.

## 5. Adaptabilidad y Experiencia Nativa Multidispositivo (Adaptive UI con Identidad de Marca Consistente)
- **Consistencia de Identidad de Marca en Cualquier Formato**:
  - Toda la experiencia (sea en smartphone, tablet o monitor ultrawide) debe respirar la misma **identidad visual y de dominio**: sistema de tokens de diseño centralizado (CSS variables / Tailwind tokens), iconografía unificada, tipografía coherente y el mismo tono de diseño minimalista profesional.
  - La marca y propósito del sistema no se diluyen ni cambian de aspecto entre dispositivos; solo muta la ergonomía de uso para que se sienta natural al dispositivo.
- **Cero 'Zoom-out' o Scroll Horizontal de Desktop en Mobile**:
  - Prohibido renderizar tablas densas con 10 columnas obligando al usuario de celular a scrollear horizontalmente o pellizcar la pantalla.
- **Estrategia Adaptativa por Tipo de Dispositivo**:
  - **Móvil (< 640px / 768px)**:
    - Comportamiento de aplicación móvil nativa (Mobile-First real).
    - Navegación principal en **Bottom Bar** fijada al pulgar o Drawer deslizante con gestos touch, no sidebar de escritorio colapsada de forma forzada.
    - Las tablas se transforman dinámicamente en **Cards compactas tipo Feed** o listas con información esencial y vista de detalle en Bottom Sheets (`cdk/dialog` o drawer inferior).
    - Inputs y áreas interactivas con tamaño táctil mínimo de 44x44px (regla Apple/Android HIG).
    - Modales de escritorio se reemplazan por vistas a pantalla completa o Bottom Sheets deslizables.
  - **Tablet (768px - 1024px)**:
    - Layout split-view (Master-Detail pane): lista a la izquierda, detalle a la derecha en orientación horizontal.
    - Menú lateral en modo compacto o rail de iconos (`Navigation Rail`).
  - **Desktop y Pantallas Grandes (>= 1024px, Ultrawide)**:
    - Tablas de datos de alta densidad con paginación, filtros avanzados en panel lateral, fijación de columnas (`sticky headers/columns`).
    - Aprovechamiento del ancho de pantalla sin estirar el texto a líneas ilegibles (uso de max-widths estratégicos como `max-w-7xl` con visualizadores de datos multi-columna).
- **Breakpoint Observer de Angular CDK**:
  - Detección precisa de factores de forma mediante `@angular/cdk/layout` (`BreakpointObserver`) combinado con Angular Signals para alternar estructuras de plantilla o renderizados condicionales limpios (`isMobile = toSignal(...)`).

## 6. Cliente API Centralizado Único y Regla de 1 Archivo por Clase/Interfaz
- **Clase Única Centralizada (`ApiClientService`)**:
  - Prohibido usar `HttpClient` crudo o repetir construcción de encabezados/parámetros en componentes o servicios de módulos.
  - Todo llamado a la API (`get<T>`, `getPaged<T>`, `post<T>`, `put<T>`, `patch<T>`, `delete<T>`, `downloadBlob`) pasa obligatoriamente por `ApiClientService` (respaldado por `authInterceptor`), garantizando que siempre se adjunten el token JWT (`Authorization: Bearer ...`) y el `X-Tenant-Id` en un único punto.
- **1 Clase o 1 Interfaz por Archivo**:
  - Cada componente, servicio, modelo, DTO o interfaz TypeScript debe definirse en su propio archivo individual (`.ts`). Prohibido agrupar múltiples interfaces o clases en un mismo archivo.
- **Cero Mocks / 100% Integración Real**:
  - Prohibido dejar arreglos hardcodeados o fallbacks simulados en servicios o componentes; toda vista consume exclusivamente el backend real.

## 7. Estándar Obligatorio de Componentes, UX y Cross-OS (FacturacionPy)
- En filas de tabla con múltiples acciones, agruparlas bajo un botón ícono `...` que despliegue menú (`UiActionMenuComponent`) posicionado con `position: fixed` usando `getBoundingClientRect()` (abriendo hacia arriba si no hay espacio abajo, `z-index` por encima de tablas/headers y cierre automático en `scroll`, `resize`, clic fuera y `Escape`) para evitar recortes dentro de contenedores con scroll.
- **Estructura y Flujos Guiados (`UiStepper`)**:
  - Todo formulario o vista debe organizarse en secciones claras y ordenadas; nunca campos tirados sin estructura.
  - Flujos largos o multipaso deben usar obligatoriamente `UiStepper`.
- **Modales y Confirmaciones (`UiModal`, `UiConfirmModal`)**:
  - `UiModal` es obligatorio para creación y edición de registros.
  - `UiConfirmModal` es obligatorio para confirmar acciones críticas: **emitir, guardar, editar, eliminar, cancelar, suspender**.
  - Los errores ocurridos al confirmar/guardar/eliminar desde un modal deben mostrarse **dentro del propio modal** (`[error]`), nunca detrás del backdrop; el modal de edición/creación permanece abierto hasta que la operación tenga éxito.
- **Tablas Adaptativas (`UiTable`)**:
  - Componente propio `UiTable`: en **desktop** permite **ocultar/mostrar columnas** y **reordenar posición de columnas**.
  - En **móvil**, la misma vista se renderiza como **tarjetas (cards)**, nunca como tabla horizontal.
- **Barra de Filtros (`UiFilterBar`)**:
  - Ocultable (`hidden`) para aprovechar el espacio de pantalla.
  - La búsqueda se ejecuta **únicamente al presionar `Enter` o el botón lupa** (prohibido filtrar en `text change` / `input`).
- **Botones e Indicadores de Carga (`UiIconButton`, `UiButton`)**:
  - Botones compactos con **ícono + tooltip al hover** (sin textos largos).
  - Estado **`loading` con spinner** que bloquea múltiples clics mientras la operación está en curso.
- **Buscador de Entidades (`UiFinderModal`)**:
  - Buscador paginado en backend para selección de entidades relacionadas (reemplaza cualquier `<select>` o combobox pesado).
- **Navegación, Autenticación y RBAC**:
  - Menú lateral responsivo dividido en **Categorías y Subcategorías + buscador en el menú**.
  - **Pantallas separadas por módulo en el menú lateral**: cada módulo/recurso tiene su propia ruta y pantalla dedicada (`/facturacion/emitir`, `/facturacion/comprobantes`, `/clientes`, `/productos`, `/categorias`, `/configuracion-fiscal`), sin mezclar CRUDs distintos en pestañas encimadas.
  - **Exposición de vínculos relacionales**: toda entidad con FK opcional u obligatoria (ej. `Producto ↔ Categoría`) debe exponer un finder paginado (`UiFinderModal`) para asignar/editar la relación, mostrar el nombre relacionado en lectura y ofrecer filtro rápido por esa relación.
  - Ruta `/login` dedicada y guards RBAC (`AuthGuard`, `PermisoGuard`), con contexto de sesión y permisos cargado automáticamente vía `/v1/auth/me`.
- **Mensajes de error amigables en `es-PY`**:
  - Prohibido mostrar al usuario códigos HTTP (`404`, `500`, `401`), `HttpErrorResponse`, URLs internas o detalles técnicos.
- **Compatibilidad CSS Cross-OS Obligatoria (Safari macOS, iOS/iPhone, Windows y Android)**:
  - Meta viewport con `viewport-fit=cover` y respeto de áreas seguras con `env(safe-area-inset-*)`.
  - Alturas de pantalla completa con `100dvh` (evitando `100vh` roto en móviles).
  - `font-size: 16px` mínimo en inputs móviles para evitar auto-zoom en iOS Safari.
  - Reset y prefijos cross-browser obligatorios: `-webkit-appearance: none; appearance: none;`, `-webkit-backdrop-filter` junto a `backdrop-filter`, `-webkit-overflow-scrolling: touch`, `overscroll-behavior: contain`, `touch-action: manipulation` y stack tipográfico multi-OS.

## Fecha y Hora Paraguay (`America/Asuncion`) — regla obligatoria

- Prohibido `new Date('yyyy-MM-dd')` (se interpreta UTC y muestra el día anterior en `-03:00`); formatear `DateOnly` separando `yyyy`, `MM`, `dd`.
- Timestamps ISO (`emitidoEnUtc`): usar `Intl.DateTimeFormat('es-PY', { timeZone: 'America/Asuncion', ... })`.
- Para fecha y hora de emisión, priorizar `emitidoEnUtc` sobre `fechaEmision`.


## Prevención de solapamiento en CSS Grid/Flex (obligatorio)
- `box-sizing: border-box` global.
- `min-width: 0` obligatorio en hijos de Grid/Flex.
- Prohibido `position: sticky` con `max-height` que tape ítems vecinos.
- `flex-wrap: wrap` en controles/selectores.
- `overflow-wrap: break-word` y `line-height >= 1.4`.

## 8. Estándar Visual y UX SmartCode (Permanente)
- **Tokens `--fp-*` unificados (`styles.scss`)**:
  - Inputs de `40px` de altura, botones táctiles de `40–44px`, `focus-visible` nítido, `.fp-tabular` para cifras alineadas, `.fp-page-header`, `.fp-empty-state`, formato `es-PY` y moneda `Gs.`.
- **Jerarquía de 5 etapas en flujos transaccionales**:
  1. Split escritorio con resumen siempre visible; en móvil 1 columna con barra inferior `Ver carrito (N)` conservando estado al volver.
  2. Búsqueda y alta inline sin perder contexto.
  3. Cobro con validación de efectivo y cálculo de vuelto.
  4. Confirmación separando estado operativo vs estado fiscal SIFEN.
  5. Idempotencia contra doble clic (`idempotencyKey` + `loading`).
- **Matriz responsive obligatoria**: verificar en `360×800`, `768×1024`, `1024×768` y `1366×768` (soporte táctil + teclado/lector de barras).

## 9. Identidad Oficial de Marca · Facturayo (SmartCode)
- **Marca y tagline:** **Facturayo** — *"Vendé. Facturá. Seguí."* · Una solución de **SmartCode**.
- **Paleta oficial:**
  - Grafito: `#1B2226`
  - Cobre: `#D37846`
  - Cobre profundo: `#92451F`
  - Papel: `#FBF7F1`
  - Pizarra: `#4E5C63`
  - Arena: `#F2E3D7`
  - Estados: éxito `#206448`, advertencia `#795310`, error `#A43734`
- **Tipografía:** `Rubik` (OFL).
- **Assets y guía:** `web/public/brand/` y `docs/brand/BRAND_GUIDE.md`.
