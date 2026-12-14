import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { permissionGuard } from './core/auth/permission.guard';
import { PERMISOS } from './core/auth/permisos';

const TITULO = 'Portal de Transparencia - Puerto Adela';

export const routes: Routes = [
  { path: '', title: TITULO, loadComponent: () => import('./features/home/home-page').then((m) => m.HomePage) },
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
  { path: '**', title: `No encontrado - ${TITULO}`, loadComponent: () => import('./features/no-encontrado/no-encontrado-page').then((m) => m.NoEncontradoPage) },
];
