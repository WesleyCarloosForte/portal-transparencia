# Importer: inventario de una página (spike OR1-03)

Consola .NET 10 que inventaría UNA página pública y escribe `manifest.jsonl`, `manifest.csv` y `requests.jsonl` (bitácora de peticiones). No descarga archivos: solo `GET` de `robots.txt` y de la semilla, y `HEAD` de cada enlace a documento (`GET` solo de encabezados si el servidor responde 405/501). Reglas en `docs/PLAN_DE_IMPORTACION.md`.

## Uso

    dotnet run --project tools/importer/src/TransparenciaPuertoAdela.Importer -- inventory \
      --seed <url> --allow-host <host> [--allow-www] [--out <dir>] [--delay-ms 2000] \
      [--timeout-s 15] [--max-bytes 5242880] [--user-agent "..."] [--dry-run]

- `--allow-host` es obligatorio (repetible); coincidencia exacta de host. `--allow-www` (opcional) acepta además la variante `www.`.
- `--delay-ms` mínimo 2000 (solo se puede subir); se respeta `Crawl-delay` si es mayor.
- `--dry-run`: hace las peticiones permitidas pero no escribe archivos.
- Sin `--out`: `inventory-out/<UTC timestamp>/`. Nunca sobreescribe manifiestos existentes.
- User-Agent por defecto: `TransparenciaPuertoAdela-Inventario/0.1 (+contacto: PENDIENTE)` (el contacto lo define el dueño).
- Códigos de salida: 0 ok, 1 inventario detenido (robots, semilla, E/S), 2 uso incorrecto, 3 detenido por 403/429 en un enlace.
- Si `robots.txt` no se puede leer (incluye 404) el inventario se detiene (regla conservadora del plan).
- Se desactiva el proxy del sistema (`UseProxy=false`) para que la validación anti-SSRF vea la IP real conectada.
- Solo https y puerto 443 (`esquema_no_permitido` / `puerto_no_permitido`); http únicamente como salto que redirige a https del mismo host. robots.txt se evalúa en cada salto de redirección (`robots_denegado`). Crawl-delay mayor a 60 s aborta con `crawl_delay_excesivo`.
- Si el inventario se detiene tras haber hecho peticiones, igualmente se escribe `requests.jsonl`. Los archivos se crean con CreateNew (nunca sobreescriben) y se muestra la ruta absoluta del directorio de salida.
- **Seguridad de los datos del manifiesto:** `link_text`, `context` y `filename` provienen del HTML/cabeceras del sitio y son **HTML/texto NO confiable**: no renderizar como HTML sin escapar. El CSV antepone `'` a valores que empiezan con `= + - @` tab o CR (inyección de fórmulas).
- No se versionan manifiestos de corridas reales sin revisión (posibles datos personales).

## Pruebas (sin red externa, HttpMessageHandler de prueba y DNS falso)

    docker run --rm -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 \
      dotnet test tools/importer/tests/TransparenciaPuertoAdela.Importer.Tests

Dependencias de terceros: solo xUnit / Microsoft.NET.Test.Sdk en el proyecto de pruebas.
