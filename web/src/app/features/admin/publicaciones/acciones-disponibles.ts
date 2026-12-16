import { PERMISOS } from '../../../core/auth/permisos';

export interface AccionesDisponibles {
  guardar: boolean;
  enviar: boolean;
  aprobar: boolean;
  rechazar: boolean;
  publicar: boolean;
  publicarAhora: boolean;
  nuevaVersion: boolean;
  retirar: boolean;
}

/** Qué botones mostrar según estado y permisos. La API vuelve a validar todo. `estado` null = ficha nueva. */
export function accionesDisponibles(estado: string | null, activo: boolean, puede: (permiso: string) => boolean): AccionesDisponibles {
  const escribir = puede(PERMISOS.publicacionesEscribir);
  const aprobar = puede(PERMISOS.publicacionesAprobar);
  const publicar = puede(PERMISOS.publicacionesPublicar);
  const vivo = activo && estado !== 'archived';
  const nueva = estado === null;
  return {
    guardar: escribir && (nueva || (vivo && (estado === 'draft' || estado === 'rejected'))),
    enviar: escribir && vivo && estado === 'draft',
    aprobar: aprobar && vivo && estado === 'in_review',
    rechazar: aprobar && vivo && (estado === 'in_review' || estado === 'approved'),
    publicar: publicar && vivo && estado === 'approved',
    publicarAhora:
      escribir && aprobar && publicar && (nueva || (vivo && (estado === 'draft' || estado === 'rejected' || estado === 'in_review' || estado === 'approved'))),
    nuevaVersion: escribir && vivo && estado === 'published',
    retirar: puede(PERMISOS.publicacionesRetirar) && vivo && !nueva,
  };
}
