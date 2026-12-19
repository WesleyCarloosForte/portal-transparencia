export const FOLLAJE_VERTICE = `
precision mediump float;
attribute vec2 a_p;
varying vec2 v_s;
uniform vec2 u_tam;
void main() {
  v_s = vec2(a_p.x * 0.5 + 0.5, 0.5 - a_p.y * 0.5) * u_tam;
  gl_Position = vec4(a_p, 0.0, 1.0);
}`;

/**
 * Solo desplaza los píxeles de la propia foto: el color de salida es siempre una muestra de la foto (sin teñir, iluminar ni mezclar
 * otra imagen). La máscara solo decide cuánto se desplaza y cuán opaca es la capa; con amplitud 0 cada píxel es el de la foto.
 */
export const FOLLAJE_FRAGMENTO = `
precision mediump float;
varying vec2 v_s;
uniform sampler2D u_foto;
uniform sampler2D u_mascara;
uniform vec2 u_tam;      // px CSS del lienzo
uniform vec2 u_img;      // px naturales de la foto
uniform vec2 u_pos;      // object-position (0..1)
uniform float u_t;
uniform float u_amp;     // px CSS de balanceo
uniform float u_temblor; // px CSS de temblor fino
uniform float u_racha;   // rafaga compartida (~1)
uniform vec2 u_pivote;   // horquilla del tronco (0..1 de la foto): el follaje gira en arco a su alrededor

float hsh(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vn(vec2 p) {
  vec2 i = floor(p), f = fract(p);
  f = f * f * (3.0 - 2.0 * f);
  return mix(mix(hsh(i), hsh(i + vec2(1.0, 0.0)), f.x), mix(hsh(i + vec2(0.0, 1.0)), hsh(i + vec2(1.0, 1.0)), f.x), f.y) * 2.0 - 1.0;
}

void main() {
  float s = max(u_tam.x / u_img.x, u_tam.y / u_img.y);
  vec2 d = u_img * s;
  vec2 o = (u_tam - d) * u_pos;
  vec2 uv = (v_s - o) / d;
  float m = texture2D(u_mascara, uv).r;
  if (m < 0.01) { gl_FragColor = vec4(0.0); return; }
  float asp = u_img.x / u_img.y;
  float dm = smoothstep(0.05, 0.85, m);
  // Más movimiento lejos del tronco (0 junto a él), en arco alrededor de la horquilla.
  vec2 r = v_s - (o + u_pivote * d);
  float dist = length(r);
  float w = smoothstep(0.05 * d.y, 0.55 * d.y, dist);
  vec2 tang = r / max(dist, 1.0);
  tang = vec2(-tang.y, tang.x);
  // Grupos de ramas: amplitud y fase propias por zona (ruido de baja frecuencia), no toda la copa a la vez.
  float gA = 0.75 + 0.35 * vn(uv * vec2(3.0 * asp, 3.0) + vec2(5.3, 2.1));
  float gF = 1.6 * vn(uv * vec2(2.2 * asp, 2.2));
  // Vaivén de ~3.6 s que recorre la copa de izquierda a derecha (como flamea la bandera), con ráfagas que suben y aflojan.
  float ph = 6.2832 * u_t / 3.6 - uv.x * asp * 3.2 + gF;
  float pulso = 0.5 + 0.5 * sin(6.2832 * u_t / 8.0 - uv.x * asp * 2.2);
  float env = (0.55 + 0.45 * pulso) * (0.6 + 0.6 * clamp(u_racha, 0.5, 1.5));
  vec2 mov = vec2(sin(ph), 0.25 * sin(ph + 1.2)) + 0.4 * tang * sin(ph + 0.9);
  vec2 sway = u_amp * w * gA * env * mov;
  // Temblor fino de las hojas (~2 Hz), con fase por racimo.
  vec2 f = uv * vec2(46.0 * asp, 46.0);
  vec2 temblor = u_temblor * (0.3 + 0.7 * w) * vec2(vn(f + vec2(u_t * 3.5, 0.0)), vn(f + vec2(31.0, 17.0 - u_t * 3.1)));
  vec2 desp = (sway + temblor) * dm;
  vec2 muestra = uv - desp / d;
  vec3 c = texture2D(u_foto, muestra).rgb;
  float a = smoothstep(0.0, 0.06, m);
  gl_FragColor = vec4(c * a, a);
}`;
