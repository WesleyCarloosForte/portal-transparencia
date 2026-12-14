export const PERMISOS = {
  usuarios: 'users.manage',
  auditoria: 'audit.view',
} as const;

/** Roles con TOTP obligatorio (docs/PLAN_FASE_2.md, seccion 3). */
export const ROLES_CON_MFA_OBLIGATORIO: readonly string[] = ['superadministrador_tecnico', 'administrador_institucional'];
