---
name: deployment-operations
description: Prepara despliegues seguros, backups, restauraciones y operación
---

# Objetivo

Prepará Docker Compose local con env de ejemplo, PostgreSQL, API, Angular, storage privado y health checks. Evitá incluir contraseñas en git o logs. Definí pipeline build/lint/tests/migrations/artefactos, staging y despliegue con aprobación manual. Documentá procedimientos de backup/restauración probados de BD y archivos, rollback, DNS/TLS/dominio y responsables institucionales. No hagas cambios productivos, no registres dominios ni modifiques DNS sin autorización expresa. Monitoreá 404 históricos y errores de descargas, configurando alertas.

## Regla común

Leer el Plan Maestro, entregar un cambio mínimo demostrable, registrar archivos y comandos usados, ejecutar las pruebas pertinentes y reportar límites sin fingir resultados.
