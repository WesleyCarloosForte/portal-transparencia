import { ModuloLetraPublica } from './modulo-letra-publica';

/** Contrato GET /api/publico/modulos (lista plana) y GET /api/publico/modulos/{slug}. */
export interface ModuloPublico {
  id: string;
  parentId: string | null;
  slug: string;
  nombre: string;
  descripcion: string | null;
  orden: number;
  /** Documentos publicados del módulo y de sus descendientes. Una API anterior puede no enviarlo. */
  totalPublicaciones?: number;
  /** Letras/incisos del módulo (presente en módulos de ley como ley-5189-2014 y ley-5282-2014). */
  letras?: ModuloLetraPublica[];
}
