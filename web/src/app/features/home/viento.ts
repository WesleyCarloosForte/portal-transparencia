import { ruido3 } from './tela-simulacion';

/** Ráfaga de viento compartida (≈1 ± 0.4) a partir de ruido de baja frecuencia: la bandera y el follaje respiran con las mismas ráfagas. */
export function rafagaViento(t: number, semilla = 1): number {
  return 1 + 0.32 * ruido3(t * 0.13, 0.5, 0, semilla) + 0.14 * ruido3(t * 0.41, 3.1, 1, semilla + 1);
}
