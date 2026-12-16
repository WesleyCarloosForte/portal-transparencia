export const PERMISOS = {
  usuarios: 'users.manage',
  auditoria: 'audit.view',
  modulosLeer: 'modules.read',
  modulosEscribir: 'modules.write',
  contenidosLeer: 'contenidos.leer',
  contenidosEscribir: 'contenidos.escribir',
  publicacionesLeer: 'publications.read',
  publicacionesEscribir: 'publications.write',
  publicacionesAprobar: 'publications.approve',
  publicacionesPublicar: 'publications.publish',
  publicacionesRetirar: 'publications.retire',
} as const;

/**
 * Mapa unico (docs/PLAN_FASE_3.md, 2.3): publications.write otorga tambien approve, publish y retire.
 * La autorizacion real se aplica en la API; esto solo decide que botones mostrar.
 */
const OTORGADOS: Readonly<Record<string, readonly string[]>> = {
  'publications.write': ['publications.approve', 'publications.publish', 'publications.retire'],
};

export function permisosEfectivos(permisos: readonly string[]): ReadonlySet<string> {
  const todos = new Set(permisos);
  for (const p of permisos) for (const extra of OTORGADOS[p] ?? []) todos.add(extra);
  return todos;
}

/** Roles con TOTP obligatorio (docs/PLAN_FASE_2.md, seccion 3). */
export const ROLES_CON_MFA_OBLIGATORIO: readonly string[] = ['superadministrador_tecnico', 'administrador_institucional'];
