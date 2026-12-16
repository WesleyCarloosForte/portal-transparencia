# Plan de conversión del front público

**Estado:** PAUSADO (2026-12-16) por pedido de Dalvi, en la rama `feat/front-publico`. Plan aprobado para ejecución por etapas.

**Avance al corte:**
- Hecho y guardado: E0; E1 base visual (`75798f0`); E2 orden por período, filtros y archivos en la API (`12359bd`, migración `PublicacionesOrdenPeriodo`, 87 pruebas relacionadas más 2 de migración; la regresión falla con el orden viejo y pasa con el nuevo); E3 portada y E5 noticias (`e13df8c`, 36 specs).
- Portal local `http://localhost:4202` corre hasta `e13df8c`, con 136 publicaciones. Respaldo previo: `archivo-local/respaldos/transparencia-puerto-adela_dev-20261216-110130.dump`.
- A medias, sin verificar: E4 Transparencia (escritos `/transparencia`, filtros, lista por año y visores desde la lista). Falta: ficha (migas, parámetro "desde", secciones; sigue "Volver a Nóminas"), specs nuevos, reescribir `listado-publico-page.spec.ts` (va a fallar), correr specs de `agrupar-publicaciones` y `tipo-documento`, build limpio con `npm ci` (`web/node_modules` no trae `pdfjs-dist`; el único intento falló por eso), revisión en pantalla a 1280 y 360 px, y un parámetro en la API para que las noticias no se mezclen con los documentos en `/transparencia`.
- A medias, sin verificar: E6 API de textos institucionales (`ContenidoInstitucional`, siembra, `GET /api/publico/contenidos`, panel con permisos `contenidos.leer` y `contenidos.escribir`). El agente se detuvo a mitad, sin informe. Archivos existentes: `src/TransparenciaPuertoAdela.Contracts/Contenidos/`, `src/TransparenciaPuertoAdela.Domain/Contenidos/`, `src/TransparenciaPuertoAdela.Domain/Casos/` (`CrearContenidoHandler`, `ActualizarContenidoHandler`, `CambiarVisibilidadContenidoHandler`, `ContenidoMapeo`), `src/TransparenciaPuertoAdela.Persistence/Contenidos/ContenidoRepositorio.cs`, `src/TransparenciaPuertoAdela.Persistence/Siembra/SembradorContenidos.cs`, `src/TransparenciaPuertoAdela.Api/Endpoints/AdminContenidosEndpoints.cs`. No se afirma que compile. **Advertencia:** no reconstruir la API local hasta verificar build y que la migración, el modelo y el snapshot coincidan, porque las migraciones se aplican solas al arrancar.
- Sin empezar: páginas `/servicios`, `/autoridades`, `/ciudad` y `/contacto` (hoy dan 404 desde el menú; `/transparencia` también en el portal local), panel de textos, E7 (en espera) y E8 (pruebas completas, revisión de seguridad con sonnet, actualizar `tests/e2e/fase3-nomina.spec.ts` porque el buscador de portada ahora va a `/transparencia`).
- Pendiente de Dalvi: autorizar el escudo (existe la publicación de 2019 "Logo aprobado por la Junta Municipal"); dirección, correo, teléfono y horario (no están en el archivo). Letra: quedó la del sistema por licencias.

**Próximo paso exacto:** 1) sonnet verifica build y migración de E6 y la termina; 2) sonnet termina E4; 3) páginas de E6; 4) E8. Integrar a `develop` solo con permiso de Dalvi. Frase para retomar: "seguí con el front".

**Referencia visual:** prototipo https://puerto-adela-prototipo.zany-newt-3072.chatgpt.site/ (referencia de diseño y estructura; no se copia su código).

---

## 1. Objetivo

Pasar de una lista de enlaces a un sitio municipal completo, con la estructura y el aspecto del prototipo, usando los documentos reales ya cargados.

Se conservan el backend, el panel, el visor de documentos y las URLs existentes: `/nominas`, `/transparencia/:slug`, `/publicaciones/:slugId`.

---

## 2. Qué falta hoy

