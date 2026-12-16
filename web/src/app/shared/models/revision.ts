export interface Revision {
  id: number;
  version: number;
  evento: string;
  estadoAnterior: string | null;
  estadoNuevo: string;
  actorId: string | null;
  actorEmail: string | null;
  instanteUtc: string;
  motivo: string | null;
}
