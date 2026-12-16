# Estado inicial del repositorio — Orden 001 (fase 0)

- **Fecha de inspección:** 2026-12-14
- **Rama:** `feat/orden-001` (remoto `origin`: `github.com/wesleycarloosforte/portal-transparencia`)
- **Commits previos:** `b8c5f71 Initial commit`, `22b6311 chore: inicializar Portal de transparencia…`, `d5e872c docs: usar docs/STATE.md…`
- **Método:** lectura local del árbol (`find`, `ls -la`, verificación de symlinks). No se accedió al sitio legado.

---

## 1. Árbol real (2 niveles, sin `.git`)

```
.
├── .agents/skills/            # 20 skills de la plantilla (ver §3)
├── .claude/
│   ├── agents/                # 8 subagentes (ver §4)
│   └── skills/                # 9 skills del kit + 14 symlinks a .agents/skills
├── .gitignore                 # excluye bin/, obj/, node_modules/, .env*, *.pem, *.key, secrets.json…
├── AGENTS.md  CLAUDE.md  LICENSE  README.md
├── Directory.Build.props      # net10.0, Nullable, ImplicitUsings, Deterministic
├── PLAN_MAESTRO.md
├── PLAN_MAESTRO_PORTAL_TRANSPARENCIA_PUERTO_ADELA.md
├── docker-compose.yml         # solo servicio postgres:17-alpine (5432) con healthcheck
├── docs/                      # ARCHITECTURE_MAP, CHANGELOG, KICKOFF_GUIDE, ORDEN_001_CLAUDE, README_INSTALACION_KIT, STATE
├── src/                       # 6 carpetas TransparenciaPuertoAdela.{Api,Contracts,Domain,Persistence,Security,Worker} con solo .gitkeep
├── tests/                     # e2e/, integration/, regression/, unit/ con solo .gitkeep
├── tools/init-project.sh      # script de inicialización de la plantilla (ya ejecutado)
└── web/.gitkeep
```

## 2. Qué existe y qué no

| Aspecto | Estado real |
|---|---|
| Solución `.sln` / proyectos `.csproj` | **No existe.** Solo carpetas vacías con `.gitkeep`. |
| Código C# / Angular | **No existe.** `web/` solo tiene `.gitkeep`; no hay `package.json` ni `angular.json`. |
| Base de datos | **No existe** esquema ni migraciones. `docker-compose.yml` define solo PostgreSQL 17 (sin API, Worker ni Angular). |
| Autenticación / RBAC / panel | **No existe.** |
| Pruebas | **No existen** (carpetas vacías). |
| CI | No existe (decisión del kickoff: sin CI por ahora). |
| Herramienta de importación | **No existe.** `tools/` solo tiene `init-project.sh`. |
| Documentación de gobierno | Existe: `AGENTS.md`, `CLAUDE.md`, `PLAN_MAESTRO.md`, plan detallado, `docs/STATE.md`, `docs/ARCHITECTURE_MAP.md`, `docs/CHANGELOG.md`. |

Herramientas en el entorno cloud (2026-12-14): `docker` 29.9.3, `node` v22.23.5, `npm` 10.9.9, `python3` 3.13.18 disponibles; **`dotnet` y `trivy` no instalados** (habrá que usarlos vía contenedores Docker).

## 3. Skills (`.claude/skills/`)

- **Kit del portal (carpetas reales, 9, cada una con `SKILL.md`):** `portal-architect`, `dotnet-api`, `angular-design-system`, `postgresql-modeling`, `public-records-crawler`, `historical-importer`, `security-compliance`, `qa-accessibility`, `deployment-operations`.
- **Plantilla (symlinks → `../../.agents/skills/<nombre>`, 14, todos resuelven a un `SKILL.md`):** `angular-modern-craft-ui`, `architecture-enterprise`, `csharp-pro`, `database-architect`, `devops-release`, `dotnet-architect`, `dotnet-backend`, `dotnet-clean-architecture-cqrs`, `enterprise-changelog-docs`, `fechas-paraguay-py`, `integration-testing`, `legacy-system-analyst`, `postgresql-expert`, `security-auditor`.
- **En `.agents/skills/` sin enlazar (no aplican, según `AGENTS.md` §5):** `sifen-antierrores-regresion`, `sifen-py-v150`, `pos-ui-angular`, `erp-analisis-funcional`, `multi-tenant-architecture`. Además `agent-teams`, que **no figura** en `AGENTS.md` §5 (ni aplica ni excluida).
- **Colisiones de nombre:** ninguna (los 9 nombres del kit no coinciden con los 14 de la plantilla). Hay **solapamiento temático** (p. ej. `postgresql-modeling` / `postgresql-expert` / `database-architect`; `security-compliance` / `security-auditor`; `dotnet-api` / `dotnet-backend`); ante conflicto manda el kit del portal y el plan detallado.

