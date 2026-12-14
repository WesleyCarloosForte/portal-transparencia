---
name: sifen-py-v150
description: Normativa técnica SIFEN v150 (DNIT/SET Paraguay) para Facturación Electrónica: estructura XML/XSD (FE iTiDE=1, NCE iTiDE=5, Evento Cancelación), plazos legales, firma XMLDSig, QR, URLs SOAP TEST/PROD, respuestas y códigos oficiales.
---

# SIFEN v150 — Guía Normativa y Operativa (`FacturacionPy`)

Referencia oficial: `docs/MANUAL_TECNICO_SIFEN_150.md` y `docs/SIFEN_V150_RESUMEN_Y_BRECHAS.md`.

---

## 1. Comprobantes y Orden Estricto XSD

Namespace raíz: `http://ekuatia.set.gov.py/sifen/xsd`, versión `dVerFor = 150`.

### 1.1. Factura Electrónica (`FE`, `iTiDE = 1`)
- `rDE` -> `DE` (`@Id` CDC 44 dígitos, `dDVId`, `dFecFirma` `yyyy-MM-ddTHH:mm:ss` en `America/Asuncion`, `dSisFact = 1`).
- `gOpeDE` (`iTipEmi`, `dDesTipEmi`, `dCodSeg` 9 dígitos) -> `gTimb` (`iTiDE=1`, `dNumTim`, `dEst` 3, `dPunExp` 3, `dNumDoc` 7, `dFeIniT`).
- `gDatGralOpe`:
  - `dFeEmiDE`, `gOpeCom` (`iTipTra`, `iTImp`, `cMoneOpe`, `dCondTiCam`, `dTiCam` si `!= PYG`).
  - `gEmis` completo + `gActEco`.
  - `gDatRec`: `iNatRec` (`1=Contribuyente`, `2=No contribuyente`), `iTiOpe` (`1..4`), `cPaisRec`, **`dDesPaisRe`** (orden estricto XSD). Si `iNatRec=2` e `iTipIDRec=5` (Innominado), NT 024 limita `dTotGralOpe < 7.000.000 PYG` (salvo muestra médica).
- `gDtipDE`:
  - `gCamFE` (`iIndPres`, `dDesIndPres`).
  - `gCamCond` (`iCondOpe` `1=Contado`/`2=Crédito`): en Contado `gPaConEIni` con `iTiPago`, **`dDesTiPag`**, `dMonTiPag`, `cMoneTiPag`; en Crédito `gPagCred` (`iCondCred`, `dPlazoCre`, `dCuotas`, `gCuotas`).
  - `gCamItem` (1..999): `gValorItem` (`gValorRestaItem`) + `gCamIVA` (`iAfecIVA`, **`dDesAfecIVA`**, `dPropIVA`, `dTasaIVA`, `dBasGravIVA`, `dLiqIVAItem`, `dBasExe`).
- **`gTotSub`** (obligatorio, orden estricto): `dSubExe`, `dSubExo`, `dSub5`, `dSub10`, `dTotOpe`, `dTotDesc`, `dTotDescGlotem`, `dTotAntItem`, `dTotAnt`, `dPorcDescTotal`, `dDescTotal`, `dAnticipo`, `dRedon`, `dTotGralOpe`, `dIVA5`, `dIVA10`, `dTotIVA`, `dBaseGrav5`, `dBaseGrav10`, `dTBasGraIVA`.

### 1.2. Nota de Crédito Electrónica (`NCE`, `iTiDE = 5`)
- Misma estructura base `DE` (`dFecFirma`, `dSisFact`, `gOpeCom`, `gEmis`, `gDatRec`, `gCamItem`/`gCamIVA`, `gTotSub`).
- En `gDtipDE`: **`gCamNCDE`** (`iMotEmi` `1..8`, `dDesMotEmi`) en lugar de `gCamFE`.
- **`gCamDEAsoc`** obligatorio: `iTipDocAso` (`1=Electrónico`, `2=Impreso`, `3=Constancia Electrónica`), `dDesTipDocAso`, `dCdCDERef` (44 dígitos si `iTipDocAso=1`).

### 1.3. Evento de Cancelación (`rGesEve`)
- Estructura: `<rGesEve>` -> `<rEve Id="...">` (`dFecFirma`, `dVerFor=150`, `<gGroupTiEvt><rGeVeCan><Id>{CDC 44}</Id><mOtEve>{5..500 chars}</mOtEve></rGeVeCan></gGroupTiEvt>`) + `<Signature>`.

---

## 2. Plazos Legales (Manual v150 §6.2.1 — Horas Corridas)

| Caso | Plazo máximo | Cómputo y regla de negocio |
|---|---|---|
| **Transmisión de DE** | **72 horas** | Posteriores a la firma digital del DE. |
| **Cancelación de FE (`iTiDE=1`)** | **48 horas (2 días)** | Desde la aprobación del DE por la SET (fecha/hora SIFEN). El DTE debe existir en SIFEN. |
| **Cancelación DTE distintos a FE** | **168 horas (7 días)** | Desde la aprobación del DTE por la SET (fecha/hora SIFEN). |
| **Vencido el plazo de 48h (FE)** | N/A | **Prohibido cancelar por evento**: es obligatorio emitir **Nota de Crédito Electrónica (`NCE`, `iTiDE=5`)** referenciando el CDC. |

---

## 3. Firma XMLDSig, QR, Modalidades y URLs SOAP

