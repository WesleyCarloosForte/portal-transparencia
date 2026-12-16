const ALFABETO_BASE32 = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567';

function decodificarBase32(secreto: string): Uint8Array {
  const limpio = secreto.toUpperCase().replace(/=+$/g, '').replace(/[^A-Z2-7]/g, '');
  const bytes: number[] = [];
  let buffer = 0;
  let bits = 0;

  for (const ch of limpio) {
    const valor = ALFABETO_BASE32.indexOf(ch);
    if (valor === -1) continue;
    buffer = (buffer << 5) | valor;
    bits += 5;
    if (bits >= 8) {
      bits -= 8;
      bytes.push((buffer >>> bits) & 0xff);
    }
  }

  return new Uint8Array(bytes);
}

export async function generarCodigoTotp(
  secretoBase32: string,
  timestampMs = Date.now(),
  pasoSegundos = 30,
  digitos = 6
): Promise<string> {
  const claveBytes = decodificarBase32(secretoBase32);
  const contador = Math.floor(timestampMs / 1000 / pasoSegundos);
  const mensaje = new Uint8Array(8);
  let restante = contador;
  for (let i = 7; i >= 0; i--) {
    mensaje[i] = restante & 0xff;
    restante = Math.floor(restante / 256);
  }

  const clave = await globalThis.crypto.subtle.importKey(
    'raw',
    claveBytes,
    { name: 'HMAC', hash: 'SHA-1' },
    false,
    ['sign']
  );
  const firma = new Uint8Array(await globalThis.crypto.subtle.sign('HMAC', clave, mensaje));
  const offset = firma[firma.length - 1] & 0x0f;
  const binario =
    ((firma[offset] & 0x7f) << 24) |
    ((firma[offset + 1] & 0xff) << 16) |
    ((firma[offset + 2] & 0xff) << 8) |
    (firma[offset + 3] & 0xff);

  const modulo = 10 ** digitos;
  return String(binario % modulo).padStart(digitos, '0');
}
