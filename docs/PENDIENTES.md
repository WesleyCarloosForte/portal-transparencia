# Pendientes y traspaso

Fecha de este traspaso: 2026-12-18. Lo escribe el agente que cierra la sesión, para que otra herramienta (Antigravity u otra) pueda seguir sin tener la conversación.

## 1. Estado actual

- **develop:** ya tiene el menú de Transparencia desplegable con grupos, el carrusel, los videos directos y las fotos sin repetir (merge `876fc35`). *Nota: en la verificación de este traspaso, la rama actual `feat/rediseno-publico` apunta a `876fc35`; el estado exacto de `develop` no se volvió a comprobar.*
- **Esta rama (`feat/rediseno-publico`):** tiene el rediseño visual de todo el sitio público. El dueño lo **aprobó en celular y en PC el 2026-12-18**. **No cambiar el aspecto.**
- **Referencia visual:** `docs/maquetas/transparencia-2026.html` (capturas en `docs/maquetas/capturas/`).
- **Cambios sin commit:** hay 35 archivos modificados o borrados y 4 rutas nuevas sin seguir (`docs/maquetas/`, `docs/relevamientos/`, y dos archivos de `web/src/app/shared/util/`). Ver `git status -s`.

### Resultados de pruebas (solo lo que está en los logs)

Logs en `/private/tmp/claude-501/s/021000002555/scratchpad/`:

| Log | Resultado |
|---|---|
| `e2e1.log` | 10 pasadas, 2 fallidas, 24 no corrieron. Fallaron `fase3-visor.spec.ts:75` y `front-publico.spec.ts:259` |
| `e2e2.log` | 35 pasadas, 1 fallida. Falló `fase3-visor.spec.ts:295` (360 px, pantalla táctil, botones de 40x40 px) |
| `e2e3.log` | **36 pasadas, 0 fallidas** (la última corrida) |

**Vitest y suite completa confirmados (2026-12-19, `feat/rediseno-publico` `3027439`):**
- Vitest (sin caché): `48/48` archivos, `297/297` tests pasados (`cabecera-publica.spec.ts` `11/11`).
- `.NET` (`TEST_POSTGRES` real): `401/401` (`191` unitarias, `194` integración, `16` regresión).
- Playwright E2E: `37/37` pasados (`--down` ejecutado).
- Licencias (`trivy fs --scanners license --quiet .`): `0` hallazgos prohibidos.
- Dictamen `security-qa-reviewer`: **APROBADO** para merge `--no-ff` a `develop` (pendiente de orden expresa).

## 2. Paso 1: cerrar el rediseño

Comandos exactos, en este orden:

```
docker build --target test -t portal-web-test web/
tests/e2e/run-e2e.sh
tests/e2e/run-e2e.sh --down
docker compose up -d --build web
```

Con todo en verde:

1. Actualizar `docs/CHANGELOG.md`, `docs/STATE.md` y `docs/RESULTADOS_QA.md` con los resultados reales.
2. Merge `--no-ff` a `develop`.
3. `git push origin develop`.

**No hacer nada de esto sin pruebas en verde.** Si algo falla, primero corregir y agregar regresión.

## 3. Paso 2: letras de las leyes (sin aprobar aún)

Datos en `docs/relevamientos/letras-leyes-2026-12-18.csv` (separador `;`).

Conteos que dio el traspaso del dueño y **recuento sobre el CSV**. Los dos no coinciden; verificar antes de usar cifras:

- Ley 5189: traspaso dice 36 de 52 publicaciones con letra (C, D, E, G, H, I). En el CSV hay 39 publicaciones distintas, 37 con letra. `docs/STATE.md` dice 37 de 52.
- Ley 5282: traspaso dice 54 de 64 (C, E, I, J, Q). En el CSV hay 54 publicaciones distintas, todas con letra. Letras presentes: C, E, I, J, Q.
- Hay 2 filas de la 5189 sin letra (secciones "Art. 7", resumen anual de ingresos).

**Diseño propuesto (pendiente de aprobación del dueño):**

- Mostrar solo las secciones que tienen documentos, con nombre claro y la letra en chico.
- Las secciones vacías van al final, en una línea plegada: "Secciones sin documentos publicados".
- Los documentos de "Otros documentos" no llevan letra.
- Una publicación con dos letras aparece en ambas. Hay 2 casos en la 5189 y 11 en la 5282.
- Hay 2 archivos ambiguos: `6-DETALLE-DE-GRUPO-800.pdf` (agosto y septiembre 2025). Resolver con el dueño.

**Regla:** nunca deducir la letra por el nombre del archivo. Asignar la letra por el flujo normal de la aplicación o por una migración EF Core. **Nunca con `psql`.**

## 4. Paso 3: detalles