## 4. Subagentes (`.claude/agents/`)

| Subagente | Modelo |
|---|---|
| `architect-reviewer` | opus |
| `security-qa-reviewer` | opus |
| `backend-implementer` | sonnet |
| `frontend-implementer` | sonnet |
| `importer-implementer` | sonnet |
| `qa-implementer` | sonnet |
| `docs-scribe` | haiku |
| `test-runner` | haiku |

Coincide con `AGENTS.md` §1.1. El kit original declaraba 5 subagentes; los 3 adicionales (`qa-implementer`, `docs-scribe`, `test-runner`) se agregaron en el kickoff.

## 5. Riesgos detectados

1. **Symlinks en Windows:** los 14 enlaces de `.claude/skills/` pueden clonarse como archivos de texto si `core.symlinks=false` o sin modo desarrollador; Claude Code no cargaría esas skills. Mitigación: documentar `git config core.symlinks true` o copiar las carpetas.
2. **Plantilla de 6 capas vs. "evitar capas vacías"** (plan §4): las 6 carpetas `src/` ya existen vacías. Decisión ya registrada en `PLAN_MAESTRO.md` §3: se mantienen, pero solo se crea código cuando haga falta; vigilar que no aparezcan proyectos o abstracciones sin uso.
3. **Sitio legado inaccesible desde el entorno cloud** (`docs/STATE.md`): el spike de inventario no puede verificarse aquí contra el sitio real; la corrida real debe hacerse en la máquina del dueño. Las pruebas automatizadas del spike deben usar un servidor HTTP local de prueba (no el sitio real) y declararse como tales.
4. **Credencial de desarrollo en `docker-compose.yml`** (`POSTGRES_PASSWORD: postgres_dev_password`) versionada en git. Es solo local, pero contradice "no credenciales en git"; pasar a `.env` (ignorado) + `.env.example` en Ola 0.
5. **Herramientas ausentes** (`dotnet`, `trivy`): build, test y escaneo de licencias dependen de imágenes Docker; definirlas en Ola 0.
6. **Paramore.Brighter:** declarado MIT en el kickoff; verificar con `trivy` sus dependencias transitivas antes de integrarlo (PENDIENTE DE VERIFICACIÓN).
7. **Marco normativo sin verificar:** artículos, plazos y unidades responsables no están confirmados (ver `docs/MATRIZ_CUMPLIMIENTO.md`).
8. **Logo/escudo oficial y paleta:** no hay material aprobado en el repo; no crear ni usar logos hasta recibirlo.

## 6. Decisión de fase 0: **reutilizar la plantilla**

Justificación:
- No hay producto funcional que preservar ni código que refactorizar: el riesgo de reutilizar es nulo.
- La plantilla ya aporta lo que el plan exige: gobierno (`AGENTS.md`), flujo Git, política de licencias, PostgreSQL 17 con healthcheck, `Directory.Build.props` con `net10.0`, carpetas de pruebas separadas (unit/integration/regression/e2e) y subagentes por rol.
- La estructura de 6 proyectos coincide con los módulos del plan (API, Worker para trabajos largos, Persistence aislada, Security para Identity/RBAC/auditoría), con la salvedad del riesgo 2.
- Iniciar desde cero solo duplicaría la configuración sin beneficio.

Siguiente paso: Ola 0 según `docs/BACKLOG.md` tras cerrar Orden 001.
