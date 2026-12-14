# Guía de Kickoff — Entrevista de Arranque para Agentes

> **Regla para el agente:** Antes de crear proyectos `.csproj`, migraciones, endpoints o componentes Angular en un proyecto nuevo, verificá si `PLAN_MAESTRO.md` o `docs/STATE.md` contienen placeholders `{{...}}`. Si es así, **NO escribas código todavía**: ejecutá esta entrevista con el dueño del proyecto, bloque por bloque, hasta tener todas las definiciones cerradas.

---

## Cómo conducir la entrevista

1. **Presentate brevemente** confirmando que leíste `AGENTS.md` y que vas a recopilar los datos mínimos para inicializar `PLAN_MAESTRO.md`, `AGENTS.md` y `docs/*`.
2. **No hagas todas las preguntas juntas en un muro de texto.** Enviá **un bloque por turno** (o dos si son breves), esperando la respuesta del usuario antes de avanzar al siguiente.
3. **No asumas requisitos de negocio, nombres de roles ni integraciones.** Si algo queda ambiguo, pedí confirmación explícita.
4. **Propone opciones concretas** cuando ayude a decidir rápido (por ejemplo: single-tenant vs multi-tenant, puertos, esquema de autenticación).

---

## Bloques de preguntas obligatorias

### Bloque 1 — Identidad y contexto
1. **Nombre oficial del proyecto** (ej. `InventarioPy`, `TurnosMed`) y descripción en 1-2 frases de qué problema resuelve.
2. **Idioma / locale principal de la UI y formatos** (ej. `es-PY`, `es-AR`, `en-US`) y **zona horaria operativa** (ej. `America/Asuncion` + almacenamiento UTC).
3. **¿Tiene frontend Angular (`web/`) desde el día 1** o inicia solo como API/Worker?
4. **Paleta de colores e identidad visual (si tiene frontend):** ¿Querés definir ahora tu paleta de colores y estilo visual del proyecto, preferís que te sugiera una propuesta según el rubro, o lo dejamos para otro momento?

### Bloque 2 — Dominio y alcance del MVP (v1)
1. **Módulos o capacidades principales del MVP** (lista priorizada de lo que sí o sí entra en la primera versión).
2. **Entidades clave del dominio** y sus reglas/invariantes críticas (ej. numeración correlativa, estados irreversibles, aprobaciones, cálculos fiscales).
3. **Integraciones externas reales** (APIs, pasarelas de pago, SOAP/REST gubernamental, correo, almacenamiento S3) y sus ambientes (`test` / `prod`).
4. **¿Qué queda explícitamente FUERA de alcance en la v1?** (para evitar desviaciones durante el desarrollo).

### Bloque 3 — Seguridad y tenencia
1. **Modelo de tenencia:** ¿Single-tenant o Multi-tenant? Si es multi-tenant, ¿aislamiento por columna `tenant_id`, esquema o base de datos?
2. **Autenticación:** ¿Usuarios humanos (JWT/Cookie/OAuth2/OIDC), clientes M2M (Client Credentials / API Keys), o ambos?
3. **Roles y permisos iniciales:** ¿Qué roles existen en el sistema y qué acciones sensibles requieren auditoría inmutable?

### Bloque 4 — Stack, licencias y estándares
1. **Versiones objetivo:** confirmar `.NET` (ej. `.NET 10`), `PostgreSQL` (ej. `17`) y `Angular` (ej. `19/20 Standalone + Signals`).
2. **CQRS / Mediador (recomendación):** ¿Querés implementar tu propio CQRS nativo (sin dependencias externas) o usar **Paramore.Brighter** (gratuito, licencia MIT)?
2. **Excepciones de licencias y dependencias:** además de `MIT` / `Apache-2.0` (y `Npgsql` / `tslib`), ¿necesitás aprobar alguna otra librería específica?
3. **Política de modelos de IA por rol:** ¿Qué modelo querés asignar para cada función en `AGENTS.md`?
   - *Agente Jefe / Coordinador (planificación y arquitectura):* ej. `Gemini 4 Hydrogen (Low/High)`, `Claude Opus`, `Claude Sonnet`, o el modelo por defecto del chat.
   - *Obreros (implementación Backend/Frontend/BD):* ej. `Gemini 4 Hydrogen (Low)`, `Claude Sonnet`, `Gemini 4 Neon`, etc.
   - *Lectores / QA / Tareas rápidas:* ej. mismo modelo que los obreros, o uno más liviano/económico si lo autorizás.
4. **Skills o normativas obligatorias:** ¿Qué skills del entorno deben aplicarse obligatoriamente en `AGENTS.md`?
   - *Frontend:* `angular-modern-craft-ui` (UI moderna Standalone/Signals), `pos-ui-angular` (si tiene frente de caja / POS o navegación por ventanas/pestañas de caja).
   - *Backend / Datos / Seguridad:* `dotnet-clean-architecture-cqrs`, `postgresql-expert`, `security-auditor`, `integration-testing`, `multi-tenant-architecture` (si es multi-tenant).
   - *Análisis funcional y fechas:* `erp-analisis-funcional` (protocolo de análisis funcional de circuito cerrado y contratos JSON 1:1), `fechas-paraguay-py` (si opera en zona horaria Paraguay `America/Asuncion`).
   - *Normativa local (si aplica):* `sifen-py-v150` y `sifen-antierrores-regresion` (Facturación Electrónica Paraguay).

### Bloque 5 — Repositorio y entorno local
1. **URL del repositorio remoto (`origin`)** y confirmación del flujo `main` + `develop` + `feat/*`.
2. **Puertos locales preferidos** para PostgreSQL (`docker-compose.yml`), API y Frontend Angular (para no chocar con otros proyectos en la misma máquina).
3. **CI/CD o despliegue objetivo:** ¿GitHub Actions, Docker, servidor propio?

---

## Entregables al finalizar la entrevista

Una vez que el usuario responda los 5 bloques, el agente debe:

1. **Actualizar `AGENTS.md`**:
   - Reemplazar `{{LOCALE}}` y demás placeholders pendientes.
   - Completar la sección de política de modelos (si aplica), excepciones de licencias y skills obligatorias.
2. **Redactar `PLAN_MAESTRO.md`**:
   - Completar `§0` a `§5` con el alcance real, entidades, seguridad y un **Plan de Olas** concreto (empezando por **Ola 0: Infraestructura y Esqueleto Verificable**).
3. **Inicializar los registros vivos**:
   - `docs/STATE.md`: estado inicial (`Ola 0 pendiente`), decisiones acordadas y **siguiente paso exacto**.
   - `docs/ARCHITECTURE_MAP.md`: proyectos `.csproj`, capas y rutas confirmadas.
   - `docs/CHANGELOG.md`: entrada inicial del proyecto con los acuerdos del Kickoff.
4. **Ajustar `docker-compose.yml`** con el puerto PostgreSQL elegido.
5. **Pedir aprobación explícita al dueño** mostrando un resumen breve del `PLAN_MAESTRO.md` antes de ejecutar el primer comando de la **Ola 0**.