- **Importador de miniaturas de WordPress:** que `tools/importer` omita las miniaturas. El traspaso citó `ZipInventoryRunner.cs:31`, pero en esa línea no hay lógica de miniaturas (es `var declaredEmpty = new List<string>();`). Ubicar el punto correcto en `tools/importer/src/TransparenciaPuertoAdela.Importer/ZipInventoryRunner.cs` antes de cambiar nada.
- **Ícono de carga en el Buzón de Quejas:** quitar `submit-spin.svg`. **No lo encontré en `web/src`**; solo aparece en `docs/RESULTADOS_QA.md` y `docs/STATE.md`. Confirmar dónde está antes de tocar.
- **Escudo repetido en Identidad Visual:** el dueño debe elegir entre `Logo-Puerto-Adela.jpeg`, `cropped-Logo-Puerto-Adela.jpeg` y `LOGO-MUNICIPALIDAD-PUERTO-ADELA-2019.jpeg`. Están en `Puerto Adela - archivo publico/archivos/`.
- **Pruebas en iPhone real:** deslizar fotos con el dedo y reproducir un video real. Esto no se ha probado.

## 5. Paso 4: antes de producción

La sección completa está en `docs/STATE.md`, "REQUISITOS ANTES DE PRODUCCIÓN". Resumen:

1. **Servidor y carga:** prueba de carga de memoria, CPU, conexiones y descargas. Revisar la caché de `/publico/modulos` y de los filtros.
2. **Límite de consultas por visitante:** no bloquear a varias personas detrás de una misma conexión (se vio 429). Debe funcionar detrás del proxy.
3. **MFA obligatorio para administradores:** hoy está apagado solo en local.
4. **"Procedencia":** quitarla de la API pública, o avisar al editor de que es dato público.
5. **Infraestructura:** definir hosting, CDN, HTTPS y copias de seguridad. Requiere autorización expresa del dueño.

## 6. Reglas del dueño

- No publicar en internet, no tocar DNS, hosting ni borrar datos sin su permiso expreso.
- Mensajes cortos. Gastar poco (tokens y ejecuciones).
- Leer `AGENTS.md` y `CLAUDE.md` antes de tocar código.
- Flujo Git: trabajar en `feat/*`, merge `--no-ff` a `develop` solo con pruebas en verde y dictamen de QA.
- Todo se ejecuta dentro de Docker.

## Cierre OLA2 / OLA3 (2026-12-19)

- **Resuelto (`45ba083`):** filtro de miniaturas WP (`-\d+x\d+(?=\.[^./]+$)`) y activos de plugins (`/wp-content/plugins/`) en `tools/importer`.
- **Resuelto (`OLA3-ARCHIVAR-BUZON`):** baja lógica (`archived` vía API oficial) de la publicación `e26708ac-44f7-4b2d-83cd-4e74c8e67c20` ("Buzón de Quejas y Sugerencias", único adjunto `submit-spin.svg`) por decisión del dueño ("no habrá Buzón en el portal v1").
- **Nota real verificada:** el listado público activo (`GET /api/publico/publicaciones?busqueda=Buzon`) ya NO incluye `e26708ac-44f7-4b2d-83cd-4e74c8e67c20`; el detalle público por ID (`/api/publico/publicaciones/{id}?v=2`) sigue devolviendo HTTP `200` al quedar `archived` (estado histórico/terminal).
- **Decisión Letras de Leyes 5189/5282:** las publicaciones con 2 letras (`G+H`, `C+J`, `C+Q`) se mantienen en **ambas** secciones.

## Cierre OLA4 (2026-12-19)

- **Resuelto (`feat/letras-leyes`):** letras oficiales de Ley 5189/2014 (A–I) y Ley 5282/2014 (A–Q) con migración EF Core `20261219184407_AgregarModulosLetras` y agrupación accesible en `listado-publico-page.ts` (publicaciones con 2 letras en ambas secciones).
- **Resuelto (`OLA4-IDENTIDAD-VISUAL`):** logos oficiales vigentes (`escudo-puerto-adela.png` y `logo-administracion-2026-2031.png`) integrados en `cabecera-publica.ts`, `pie-publico.ts` y en la publicación `6b2e9976-7a40-479a-b6d0-0c4cebea4897` (`version: 3`).
- **Pendiente de orden expresa:** commit, merge `--no-ff` a `develop` y `git push origin develop`.

## Cierre OLA5 (2026-12-19)

- **Resuelto (`feat/inicio-y-redes-sociales`):** bloque redundante `<nav class="accesos-zona">` eliminado de `home-page.ts`; módulo de Redes Sociales sin API de Meta (botones directos + embeds `<iframe>` sanitizados, CSP `frame-src`, reutiliza `ContenidoInstitucional` grupo `redes` y `Permisos.ContenidosRead`/`ContenidosWrite`).
- **Pendiente de orden expresa:** commits atómicos, merge `--no-ff` a `develop` y `git push origin develop`.
