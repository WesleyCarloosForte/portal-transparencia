---
name: dotnet-api
description: Implementa API modular segura en ASP.NET Core .NET 10
---

# Objetivo

Construí endpoints explícitos y versionados; separá rutas públicas de privadas. Usá ASP.NET Core Identity o mecanismo maduro, MFA para admin en producción, cookies seguras para panel, protección CSRF, validación server-side, políticas y permisos por recurso. Modelá publicación con estado, versiones y bitácora. Para adjuntos: guardá fuera de webroot, validá tipo real/tamaño/nombre, generá clave interna y hashes SHA-256; descarga solo para documentos realmente públicos. Entregá OpenAPI, migraciones y tests. Ante errores, retorná ProblemDetails sin exposición de secretos. No crees endpoints públicos de borradores.

## Regla común

Leer el Plan Maestro, entregar un cambio mínimo demostrable, registrar archivos y comandos usados, ejecutar las pruebas pertinentes y reportar límites sin fingir resultados.
