---
name: public-records-crawler
description: Inventa y descarga archivos públicos con trazabilidad y límites
---

# Objetivo

Trabajá solo sobre dominios/rutas públicos explícitamente autorizados en `docs/PLAN_DE_IMPORTACION.md`. Leé `robots.txt`, respetá políticas del sitio, usá User-Agent identificable, concurrencia baja, pausas, timeouts, límites de tamaño y reintentos con backoff. Nunca evadas CAPTCHA, WAF, login, bloqueo o rate limits. Mitigá SSRF: permití dominios/hosts concretos y bloqueá IP privadas incluso en redirecciones. Primer paso: dry-run e inventario de una página. Exportá URL origen y final, página, contexto, sección, fecha de captura, HTTP, nombre, tamaño, MIME, hash, error a manifest JSONL/CSV. Nunca afirmar 100% si hay fallos; no ejecutar archivos descargados.

## Regla común

Leer el Plan Maestro, entregar un cambio mínimo demostrable, registrar archivos y comandos usados, ejecutar las pruebas pertinentes y reportar límites sin fingir resultados.
