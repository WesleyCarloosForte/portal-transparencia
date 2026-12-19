import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { permissionGuard } from './core/auth/permission.guard';
import { PERMISOS } from './core/auth/permisos';

const TITULO = 'Portal de Transparencia - Puerto Adela';

export const routes: Routes = [
  {
    path: 'admin/ingresar',
    title: `Ingresar - ${TITULO}`,
    loadComponent: () => import('./features/admin/ingresar/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'admin',
    canActivate: [authGuard],
    loadComponent: () => import('./features/admin/layout/admin-layout').then((m) => m.AdminLayout),
    children: [
      { path: '', pathMatch: 'full', title: `Administración - ${TITULO}`, loadComponent: () => import('./features/admin/inicio/admin-inicio-page').then((m) => m.AdminInicioPage) },
      { path: 'mfa', title: `Verificación en dos pasos - ${TITULO}`, loadComponent: () => import('./features/admin/mfa/mfa-page').then((m) => m.MfaPage) },
      {
        path: 'modulos',
        title: `Módulos - ${TITULO}`,
        canActivate: [permissionGuard(PERMISOS.modulosLeer)],
        loadComponent: () => import('./features/admin/modulos/modulos-page').then((m) => m.ModulosPage),
      },
      {
        path: 'contenidos',
        title: `Textos del sitio - ${TITULO}`,
        canActivate: [permissionGuard(PERMISOS.contenidosLeer)],
        loadComponent: () => import('./features/admin/contenidos/contenidos-page').then((m) => m.ContenidosPage),
      },
      {
        path: 'publicaciones',
        title: `Publicaciones - ${TITULO}`,
        canActivate: [permissionGuard(PERMISOS.publicacionesLeer)],
        loadComponent: () => import('./features/admin/publicaciones/publicaciones-lista-page').then((m) => m.PublicacionesListaPage),
      },
      {
        path: 'publicaciones/nueva',
        title: `Nueva publicación - ${TITULO}`,
        canActivate: [permissionGuard(PERMISOS.publicacionesEscribir)],
        loadComponent: () => import('./features/admin/publicaciones/publicacion-form-page').then((m) => m.PublicacionFormPage),
      },
      {
        path: 'publicaciones/:id',
        title: `Publicación - ${TITULO}`,
        canActivate: [permissionGuard(PERMISOS.publicacionesLeer)],
        loadComponent: () => import('./features/admin/publicaciones/publicacion-form-page').then((m) => m.PublicacionFormPage),
      },
      {
        path: 'usuarios',
        title: `Usuarios - ${TITULO}`,
        canActivate: [permissionGuard(PERMISOS.usuarios)],
        loadComponent: () => import('./features/admin/usuarios/usuarios-page').then((m) => m.UsuariosPage),
      },
      {
        path: 'auditoria',
        title: `Auditoría - ${TITULO}`,
        canActivate: [permissionGuard(PERMISOS.auditoria)],
        loadComponent: () => import('./features/admin/auditoria/auditoria-page').then((m) => m.AuditoriaPage),
      },
      { path: 'acceso-denegado', title: `Acceso denegado - ${TITULO}`, loadComponent: () => import('./features/admin/acceso-denegado/acceso-denegado-page').then((m) => m.AccesoDenegadoPage) },
    ],
  },
  {
    path: '',
    loadComponent: () => import('./shared/ui/layout-publico').then((m) => m.LayoutPublico),
    children: [
    { path: '', title: TITULO, loadComponent: () => import('./features/home/home-page').then((m) => m.HomePage) },
    {
      path: 'nominas',
      title: `Nóminas - ${TITULO}`,
      data: { slug: 'nominas', titulo: 'Nóminas' },
      loadComponent: () => import('./features/publico/listado-publico-page').then((m) => m.ListadoPublicoPage),
    },
    {
      path: 'noticias',
      title: `Noticias - ${TITULO}`,
      loadComponent: () => import('./features/noticias/noticias-page').then((m) => m.NoticiasPage),
    },
    // La sección de noticias vive en /noticias; debe ir antes de transparencia/:slug.
    { path: 'transparencia/noticias-y-actividades', pathMatch: 'full', redirectTo: 'noticias' },
    {
      path: 'transparencia',
      pathMatch: 'full',
      title: `Transparencia - ${TITULO}`,
      loadComponent: () => import('./features/publico/listado-publico-page').then((m) => m.ListadoPublicoPage),
    },
    {
      path: 'transparencia/:slug',
      title: `Transparencia - ${TITULO}`,
      loadComponent: () => import('./features/publico/listado-publico-page').then((m) => m.ListadoPublicoPage),
    },
    { path: 'servicios', title: `Servicios - ${TITULO}`, loadComponent: () => import('./features/institucional/servicios-page').then((m) => m.ServiciosPage) },
    { path: 'autoridades', title: `Autoridades - ${TITULO}`, loadComponent: () => import('./features/institucional/autoridades-page').then((m) => m.AutoridadesPage) },
    { path: 'ciudad', title: `La ciudad - ${TITULO}`, loadComponent: () => import('./features/institucional/ciudad-page').then((m) => m.CiudadPage) },
    { path: 'contacto', title: `Contacto - ${TITULO}`, loadComponent: () => import('./features/institucional/contacto-page').then((m) => m.ContactoPage) },
    {
      path: 'publicaciones/:slugId',
      title: `Publicación - ${TITULO}`,
      loadComponent: () => import('./features/publico/ficha-publica-page').then((m) => m.FichaPublicaPage),
    },
    { path: '**', title: `No encontrado - ${TITULO}`, loadComponent: () => import('./features/no-encontrado/no-encontrado-page').then((m) => m.NoEncontradoPage) },
    ],
  },
];