| Sección | Hoy | Objetivo |
|---|---|---|
| Cabecera | Solo texto y enlace Nóminas | Escudo (si se aprueba), menú Inicio, Servicios, Noticias, Autoridades, Transparencia, Contacto, búsqueda y menú móvil; en todas las páginas, también 404 |
| Portada | Título y lista de enlaces | Foto, buscador general, 4 accesos rápidos y resumen de cada sección |
| Servicios | No existe | `/servicios` con filtros Tributos, Tránsito, Ciudadanía, Obras y 6 guías (Impuesto inmobiliario, Patente comercial, Licencia de conducir, Documentos municipales, Obras y construcciones, Consultas y solicitudes) |
| Noticias | Lista de texto sin fotos (26 publicaciones en el portal local) | `/noticias` con foto, fecha original, filtro por año y tema; 3 recientes en portada |
| Transparencia | 10 secciones como enlaces | `/transparencia` índice con buscador, año, sección y tipo; bloque destacado en portada (Nóminas, Presupuesto, Rendición de cuentas) y enlace al portal nacional https://informacionpublica.paraguay.gov.py/ |
| Listados | Tarjetas sin acciones | Tabla en escritorio, tarjetas en móvil, con Ver y Descargar |
| Ficha | "Volver a Nóminas" fijo | Migas según la sección real y las secciones a las que pertenece |
| Autoridades | No existe | `/autoridades` con Intendencia y Junta; nombres solo si están confirmados |
| La ciudad | No existe | Franja en portada y página `/ciudad` |
| Contacto | No existe | `/contacto` con dirección, correo y mapa; formulario según decisión 3 |
| Pie | Solo en portada | En todas las páginas, con datos institucionales, enlaces y acceso del personal |

---

## 3. Diseño

**Colores base** (tomados del prototipo):

| Uso | Color |
|---|---|
| Verde profundo | #143D2F |
| Verde acción | #1C553E |
| Texto | #243D32 |
| Arena (solo sobre verde) | #E1D6A8 |
| Fondo verde claro | #F0F4E9 |
| Blanco | #FFFFFF |

- Medir contraste AA. El texto gris del prototipo es pequeño y tenue: se sube de tamaño y de contraste.
- **Tipografía:** una fuente con licencia MIT o Apache-2.0 parecida a DM Sans, servida desde el propio portal (la CSP no permite fuentes externas). Si no hay una adecuada, la fuente del sistema. Base 16 px.
- **Iconos:** SVG propios, como los del visor. Sin librería nueva.

**Mantener del prototipo:** foto grande en portada, buscador sobre la foto, accesos rápidos solapados, bloque verde de transparencia y alineación a la izquierda.

**Cambiar:**
- Las secciones se abren en páginas con URL propia, no en ventanas emergentes (así se pueden compartir y encontrar).
- El buscador general busca en todas las publicaciones.
- Ningún texto "prototipo" en la versión final.

**Panel admin:** conserva su diseño; solo hereda los colores.

### Orden y filtros de documentos (pedido de Dalvi, 2026-12-16)

**Problema:** los listados se ordenan por la fecha de carga al portal (`PublicacionRepositorio.cs:218`, `PublicadoEnUtc`), por eso los meses salen mezclados. Además, el filtro obliga a escribir a mano el "Número de período".

**Orden nuevo** (se resuelve en la API para que funcione con la paginación):
- Documentos: año del período y luego mes, del más reciente al más antiguo.
- Trimestrales, semestrales y anuales se ubican por el mes en que cierran.
- Sin período informado: al final, bajo "Sin período informado". No se inventan períodos; un documento sin período queda como está.
- Noticias: por fecha del documento.

**En pantalla:** agrupado por año, con el mes escrito en palabras y siempre igual (por ejemplo "setiembre"). Los títulos originales no cambian.

**Filtros** (parecidos al prototipo):
- Buscador, Año, Mes por nombre, Sección y Tipo de documento.
- Listas desplegables que muestran solo opciones con documentos.
- Se aplican al elegir; contador de resultados; botón "Limpiar filtros".
- Quedan en la dirección web para compartir. En móvil, plegables.
- Se elimina "Número de período" como campo escrito.

**Visores:** los visores actuales de PDF y CSV (y de imagen, video y SVG) no cambian. Se abren desde el listado y desde la ficha.

---

## 4. Contenido y reglas

- **Datos reales solamente.**
- **Trámites:** guías orientativas, sin costos, plazos ni requisitos hasta que el municipio los confirme. No simular trámites en línea. Los requisitos que muestra el prototipo no están confirmados.
- **Autoridades sin confirmar:** "Pendiente de confirmación municipal".
- **Fotos de portada:** sin personas ni identificación de gestión.
- **Fechas de noticias:** la fecha original del documento, no la de carga.
- **Dirección y correo** que muestra el prototipo (Avda. Mariscal López y Calle "A"; municipalidaddepuertoadela@hotmail.com) deben confirmarse contra el archivo municipal antes de publicarse.
- **Textos de servicios, autoridades y contacto:** se guardan en la base y se editan desde el panel, porque AGENTS.md §5 prohíbe datos fijos en la UI.

---

## 5. Etapas

