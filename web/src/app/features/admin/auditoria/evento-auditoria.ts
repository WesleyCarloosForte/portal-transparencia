/** Campos asumidos: el contrato de GET /api/auditoria esta PENDIENTE. Solo se muestra lo que la API entregue. */
export interface EventoAuditoria {
  id: string | number;
  fechaUtc?: string;
  actor?: string | null;
  accion?: string;
  recurso?: string | null;
  resultado?: string | null;
}
