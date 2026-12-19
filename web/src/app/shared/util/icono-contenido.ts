import { NombreIconoSitio } from '../ui/iconos-sitio';

const POR_CLAVE: Record<string, NombreIconoSitio> = {
  'servicio-impuesto-inmobiliario': 'inmueble',
  'servicio-patente-comercial': 'comercio',
  'servicio-licencia-de-conducir': 'vehiculo',
  'servicio-obras-y-construcciones': 'obras',
  'servicio-consultas-y-solicitudes': 'consultas',
  'servicio-documentos-municipales': 'documentos',
  'autoridad-intendencia-municipal': 'intendencia',
  'autoridad-junta-municipal': 'junta',
};

const POR_CATEGORIA: Record<string, NombreIconoSitio> = {
  Tributos: 'inmueble',
  'Tránsito': 'vehiculo',
  Obras: 'obras',
  'Ciudadanía': 'consultas',
};

/** Icono decorativo de un contenido: por clave, si no por categoría, si no uno genérico (contenidos creados desde el panel). */
export function iconoDeContenido(clave: string, categoria: string | null | undefined): NombreIconoSitio {
  return POR_CLAVE[clave] ?? POR_CATEGORIA[categoria?.trim() ?? ''] ?? 'generico';
}