| Etapa | Qué se entrega | Quién | Depende de |
|---|---|---|---|
| E0 | Crear la rama `feat/front-publico` desde `develop`, después de integrar la Fase 3 (los cambios de acceso sin código MFA ya están en el commit a6a388b) | haiku corre las pruebas | - |
| E1 | Base visual: colores, fuente, iconos, cabecera, pie, menú móvil y 404 | sonnet frontend | E0, decisión 2 (el escudo, decisión 1, se suma con autorización) |
| E2 | API: foto de portada en el resumen de publicaciones; orden por año y mes del período para documentos (sin período al final) y por fecha del documento para noticias; años, meses, secciones y tipos con documentos para filtros. Verificar primero si las noticias tienen fecha del documento cargada | sonnet backend | E0 |
| E3 | Portada completa (servicios, autoridades, ciudad y contacto se suman al cerrar E6) | sonnet frontend | E1, E2 |
| E4 | Transparencia: índice, filtros nuevos (buscador, año, mes, sección, tipo), listados agrupados por año con visor de PDF y CSV desde el listado, y ficha | sonnet frontend | E1, E2 |
| E5 | Noticias | sonnet frontend | E1, E2 |
| E6 | Servicios, Autoridades, Ciudad y Contacto, con edición en el panel | sonnet backend y luego sonnet frontend | E1 |
| E7 | Formulario de consultas, solo si se aprueba: guardado, bandeja en el panel, límite anti-abuso y aviso de privacidad | sonnet backend y frontend | E6, decisión 3 |
| E8 | Pruebas, revisión en pantalla y docs | sonnet escribe las pruebas; haiku las corre y registra | Todas |

- E1 y E2 pueden ir en paralelo.
- Cada etapa termina con build y pruebas propias de lo cambiado en verde, captura de pantalla y commit. Se puede pausar entre etapas.
- Las pruebas completas (Vitest, integración y Playwright) se corren una sola vez, en E8.
- Máximo 2 subagentes a la vez. Ningún subagente en Opus.
- Integrar a develop y publicar en internet requieren permiso de Dalvi.

---

## 6. Archivos principales

- `web/src/styles.css`
- `web/src/app/app.routes.ts`
- `web/src/app/shared/ui/cabecera-publica.ts`
- `web/src/app/features/home/home-page.ts`
- `web/src/app/features/publico/listado-publico-page.ts` y `ficha-publica-page.ts`
- `web/public/` (vacía hoy; fuente e imágenes aprobadas)
- `src/TransparenciaPuertoAdela.Api/Endpoints/PublicoEndpoints.cs`
- `src/TransparenciaPuertoAdela.Contracts/Publicaciones/PublicacionPublicaResumenDto.cs`
- Nuevas tablas mediante migración EF Core en `Persistence`

---

## 7. Riesgos

- **E2E:** depende de `#buscar-portada`, del botón "Buscar" y de que la búsqueda de portada lleve a `/nominas`. Ese destino cambia a propósito a `/transparencia`; hay que actualizar `tests/e2e/fase3-nomina.spec.ts`. La página `/nominas` se conserva; solo cambia a dónde lleva el buscador de la portada.
- **Textos a conservar:** "Ver {nombre}", "Descargar {nombre}" y el visor.
- **Presupuesto Angular:** aviso a 500 kB iniciales; cargar las páginas en diferido.
- **Fotos pesadas:** optimizar copias; nunca tocar los originales.

---

## 8. Criterios de aceptación

- Todas las secciones son navegables desde el menú.
- 360 px sin desplazamiento horizontal.
- Teclado y foco visible.
- Contraste AA medido.
- Ningún enlace muerto.
- Ningún dato inventado.
- Vitest, pruebas de integración y Playwright en verde (corrida completa, una sola vez, en E8).
- Meses en orden correcto también entre páginas.
- Filtros sin opciones vacías.
- Visores de PDF y CSV funcionando igual que hoy.
- Comparación visual con el prototipo en escritorio y en móvil.

---

## 9. Decisiones de Dalvi

| N | Decisión | Recomendación | Estado |
|---|---|---|---|
| 1 | Escudo: `docs/BACKLOG.md` F1-03 lo tiene bloqueado hasta aprobación | Usar el del archivo municipal si Dalvi confirma que está autorizado; si no, solo el nombre | Se avanza solo con el nombre hasta que Dalvi confirme autorización |
| 2 | Fuente DM Sans: licencia OFL, libre, pero AGENTS.md §4 solo admite MIT/Apache-2.0 | Usar una fuente con licencia MIT o Apache-2.0 parecida a DM Sans; si no hay, la del sistema. No hace falta excepción | Resuelta |
| 3 | Formulario de consultas: guarda datos personales y alguien debe responder; el plan maestro deja fuera la mesa de entrada | No incluirlo al principio; mostrar dirección y correo | No se incluye por ahora (E7 en espera) |