- **Firma XMLDSig:** `RSA-SHA256`, canonicalización exclusiva (`ExcC14N`). El nodo `<Signature>` se inserta **antes** de `<gCamFuFD>` (en `DE` o `rEve`).
- **QR (`gCamFuFD/dCarQR`):** Se genera **después** de firmar usando el `DigestValue` de `<Signature>` y `IdCSC`/`CSC`:
  - `TEST`: `https://ekuatia.set.gov.py/consultas-test/qr?...`
  - `PROD`: `https://ekuatia.set.gov.py/consultas/qr?...`
- **Modalidades de envío:** `UNO_A_UNO` (síncrono) y `LOTE` (asíncrono + consulta de lote).
- **URLs oficiales SOAP (Manual v150 §7.10):**

| Servicio | `TEST` | `PROD` |
|---|---|---|
| Recepción síncrona (`UNO_A_UNO`) | `https://sifen-test.set.gov.py/de/ws/sync/recibe.wsdl?wsdl` | `https://sifen.set.gov.py/de/ws/sync/recibe.wsdl?wsdl` |
| Recepción asíncrona (`LOTE`) | `https://sifen-test.set.gov.py/de/ws/async/recibe-lote.wsdl?wsdl` | `https://sifen.set.gov.py/de/ws/async/recibe-lote.wsdl?wsdl` |
| Consulta de lote | `https://sifen-test.set.gov.py/de/ws/consultas/consulta-lote.wsdl?wsdl` | `https://sifen.set.gov.py/de/ws/consultas/consulta-lote.wsdl?wsdl` |
| Eventos | `https://sifen-test.set.gov.py/de/ws/eventos/evento.wsdl?wsdl` | `https://sifen.set.gov.py/de/ws/eventos/evento.wsdl?wsdl` |

---

## 4. Respuestas XML/SOAP, Códigos Oficiales y Persistencia

- **Envolventes de respuesta:**
  - Síncrono: `rRetEnviDe` (`dCodRes`, `dMsgRes`, `dProtAut`).
  - Lote envío: `rResEnviLoteDe` (`dCodRes`, `dMsgRes`, `dProtConsLote`).
  - Lote consulta: `rResEnviConsLoteDe` (`dCodResLot`, `dMsgResLot`, detalle por DE `gResProcLote`).
  - Eventos: `rRetEnviEventoDe` (`dCodRes`, `dMsgRes`, `gResProcEVe`).
- **Códigos oficiales frecuentes:**
  - `0260`: **Autorizado** (DE aprobado por SIFEN).
  - `0300`: **Lote recibido con éxito** (en cola asíncrona).
  - `0301`: **Lote en procesamiento** (reintentar consulta de lote).
  - `0600`: **Evento registrado con éxito** (ej. Cancelación aprobada).
  - Rechazos frecuentes: `0160` (XML mal formado / XSD), `0161` (Firma XMLDSig inválida), `0162` (CDC inválido), `1000+` (reglas de negocio: timbrado vencido, RUC inexistente, totales inconsistentes).
  - Errores de red/transporte: timeout, HTTP `502`/`503`/`504`, error TLS/mTLS (reintentables según política de backoff; no marcar como rechazo fiscal definitivo).
- **Persistencia en BD y exposición en UI:**
  - Guardar `codigo_respuesta_sifen`, `mensaje_respuesta_sifen`, `numero_protocolo_sifen` y `fecha_respuesta_sifen` en la entidad de documento/lote/evento.
  - **Nunca** registrar XML íntegro, certificados ni Base64 en logs ni en auditoría inmutable.
  - Exponer código, mensaje y protocolo en la UI de detalle/historial del comprobante para diagnóstico operativo.

---

## 5. Catálogos Oficiales Código ↔ Descripción (v150)

- **Geográfico emisor:** `cDepEmi=1` → `dDesDepEmi="CAPITAL"`, `cCiuEmi=1` → `dDesCiuEmi="ASUNCION (DISTRITO)"`, `cDepEmi=10` → `"PARAGUARI"`, `cDepEmi=11` → `"ALTO PARANA"`, `cDepEmi=12` → `"CENTRAL"`.
- **Monedas (`cMoneOpe`/`dDesMoneOpe` y `cMoneTiPag`/`dDMoneTiPag`):** `PYG` → `"Guarani"`, `USD` → `"US Dollar"`, `EUR` → `"Euro"`, `BRL` → `"Real"`, `ARS` → `"Peso Argentino"`.
- **País receptor (`cPaisRec`/`dDesPaisRe`):** `PRY` → `"Paraguay"`, `ARG` → `"Argentina"`, `BRA` → `"Brasil"`, `USA` → `"Estados Unidos de América"`.
- **Tipo documento identidad receptor (`iTipIDRec`/`dDTipIDRec`):** `1` → `"Cédula paraguaya"`, `2` → `"Pasaporte"`, `3` → `"Cédula extranjera"`, `4` → `"Carnet de residencia"`, `5` → `"Innominado"`, `6` → `"Tarjeta Diplomática de exoneración fiscal"`, `9` → `"Otro"`.
- **Unidad de medida (`cUniMed`/`dDesUniMed`):** `77` → `"UNI"`, `83` → `"KG"`, `87` → `"M"`, `89` → `"L"`.
- **Documento asociado NCE (`iTipDocAso`/`dDesTipDocAso`):** `1` → `"Electrónico"`, `2` → `"Impreso"`, `3` → `"Constancia Electrónica"`.
