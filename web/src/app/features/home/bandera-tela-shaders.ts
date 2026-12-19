/** Shaders de la bandera (WebGL1, GLSL ES 1.00): paño simulado en CPU, mástil y sombra. */

export const VERTICE_TELA = `
precision highp float;
attribute vec3 a_pos;
attribute vec3 a_n;
attribute float a_cur;
attribute vec2 a_uv;
uniform mat4 u_vp;
uniform mat4 u_modelo;
uniform vec2 u_desvio;
varying vec2 v_uv;
varying vec3 v_n;
varying vec3 v_pos;
varying float v_cur;

void main() {
  vec4 mundo = u_modelo * vec4(a_pos, 1.0);
  v_uv = a_uv;
  v_n = a_n;
  v_cur = a_cur;
  v_pos = mundo.xyz;
  vec4 pos = u_vp * mundo;
  pos.xy += u_desvio * pos.w;
  gl_Position = pos;
}
`;

export const FRAGMENTO_TELA = `
#ifdef GL_FRAGMENT_PRECISION_HIGH
precision highp float;
#else
precision mediump float;
#endif
varying vec2 v_uv;
varying vec3 v_n;
varying vec3 v_pos;
varying float v_cur;
uniform sampler2D u_anverso;
uniform sampler2D u_reverso;
uniform vec3 u_ojo;

const vec3 CARBON = vec3(0.122, 0.102, 0.098);

void main() {
  vec3 N = normalize(v_n);
  vec3 V = normalize(u_ojo - v_pos);
  bool dorso = dot(N, V) < 0.0;
  if (dorso) N = -N;
  // El dorso se lee al derecho desde atrás: se refleja u respecto del anverso.
  vec3 base = dorso ? texture2D(u_reverso, vec2(1.0 - v_uv.x, v_uv.y)).rgb : texture2D(u_anverso, v_uv).rgb;

  // Vaina blanca reforzada en el borde sujeto, con su costura.
  float vaina = 1.0 - smoothstep(0.0150, 0.0165, v_uv.x);
  base = mix(base, vec3(0.93, 0.91, 0.86), vaina);
  base *= 1.0 - 0.22 * (smoothstep(0.0132, 0.0150, v_uv.x) * (1.0 - smoothstep(0.0150, 0.0168, v_uv.x)));
  vec3 L = normalize(vec3(-0.5, 0.7, 0.55));
  vec3 calida = vec3(1.0, 0.95, 0.88);
  float ndl = dot(N, L);
  float luz = smoothstep(0.12, 0.68, ndl);
  float factor = mix(0.46, 1.0, luz);
  float oclusion = 1.0 - 0.26 * smoothstep(0.0, 1.0, clamp(v_cur * 220.0, 0.0, 1.0));
  float trans = clamp(-ndl, 0.0, 1.0) * 0.16;
  float espec = pow(max(dot(N, normalize(L + V)), 0.0), 40.0) * 0.07;
  float trama = 1.0;

  vec3 col = base * factor * oclusion * trama * mix(vec3(1.0), calida, 0.5 + 0.4 * luz);
  col += base * vec3(1.0, 0.86, 0.64) * trans + calida * espec;
  col = mix(col, CARBON, 0.04);
  gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
}
`;

/** Mástil, remate y argollas: cuadriláteros ya proyectados a pantalla con coordenadas locales para sombrearlos. */
export const VERTICE_MASTIL = `
precision highp float;
attribute vec2 a_p;
attribute vec2 a_q;
attribute vec2 a_t;
varying vec2 v_q;
varying vec2 v_t;
void main() {
  v_q = a_q;
  v_t = a_t;
  gl_Position = vec4(a_p, 0.0, 1.0);
}
`;

export const FRAGMENTO_MASTIL = `
precision mediump float;
varying vec2 v_q;
varying vec2 v_t;
const vec3 CARBON = vec3(0.122, 0.102, 0.098);

void main() {
  vec3 L = normalize(vec3(-0.5, 0.7, 0.55));
  vec3 base = vec3(0.80, 0.80, 0.78);
  vec3 N;
  float alfa = 1.0;
  if (v_t.x < 0.5) {
    float s = clamp(v_q.x, -1.0, 1.0);
    N = vec3(s, 0.0, sqrt(max(1.0 - s * s, 0.0)));
  } else if (v_t.x < 1.5) {
    float r = length(v_q);
    if (r > 1.0) discard;
    alfa = 1.0 - smoothstep(0.92, 1.0, r);
    N = vec3(v_q.x, -v_q.y, sqrt(max(1.0 - r * r, 0.0)));
    base = vec3(0.86, 0.82, 0.70);
  } else if (v_t.x < 2.5) {
    float r = length(v_q);
    alfa = smoothstep(0.50, 0.62, r) * (1.0 - smoothstep(0.92, 1.0, r));
    if (alfa <= 0.0) discard;
    N = normalize(vec3(v_q.x, -v_q.y, 0.6));
    base = vec3(0.60, 0.61, 0.62);
  } else if (v_t.x < 3.5) {
    // Driza: cuerda fina, clara y trenzada (v_q.x a lo ancho, v_q.y metros a lo largo en px).
    float a = abs(v_q.x);
    alfa = 1.0 - smoothstep(0.62, 1.0, a);
    float trenza = 0.5 + 0.5 * sin(v_q.y * 2.2 + v_q.x * 2.4);
    N = vec3(v_q.x, 0.0, sqrt(max(1.0 - v_q.x * v_q.x, 0.0)));
    base = mix(vec3(0.74, 0.69, 0.58), vec3(0.93, 0.89, 0.79), trenza);
  } else if (v_t.x < 4.5) {
    // Nudo o roldana: esfera de cuerda.
    float r = length(v_q);
    if (r > 1.0) discard;
    alfa = 1.0 - smoothstep(0.85, 1.0, r);
    N = vec3(v_q.x, -v_q.y, sqrt(max(1.0 - r * r, 0.0)));
    base = vec3(0.86, 0.81, 0.69);
  } else {
    // Cornamusa: barra de acero.
    float a = abs(v_q.y);
    alfa = 1.0 - smoothstep(0.8, 1.0, abs(v_q.x)) * 0.0;
    N = vec3(0.0, v_q.y, sqrt(max(1.0 - v_q.y * v_q.y, 0.0)));
    base = vec3(0.58, 0.59, 0.60);
  }
  float luz = smoothstep(-0.2, 0.9, dot(N, L));
  float espec = pow(max(dot(N, normalize(L + vec3(0.0, 0.0, 1.0))), 0.0), 30.0) * 0.18;
  vec3 col = base * mix(0.62, 1.0, luz) * mix(vec3(1.0), vec3(1.0, 0.95, 0.88), 0.5) + espec;
  col = mix(col, CARBON, 0.04);
  alfa *= clamp(1.0 - v_t.y, 0.0, 1.0);
  gl_FragColor = vec4(clamp(col, 0.0, 1.0) * alfa, alfa);
}
`;
