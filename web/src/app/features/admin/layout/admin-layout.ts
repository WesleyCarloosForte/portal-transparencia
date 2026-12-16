import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { PERMISOS } from '../../../core/auth/permisos';

@Component({
  selector: 'app-admin-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="cabecera-admin">
      <p class="marca">Administración - Portal de Transparencia</p>
      <nav aria-label="Administración">
        <ul>
          <li><a routerLink="/admin" routerLinkActive="activo" [routerLinkActiveOptions]="{ exact: true }">Inicio</a></li>
          @if (auth.tienePermiso(permisos.publicacionesLeer)) {
            <li><a routerLink="/admin/publicaciones" routerLinkActive="activo">Publicaciones</a></li>
          }
          @if (auth.tienePermiso(permisos.modulosLeer)) {
            <li><a routerLink="/admin/modulos" routerLinkActive="activo">Módulos</a></li>
          }
          @if (auth.tienePermiso(permisos.contenidosLeer)) {
            <li><a routerLink="/admin/contenidos" routerLinkActive="activo">Textos del sitio</a></li>
          }
          @if (auth.tienePermiso(permisos.usuarios)) {
            <li><a routerLink="/admin/usuarios" routerLinkActive="activo">Usuarios</a></li>
          }
          @if (auth.tienePermiso(permisos.auditoria)) {
            <li><a routerLink="/admin/auditoria" routerLinkActive="activo">Auditoría</a></li>
          }
        </ul>
      </nav>
      <div class="sesion">
        <span>{{ auth.usuario()?.nombre }}</span>
        <button type="button" class="btn btn-secundario" (click)="salir()">Cerrar sesión</button>
      </div>
    </header>
    <main id="contenido" tabindex="-1" class="contenedor">
      <router-outlet />
    </main>
  `,
})
export class AdminLayout {
  protected readonly auth = inject(AuthService);
  protected readonly permisos = PERMISOS;
  private readonly router = inject(Router);

  protected salir(): void {
    this.auth.logout().subscribe({
      complete: () => void this.router.navigate(['/admin/ingresar']),
      error: () => {
        this.auth.limpiarSesion();
        void this.router.navigate(['/admin/ingresar']);
      },
    });
  }
}
