import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import { PERMISOS } from '../../../core/auth/permisos';
import { mensajeDeError } from '../../../core/http/mensaje-de-error';
import { ContenidoAdmin } from '../../../shared/models/contenido-admin';
import { GuardarContenido } from '../../../shared/models/guardar-contenido';
import { claveDesdeTitulo } from './clave-desde-titulo';
import { ContenidosAdminService } from './contenidos-admin.service';
import { enlaceValido } from './enlace-valido';
import { GRUPOS_CONTENIDO } from './grupos-contenido';
import { RedesSocialesForm } from './redes-sociales-form';

const sinMarcado = (c: AbstractControl): ValidationErrors | null => (/[<>]/.test(String(c.value ?? '')) ? { marcado: true } : null);
const enlaceOk = (c: AbstractControl): ValidationErrors | null => (enlaceValido(String(c.value ?? '')) ? null : { enlace: true });

@Component({
  selector: 'app-contenidos-page',
  imports: [ReactiveFormsModule, RedesSocialesForm],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Textos del sitio</h1>
    <p class="ayuda">Aquí se editan los textos que se muestran en el sitio público. Nada se borra: un texto se puede ocultar y volver a mostrar.</p>
    @if (mensaje()) { <p class="alerta alerta-ok" role="status">{{ mensaje() }}</p> }
    @if (error()) {
      <div class="alerta alerta-error" id="error-contenidos" role="alert" tabindex="-1">
        <p>{{ error() }}</p>
        @if (conflicto()) { <button type="button" class="btn btn-secundario" (click)="cargar()">Recargar la lista (lo que escribió se conserva)</button> }
      </div>
    }
    @if (!puedeEscribir()) { <p class="ayuda">Puede ver los textos, pero no tiene permiso para modificarlos.</p> }

    @if (cargando()) {
      <p role="status">Cargando...</p>
    } @else {
      @for (g of grupos; track g.valor) {
        <section [attr.aria-labelledby]="'t-' + g.valor">
          <h2 [id]="'t-' + g.valor">{{ g.titulo }}</h2>
          @if (delGrupo(g.valor).length === 0) {
            <p>No hay textos en este grupo.</p>
          } @else {
            <ul class="lista-contenidos">
              @for (c of delGrupo(g.valor); track c.id) {
                <li class="item-contenido">
                  <div class="item-texto">
                    <strong>{{ c.titulo }}</strong>
                    @if (c.categoria) { <span class="ayuda"> · {{ c.categoria }}</span> }
                    <p class="ayuda">
                      {{ c.visible ? 'Visible' : 'Oculto' }}
                      @if (c.pendienteConfirmacion) { · Pendiente de confirmación municipal }
                      · Orden {{ c.orden }}
                    </p>
                  </div>
                  @if (puedeEscribir()) {
                    <div class="acciones acciones-compactas">
                      <button type="button" class="btn btn-secundario" (click)="editar(c)" [attr.aria-label]="'Editar ' + c.titulo">Editar</button>
                      <button type="button" class="btn btn-secundario" (click)="alternarVisibilidad(c)" [disabled]="guardando()"
                        [attr.aria-label]="(c.visible ? 'Ocultar ' : 'Mostrar ') + c.titulo">{{ c.visible ? 'Ocultar' : 'Mostrar' }}</button>
                    </div>
                  }
                </li>
              }
            </ul>
          }
        </section>
      }
    }

    @if (puedeEscribir()) {
      <section aria-labelledby="t-form">
        <h2 id="t-form">{{ editando() ? 'Editar texto' : 'Nuevo texto' }}</h2>
        <form [formGroup]="form" (ngSubmit)="guardar()" novalidate>
          @if (editando()) {
            <p class="ayuda">Grupo: {{ tituloGrupo(editando()!.grupo) }}</p>
          } @else {
            <div class="campo">
              <label for="c-grupo">Grupo</label>
              <select id="c-grupo" formControlName="grupo">
                @for (g of grupos; track g.valor) { <option [value]="g.valor">{{ g.titulo }}</option> }
              </select>
              <p class="ayuda">{{ ayudaGrupo() }}</p>
            </div>
          }
          <div class="campo">
            <label for="c-titulo">Título</label>
            <input id="c-titulo" type="text" formControlName="titulo" required maxlength="200" autocomplete="off"
              [attr.aria-invalid]="invalido('titulo')" [attr.aria-describedby]="invalido('titulo') ? 'c-titulo-error' : null" />
            @if (invalido('titulo')) { <p class="error-campo" id="c-titulo-error">{{ errorTitulo() }}</p> }
          </div>
          @if (esServicio()) {
            <div class="campo">
              <label for="c-categoria">Categoría (opcional)</label>
              <input id="c-categoria" type="text" formControlName="categoria" maxlength="100" autocomplete="off"
                [attr.aria-invalid]="invalido('categoria')" [attr.aria-describedby]="invalido('categoria') ? 'c-categoria-ayuda c-categoria-error' : 'c-categoria-ayuda'" />
              <p class="ayuda" id="c-categoria-ayuda">Sirve para agrupar servicios parecidos, por ejemplo "Trámites".</p>
              @if (invalido('categoria')) { <p class="error-campo" id="c-categoria-error">Hasta 100 caracteres, sin los signos &lt; ni &gt;.</p> }
            </div>
          }
          <div class="campo">
            <label for="c-texto">Texto</label>
            <textarea id="c-texto" rows="6" formControlName="texto"
              [attr.aria-invalid]="invalido('texto')" [attr.aria-describedby]="invalido('texto') ? 'c-texto-ayuda c-texto-error' : 'c-texto-ayuda'"></textarea>
            <p class="ayuda" id="c-texto-ayuda">Texto simple, sin formato. {{ restantes() }} caracteres disponibles.</p>
            @if (invalido('texto')) { <p class="error-campo" id="c-texto-error">{{ errorTexto() }}</p> }
          </div>
          <div class="campo">
            <label for="c-enlace">Enlace (opcional)</label>
            <input id="c-enlace" type="text" formControlName="enlace" autocomplete="off" inputmode="url"
              [attr.aria-invalid]="invalido('enlace')" [attr.aria-describedby]="invalido('enlace') ? 'c-enlace-ayuda c-enlace-error' : 'c-enlace-ayuda'" />
            <p class="ayuda" id="c-enlace-ayuda">Una página de este sitio (empieza con /) o una dirección completa que empiece con https://.</p>
            @if (invalido('enlace')) { <p class="error-campo" id="c-enlace-error">El enlace debe empezar con / o con https:// y no tener espacios.</p> }
          </div>
          <div class="campo">
            <label for="c-orden">Orden</label>
            <input id="c-orden" type="number" inputmode="numeric" step="1" formControlName="orden"
              [attr.aria-invalid]="invalido('orden')" [attr.aria-describedby]="'c-orden-ayuda'" />
            <p class="ayuda" id="c-orden-ayuda">Los números menores aparecen primero.</p>
            @if (invalido('orden')) { <p class="error-campo">Ingrese un número entero.</p> }
          </div>
          <div class="check">
            <input id="c-pendiente" type="checkbox" formControlName="pendienteConfirmacion" />
            <label for="c-pendiente">Pendiente de confirmación municipal</label>
          </div>
          <p class="ayuda">Márquelo si el dato todavía no fue confirmado por la municipalidad.</p>
          <div class="check">
            <input id="c-visible" type="checkbox" formControlName="visible" />
            <label for="c-visible">Visible en el sitio público</label>
          </div>
          <div class="acciones acciones-compactas">
            <button type="submit" class="btn btn-primario" [disabled]="guardando()">{{ guardando() ? 'Guardando...' : editando() ? 'Guardar cambios' : 'Crear texto' }}</button>
            @if (editando()) { <button type="button" class="btn btn-secundario" (click)="cancelarEdicion()">Cancelar edición</button> }
          </div>
        </form>
      </section>
    }

    <app-redes-sociales-form [puedeEscribir]="puedeEscribir()" />
  `,
  styles: `
    .lista-contenidos { list-style: none; margin: 0; padding: 0; display: grid; gap: 0.75rem; }
    .item-contenido { display: flex; flex-wrap: wrap; gap: 0.5rem 1rem; justify-content: space-between; align-items: center; padding: 0.75rem 0; border-bottom: 1px solid var(--color-borde, #d0d5dd); }
    .item-texto { min-width: 0; flex: 1 1 14rem; overflow-wrap: anywhere; }
    .item-texto p { margin: 0.25rem 0 0; }
    textarea { width: 100%; max-width: 100%; box-sizing: border-box; }
  `,
})
export class ContenidosPage implements OnInit {
  private readonly servicio = inject(ContenidosAdminService);
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly grupos = GRUPOS_CONTENIDO;
  protected readonly items = signal<ContenidoAdmin[]>([]);
  protected readonly cargando = signal(false);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly conflicto = signal(false);
  protected readonly mensaje = signal<string | null>(null);
  protected readonly editando = signal<ContenidoAdmin | null>(null);

  protected readonly puedeEscribir = computed(() => this.auth.tienePermiso(PERMISOS.contenidosEscribir));

  protected readonly form = this.fb.group({
    grupo: 'servicio',
    categoria: ['', [Validators.maxLength(100), sinMarcado]],
    titulo: ['', [Validators.required, Validators.maxLength(200), sinMarcado]],
    texto: ['', [Validators.maxLength(4000), sinMarcado]],
    enlace: ['', [Validators.maxLength(500), enlaceOk]],
    orden: [0, [Validators.pattern(/^-?\d+$/)]],
    pendienteConfirmacion: false,
    visible: true,
  });

  private readonly grupoSel = toSignal(this.form.controls.grupo.valueChanges, { initialValue: 'servicio' });
  private readonly textoSel = toSignal(this.form.controls.texto.valueChanges, { initialValue: '' });
  protected readonly esServicio = computed(() => (this.editando()?.grupo ?? this.grupoSel()) === 'servicio');
  protected readonly ayudaGrupo = computed(() => this.grupos.find((g) => g.valor === this.grupoSel())?.ayuda ?? '');
  protected readonly restantes = computed(() => 4000 - this.textoSel().length);

  ngOnInit(): void {
    this.cargar();
  }

  protected delGrupo(grupo: string): ContenidoAdmin[] {
    return this.items().filter((c) => c.grupo === grupo);
  }

  protected tituloGrupo(grupo: string): string {
    return this.grupos.find((g) => g.valor === grupo)?.titulo ?? grupo;
  }

  protected invalido(c: 'titulo' | 'categoria' | 'texto' | 'enlace' | 'orden'): boolean {
    const x = this.form.controls[c];
    return x.invalid && (x.touched || x.dirty);
  }

  protected errorTitulo(): string {
    const e = this.form.controls.titulo.errors;
    if (e?.['required']) return 'Ingrese el título.';
    if (e?.['maxlength']) return 'El título admite hasta 200 caracteres.';
    return 'El título no puede contener los signos < ni >.';
  }

  protected errorTexto(): string {
    return this.form.controls.texto.errors?.['maxlength']
      ? 'El texto admite hasta 4000 caracteres.'
      : 'El texto no puede contener los signos < ni >.';
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.limpiarAvisos();
    this.servicio.listar().subscribe({
      next: (l) => {
        this.items.set([...l].sort((a, b) => a.orden - b.orden || a.titulo.localeCompare(b.titulo, 'es')));
        // Si estaba editando, se renueva el token pero se mantiene lo escrito en el formulario.
        this.editando.update((ed) => (ed ? (l.find((x) => x.id === ed.id) ?? ed) : null));
        this.cargando.set(false);
      },
      error: (e) => { this.cargando.set(false); this.fallo(e); },
    });
  }

  protected editar(c: ContenidoAdmin): void {
    this.editando.set(c);
    this.form.reset({
      grupo: c.grupo, categoria: c.categoria ?? '', titulo: c.titulo, texto: c.texto, enlace: c.enlace ?? '',
      orden: c.orden, pendienteConfirmacion: c.pendienteConfirmacion, visible: c.visible,
    });
    this.limpiarAvisos();
    document.getElementById('c-titulo')?.focus();
  }

  protected cancelarEdicion(): void {
    this.editando.set(null);
    this.form.reset({ grupo: 'servicio', categoria: '', titulo: '', texto: '', enlace: '', orden: 0, pendienteConfirmacion: false, visible: true });
  }

  protected guardar(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      setTimeout(() => (document.querySelector('form .ng-invalid') as HTMLElement | null)?.focus());
      return;
    }
    const v = this.form.getRawValue();
    const actual = this.editando();
    const grupo = actual?.grupo ?? v.grupo;
    const body: GuardarContenido = {
      categoria: grupo === 'servicio' ? v.categoria.trim() || null : null,
      titulo: v.titulo.trim(),
      texto: v.texto.trim() || null,
      enlace: v.enlace.trim() || null,
      pendienteConfirmacion: v.pendienteConfirmacion,
      orden: Number(v.orden) || 0,
      visible: v.visible,
    };
    if (actual) {
      body.versionEsperada = actual.tokenConcurrencia;
    } else {
      body.clave = claveDesdeTitulo(v.titulo);
      body.grupo = v.grupo;
      if (!body.clave) {
        this.error.set('El título debe tener al menos una letra o un número.');
        return;
      }
    }
    this.guardando.set(true);
    this.limpiarAvisos();
    const llamada = actual ? this.servicio.actualizar(actual.id, body) : this.servicio.crear(body);
    llamada.subscribe({
      next: () => {
        this.guardando.set(false);
        this.cancelarEdicion();
        this.cargar();
        this.mensaje.set(actual ? 'Texto actualizado.' : 'Texto creado.');
      },
      // El formulario no se toca: lo escrito se conserva ante 409, 403 o 400.
      error: (e) => { this.guardando.set(false); this.fallo(e, !!actual); },
    });
  }

  protected alternarVisibilidad(c: ContenidoAdmin): void {
    this.guardando.set(true);
    this.limpiarAvisos();
    this.servicio.cambiarVisibilidad(c.id, !c.visible, c.tokenConcurrencia).subscribe({
      next: () => {
        this.guardando.set(false);
        this.cargar();
        this.mensaje.set(c.visible ? 'Texto oculto.' : 'Texto visible.');
      },
      error: (e) => { this.guardando.set(false); this.fallo(e, true); },
    });
  }

  private limpiarAvisos(): void {
    this.error.set(null);
    this.conflicto.set(false);
    this.mensaje.set(null);
  }

  private fallo(e: unknown, edicion = false): void {
    const es409 = (e as { status?: number })?.status === 409;
    if (es409 && !edicion) {
      this.error.set('Ya existe un texto con un título igual o muy parecido. Cambie un poco el título.');
    } else if (es409) {
      this.error.set('Otra persona modificó este texto antes que usted. Recargue la lista para ver la versión vigente; lo que escribió se conserva y podrá guardarlo de nuevo.');
    } else {
      this.error.set(mensajeDeError(e));
    }
    this.conflicto.set(es409 && edicion);
    setTimeout(() => document.getElementById('error-contenidos')?.focus());
  }
}
