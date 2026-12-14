# Enterprise .NET + Angular + PostgreSQL Project Template

Plantilla operativa para iniciar proyectos empresariales con **Clean Architecture**, **PostgreSQL real**, **Angular moderno**, control estricto de **licencias Open Source (`MIT` / `Apache-2.0`)** y una metodología de trabajo asistida por agentes de IA con **roles y ámbitos exclusivos**.

---

## 1. Filosofía y forma de trabajo

Este template está diseñado para evitar el caos típico al trabajar con agentes de IA en proyectos grandes:

1. **Separación estricta de roles (`AGENTS.md`)**:
   - **Agente Jefe (Coordinador):** diseña interfaces, define el orden de las olas y delega tareas usando la plantilla de 7 puntos. No edita código ni ejecuta despliegues.
   - **BD/Docs:** dueño exclusivo de migraciones EF Core, `Persistence/`, `AGENTS.md`, `PLAN_MAESTRO.md` y `docs/*.md`.
   - **Seguridad/Core:** identidad (OAuth/M2M), RBAC, auditoría inmutable y contratos comunes (`PagedResult<T>`).
   - **Dominio Backend:** lógica de negocio, casos de uso, endpoints HTTP, workers y puertos de persistencia.
   - **Frontend UX/UI:** aplicación Angular (Standalone, Signals, `OnPush`) consumiendo la API/BFF.
   - **QA:** pruebas unitarias, integración con **PostgreSQL real** (sin mocks), E2E, regresión permanente por cada bugfix y auditoría de licencias con `trivy`.
2. **Planificación antes de programar (`PLAN_MAESTRO.md` + `docs/KICKOFF_GUIDE.md`)**:
   - Ningún agente escribe código si el proyecto sigue sin inicializar (`{{...}}`). Primero se ejecuta la entrevista de arranque (`docs/KICKOFF_GUIDE.md`) para acordar alcance, dominio, seguridad y olas de entrega.
3. **Memoria viva y trazabilidad (`docs/STATE.md`, `docs/ARCHITECTURE_MAP.md`, `docs/CHANGELOG.md`)**:
   - Cada sesión comienza leyendo `docs/STATE.md` y `docs/ARCHITECTURE_MAP.md` en lugar de explorar todo el repositorio.
   - Cada cierre de ola o merge registra lo hecho y el **siguiente paso exacto**.
4. **Calidad e ingeniería sin atajos**:
   - **Un tipo por archivo** (`.cs` / `.ts`).
   - **Datos reales:** PostgreSQL real en pruebas de integración; prohibidos repositorios en memoria o datos fijos en UI.
   - **Regresión permanente por bugfix:** todo bug corregido incorpora un test permanente en `tests/regression/` que falla antes del fix y pasa después.
   - **Licencias auditadas:** solo `MIT` o `Apache-2.0` (más excepciones explícitas aprobadas por el dueño), verificadas con `trivy fs --scanners license .`.
   - **Migraciones seguras:** exclusivamente EF Core Migrations aplicadas al arrancar con `pg_advisory_lock`.

---

## 2. Estructura del repositorio

```text
.
├── AGENTS.md                         # Reglas de gobierno, roles, ingeniería y flujo Git
├── PLAN_MAESTRO.md                   # Especificación del proyecto y plan por olas
├── Directory.Build.props             # Propiedades globales de compilación .NET
├── docker-compose.yml                # PostgreSQL local para desarrollo e integración
├── .gitignore                        # Exclusiones estándar (.NET, Angular, macOS, secretos)
├── docs/
│   ├── KICKOFF_GUIDE.md              # Entrevista obligatoria antes de iniciar el proyecto
│   ├── STATE.md                      # Estado vivo de la ola actual y siguiente paso exacto
│   ├── ARCHITECTURE_MAP.md           # Mapa de módulos, rutas y contratos
│   └── CHANGELOG.md                  # Registro histórico de cambios y decisiones (ADR)
├── src/
│   ├── {{PROJECT_NAME}}.Api/         # Host HTTP, endpoints y configuración web
│   ├── {{PROJECT_NAME}}.Contracts/   # DTOs y contratos compartidos
│   ├── {{PROJECT_NAME}}.Domain/      # Dominio puro, casos de uso y puertos
│   ├── {{PROJECT_NAME}}.Persistence/ # EF Core, DbContext, migraciones y adaptadores
│   ├── {{PROJECT_NAME}}.Security/    # Autenticación, RBAC y auditoría inmutable
│   └── {{PROJECT_NAME}}.Worker/      # Procesos en segundo plano y colas
├── tests/
│   ├── unit/                         # Pruebas unitarias rápidas
│   ├── integration/                  # Pruebas contra PostgreSQL real
│   ├── regression/                   # Test permanente obligatorio por cada bugfix
│   └── e2e/                          # Pruebas end-to-end
├── tools/
│   └── init-project.sh               # Script de renombrado e inicialización de placeholders
└── web/                              # Frontend Angular (core/http, shared, features)
```

---

## 3. Cómo iniciar un proyecto nuevo (Paso a paso)

### Paso 1: Crear el repositorio desde este template
En GitHub, hacé clic en **"Use this template" → "Create a new repository"**, dale un nombre al nuevo proyecto y clonalo en tu máquina.

### Paso 2: Inicializar la rama integradora y renombrar placeholders
Dentro de la carpeta clonada, ejecutá el script de inicialización pasando el nombre en `PascalCase` (sin espacios):

```bash
./tools/init-project.sh MiNuevoProyecto
```

Esto reemplazará `{{PROJECT_NAME}}`, `{{PROJECT_SLUG}}` y `{{WORKSPACE_PATH}}` en los archivos y renombrará las carpetas dentro de `src/`.

Luego asegurate de tener la rama integradora `develop` creada desde `main`:

```bash
git checkout -b develop
git push -u origin main develop
```

### Paso 3: Ejecutar el Kickoff con el agente (ANTES de programar)
Abrí tu sesión con el agente en la raíz del proyecto y pedile:

> *"Lee `AGENTS.md` y ejecutá `docs/KICKOFF_GUIDE.md` para definir el nuevo proyecto."*

El agente te hará las preguntas necesarias por bloques (dominio, MVP, tenencia, autenticación, puertos, licencias, skills) y generará la versión inicial personalizada de:
- `AGENTS.md`
- `PLAN_MAESTRO.md`
- `docs/STATE.md`
- `docs/ARCHITECTURE_MAP.md`
- `docs/CHANGELOG.md`

### Paso 4: Validar la Ola 0 (Infraestructura base)
Antes de desarrollar la primera funcionalidad de negocio:
1. Levantá PostgreSQL: `docker compose up -d`.
2. Creá la solución `.sln`, los `.csproj` base y el esqueleto Angular según `PLAN_MAESTRO.md`.
3. Verificá que todo pasa en verde:
   - `dotnet build`
   - `dotnet test`
   - `ng build` (cuando aplique)
   - `trivy fs --scanners license .`
4. Commiteá y hacé `git push` a `develop`.

---

## 4. Flujo Git diario

- `main`: estable / releases.
- `develop`: rama integradora principal.
- `feat/<nombre>`: rama de trabajo creada desde `develop` para cada lote u ola.
- **Regla de cierre de rama:**
  1. 100 % verde en `dotnet test` / suites aplicables.
  2. Escaneo `trivy fs --scanners license .` sin licencias prohibidas.
  3. Dictamen `APROBADO` de QA.
  4. Actualización de `docs/STATE.md` y `docs/CHANGELOG.md` con el siguiente paso exacto.
  5. Merge `--no-ff` a `develop` y `git push origin develop`.
