---
name: devops-release
description: Prácticas de entrega continua, pipelines CI/CD con GitHub Actions, contenedorización optimizada con Docker multi-stage, docker-compose para desarrollo local y estrategias de versionado y despliegue seguro sin costos de licencias.
---

# DevOps, Containerization & Automated Release

Esta skill define los estándares de automatización de compilación, empaquetado, pruebas continuas y despliegue para arquitecturas basadas en .NET 10, Angular y PostgreSQL, utilizando únicamente herramientas libres y estándares de la industria.

## 1. Entorno de Desarrollo Local con Docker Compose
- Orquestación local reproducible mediante `docker-compose.yml`:
  - Servicio **PostgreSQL** oficial con volumen persistente, inicialización de extensiones (ej. `unaccent`, `pg_trgm`, `uuid-ossp`) y salud monitorizada (`healthcheck`).
  - Servicio opcional de visualización de base de datos libre (ej. `Adminer` o `pgAdmin`).
  - Servicios de emulación local para almacenamiento de archivos y servidor SMTP de prueba (ej. `MailHog` o `Mailpit`).

## 2. Dockerfiles Multi-Stage de Alto Rendimiento
- **Backend (.NET 10)**:
  - Etapa de compilación usando `mcr.microsoft.com/dotnet/sdk:10.0` para restauración de paquetes y compilación optimizada (`dotnet publish -c Release`).
  - Etapa de ejecución usando `mcr.microsoft.com/dotnet/aspnet:10.0-alpine` o `chiseled` (distroless) para minimizar vulnerabilidades de seguridad y reducir el tamaño de imagen (< 150MB).
  - Ejecución bajo usuario no privilegiado (`USER app`).
- **Frontend (Angular)**:
  - Etapa de compilación usando `node:24-alpine` ejecutando `npm ci` y `ng build --configuration production`.
  - Etapa de servicio estático usando imagen ultraliviana de `nginx:alpine` configurada con gzip, brotli, encabezados de caché seguros y reescritura de rutas para Single Page Application (`try_files $uri $uri/ /index.html;`).

## 3. Pipelines de CI/CD (GitHub Actions / GitLab CI)
- **Flujo de Integración Continua (CI)**:
  - Disparado en cada Pull Request o push a ramas principales:
    1. **Linting & Code Style**: Verificación de formato (`dotnet format --verify-no-changes` y `ng lint`).
    2. **Compilación estricta**: Advertencias tratadas como errores (`TreatWarningsAsErrors`).
    3. **Ejecución de Pruebas**: Ejecución de pruebas unitarias y de integración con PostgreSQL efímero.
    4. **Escaneo de Vulnerabilidades**: Auditoría de dependencias gratuitas con `dotnet list package --vulnerable` y `npm audit`.
- **Flujo de Despliegue Continuo (CD)**:
  - Generación de artefactos y contenedores versionados mediante Git Tags semánticos (`v1.0.0`).
  - Publicación en registros de contenedores (Docker Hub o GitHub Container Registry - GHCR).
  - Despliegue automatizado sin caídas de servicio (Rolling updates o Blue/Green) en servidores Linux o clústeres Kubernetes/Docker Swarm.

## 4. Migraciones de Base de Datos Seguras en Producción
- Cero migraciones automáticas al iniciar el servicio web en producción (`context.Database.Migrate()` en runtime desaconsejado en clústeres de múltiples instancias para evitar bloqueos y condiciones de carrera).
- Generación de scripts SQL idempotentes (`dotnet ef migrations script --idempotent`) ejecutados en una etapa previa dedicada del pipeline de despliegue antes de habilitar el tráfico a los nuevos contenedores.
