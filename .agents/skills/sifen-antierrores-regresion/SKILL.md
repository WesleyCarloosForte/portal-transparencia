---
name: sifen-antierrores-regresion
description: Use when implementing or reviewing SIFEN v150 XML, XMLDSig signing, QR generation, outbox workers, API/Angular DTO contracts, or fixing any bug in FacturacionPy
---

# SIFEN Anti-Errores y Puertas de Regresión (`FacturacionPy`)

## Regla Madre (No Negociable)

**1 Bug = 1 Entrada en esta Skill + 1 Test de Regresión Permanente.**

Ningún bugfix se considera cerrado con solo arreglar el código. Todo bug nuevo exige:
1. Registrar el patrón de error y su prohibición dura en la tabla de esta skill.
2. Agregar un test permanente en `tests/regression/` (o `tests/unit/` / `tests/integration/`) que **falle antes del fix** y **pase después**.

---

## Patrones de Error Reales y Prohibiciones Duras

| Patrón de Error | Caso Real | Prohibición Dura |
|---|---|---|
| **XML armado por string en Controllers** | `InutilizacionController.cs` | **PROHIBIDO** construir XML (`<rDE`, `<rGesEve`, `<rEve`) en `FacturacionPy.Api`. Todo XML nace en `FacturacionPy.Fiscal.Infrastructure.Xml`. |
| **Hora UTC en XML SIFEN** | `InutilizacionController.cs`, `ProcesadorOutboxFiscalService.cs` | **PROHIBIDO** usar `DateTime.UtcNow` o `DateTimeOffset.UtcNow` para `<dFecFirma>`, `<dFeEmiDE>` o `<dFecEmi>`. Usar siempre `FiscalClock` (`America/Asuncion`). |
| **Validación XML con `Assert.Contains`** | `RegresionBug030XsdSifenV150Tests.cs`, `BUG-036` | **PROHIBIDO** aprobar generadores XML solo con `Assert.Contains`. Todo XML generado debe pasar validación `XmlSchemaSet` contra los `.xsd` oficiales SIFEN v150. |
| **Omisión de nodos obligatorios XSD en NCE** | `GeneradorXmlNceV150.cs` (omisión de `<cUniMed>`/`<dDesUniMed>` en `<gCamItem>`) | **PROHIBIDO** omitir nodos obligatorios de `<gCamItem>` en NCE o FE; validar siempre con `XmlSchemaSet` contra `DE_v150.xsd`. |
| **Firma XMLDSig solo para `<DE>`** | `SifenSignedXml.cs` | `GetIdElement` debe resolver `Id` tanto en `<DE>` como en `<rEve>` (y cualquier nodo con atributo `Id` numérico o alfanumérico). |
| **Outbox con descarte silencioso** | `ProcesadorOutboxFiscalService.cs` | **PROHIBIDO** hacer `return true` tras reclamar un trabajo de outbox sin llamar a `MarcarCompletado*` o `MarcarError*` / reencolar. |
| **Desalineación JSON `.cs` ↔ `.ts`** | `EmitirDocumentoRequest.cs` vs `.ts` | **PROHIBIDO** modificar un Request/DTO en `.cs` o `.ts` sin verificar paridad 1:1 de nombres JSON y ejecutar el test de reflexión de contratos. |
| **QR sin vector oficial / sin `PadLeft(4,'0')`** | `BUG-038` | `GeneradorQrSifen` debe usar `IdCSC.PadLeft(4, '0')`, `0.00` en monedas `!= PYG`, y orden exacto de 10 parámetros SIFEN v150. |
| **Buscador/KPIs placebo en memoria e inconsistencia de estados** | `ComprobantesEmitidosComponent.ts` (filtros sin enviar al backend + `APROBADO`/`ACEPTADO`) | **PROHIBIDO** filtrar o calcular KPIs solo en memoria sobre la página actual; pasar filtros al backend y usar estados canónicos consistentes (`ACEPTADO`, no mezclar `APROBADO`). |
| **DTOs/Endpoints stub sin persistencia real** | Ola 2 (`EmitirDocumentoRequest`, `PUT configuracion-fiscal`, `GET documentos`, `GET lotes/{id}/documentos`, `POST webhooks/.../reintentar`) | **PROHIBIDO** agregar propiedades a un Request o query params/endpoints en `Controllers/` sin conectar la persistencia real en `FacturacionPy.Persistence/`. Si falta un método de repositorio o migración, devolver la dependencia a `@coordinator` (rol `BD/Docs`), nunca entregar un stub que solo compila. |
| **Pantallas/componentes Angular sin CSS del design system** | `SifenDashboardComponent.ts`, `SifenLotesMonitorComponent.ts` (clases Tailwind inexistentes en lugar de tokens `--fp-*`) | **PROHIBIDO** crear pantallas/componentes Angular sin estilos del design system (`styles` / tokens de `styles.scss`). |

---

## Checklist Obligatorio Antes de Codificar

- [ ] ¿Voy a tocar XML o firma? Revisar `sifen-py-v150/SKILL.md` y confirmar que el generador vive en `FacturacionPy.Fiscal`.
- [ ] ¿Voy a usar fechas? Usar `FiscalClock` (`America/Asuncion`), nunca `UtcNow`.
- [ ] ¿Voy a tocar un DTO/Request? Abrir el par `.cs` y `.ts` lado a lado.
- [ ] ¿Voy a implementar filtros o KPIs en Angular? Confirmar que el endpoint backend recibe los parámetros y devuelve totales reales.

## Checklist Obligatorio Antes de Aprobar (QA / PR)

- [ ] `XmlSchemaSet` contra `.xsd` oficiales v150 en verde (sin `Assert.Contains` como único respaldo).
- [ ] Test de firma XMLDSig ejecutado para `<DE>` **y** `<rEve>` (incluyendo `Id` que empiece con dígito).
- [ ] Test de paridad JSON `.cs` ↔ `.ts` en verde.
- [ ] Test de arquitectura: 0 `UtcNow` en generadores XML/Controllers y 0 XML manual en `Controllers/`.
- [ ] Si es un bugfix: existe nuevo test en `tests/regression/` + nueva fila en esta skill.
- [ ] **FIX-DOCS-JSON (2026-12-07)**: Al editar `web/public/docs/*.json`, validar sintaxis JSON con `node -e "JSON.parse(require('fs').readFileSync('web/public/docs/plataforma-web.json','utf8'))"` antes de commit/merge (evitar comas dobles `,,` o trailing commas que rompen `/docs` con `"No se pudo cargar la guía de Plataforma Web."`).
- [ ] **UI-MODALES-GAP (2026-12-07)**: Todo modal debe usar el footer estándar con `gap` y `margin-top` (nunca botones pegados).
