import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, filter, finalize, of, switchMap, take, tap } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { codigoDeError, mensajeDeError } from '../../../core/http/mensaje-de-error';
import { ArchivoSubido } from '../../../shared/models/archivo-subido';
import { etiquetaEstado } from '../../../shared/models/estado-publicacion';
import { Modulo } from '../../../shared/models/modulo';
import { PublicacionDetalle } from '../../../shared/models/publicacion-detalle';
import { VistaPreviaCsv } from '../../../shared/models/vista-previa-csv';
import { FechaPyPipe } from '../../../shared/pipes/fecha-py.pipe';
import { VistaPreviaCsvTabla } from '../../../shared/ui/vista-previa-csv-tabla';
import { TIPOS_PERIODO, maximoNumeroPeriodo, validarPeriodo } from '../../../shared/util/periodo';
import { ModulosAdminService } from '../modulos/modulos-admin.service';
import { AccionesDisponibles, accionesDisponibles } from './acciones-disponibles';
import { ArchivoEnFormulario } from './archivo-en-formulario';
import { ArchivosAdminService, TOPE_BYTES } from './archivos-admin.service';
import { ProgresoPublicarAhora } from './progreso-publicar-ahora';
import { ProgresoSubida } from './progreso-subida';
import { aEnteroONulo, construirRequest } from './publicacion-formulario';
import { AccionTransicion, PublicacionesAdminService } from './publicaciones-admin.service';

const ETIQUETA_PASO = { 'enviar-revision': 'enviar a revisión', aprobar: 'aprobar', publicar: 'publicar' } as const;
const EXTENSIONES = ['pdf', 'csv', 'xls', 'xlsx', 'png', 'jpg', 'jpeg', 'pptx', 'mp4', 'svg'];
const SIN_ACCIONES = accionesDisponibles(null, false, () => false);

@Component({
  selector: 'app-publicacion-form-page',
  imports: [ReactiveFormsModule, FechaPyPipe, VistaPreviaCsvTabla],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './publicacion-form-page.html',
})
export class PublicacionFormPage implements OnInit {
  private readonly servicio = inject(PublicacionesAdminService);
  private readonly archivosServicio = inject(ArchivosAdminService);
  private readonly modulosServicio = inject(ModulosAdminService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  /** Parámetro de ruta; sin valor = ficha nueva. */
  readonly id = input<string>();

  protected readonly tiposPeriodo = TIPOS_PERIODO;
  protected readonly etiquetaEstado = etiquetaEstado;
  protected readonly extensionesAceptadas = EXTENSIONES.map((e) => '.' + e).join(',');

  protected readonly detalle = signal<PublicacionDetalle | null>(null);
  protected readonly modulos = signal<Modulo[]>([]);
  protected readonly modulosSel = signal<string[]>([]);
  protected readonly archivos = signal<ArchivoEnFormulario[]>([]);
  protected readonly cargando = signal(false);
  protected readonly ocupado = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly conflicto = signal(false);
  protected readonly mensaje = signal<string | null>(null);
  protected readonly estadoPublicarAhora = signal<string | null>(null);
  protected readonly confirmarRetiro = signal(false);

  // Carga de archivos
  protected readonly progresoSubida = signal<number | null>(null);
  protected readonly subiendo = signal(false);
  protected readonly archivoElegido = signal<File | null>(null);
  protected readonly vistaPrevia = signal<VistaPreviaCsv | null>(null);
  protected readonly vistaPreviaDe = signal<string | null>(null);
  protected readonly errorVistaPrevia = signal<string | null>(null);

  protected readonly form = this.fb.group({
    titulo: ['', [Validators.required]],
    resumen: '',
    referencia: '',
    procedencia: '',
    tipoDocumento: '',
    dependencia: '',
    fechaDocumento: '',
    tipoPeriodo: '',
    anioPeriodo: '' as string | number,
    numeroPeriodo: '' as string | number,
    motivo: '',
  });
  protected readonly subida = this.fb.group({ codificacion: '', confirmarWin: false });

  protected readonly esNueva = computed(() => !this.id());
  protected readonly acciones = computed<AccionesDisponibles>(() => {
    const d = this.detalle();
    if (this.esNueva()) return accionesDisponibles(null, true, (p) => this.auth.tienePermiso(p));
    return d ? accionesDisponibles(d.estado, d.activo, (p) => this.auth.tienePermiso(p)) : SIN_ACCIONES;
  });
  protected readonly editable = computed(() => this.acciones().guardar);
  protected readonly pendientesRevision = computed(() => this.archivos().filter((a) => a.codificacion === 'windows-1252' && !a.revisado));
  /** La lista en pantalla difiere de la que está guardada en el servidor. */
  protected readonly adjuntosSinGuardar = computed(() => {
    const guardados = [...(this.detalle()?.archivos ?? [])].sort((a, b) => a.orden - b.orden).map((a) => [a.archivoId, (a.etiqueta ?? '').trim()]);
    return JSON.stringify(guardados) !== JSON.stringify(this.archivos().map((a) => [a.archivoId, a.etiqueta.trim()]));
  });

  ngOnInit(): void {
    this.modulosServicio.listar(false).subscribe({
      next: (m) => {
        this.modulos.set(m);
        if (this.esNueva() && this.modulosSel().length === 0) {
          const noms = m.find((x) => x.slug === 'nominas');
          if (noms) this.modulosSel.set([noms.id]);
        }
      },
      error: () => this.modulos.set([]),
    });
    const id = this.id();
    if (id) this.cargar(id, true);
  }

  // ---- Carga y estado ----

  private cargar(id: string, rellenar: boolean): void {
    this.cargando.set(true);
    this.servicio.obtener(id).subscribe({
      next: (d) => { this.aplicarDetalle(d, rellenar); this.cargando.set(false); },
      error: (e) => { this.cargando.set(false); this.fallo(e); },
    });
  }

  private aplicarDetalle(d: PublicacionDetalle, rellenar: boolean): void {
    this.detalle.set(d);
    if (rellenar) {
      this.form.patchValue({
        titulo: d.titulo, resumen: d.resumen ?? '', referencia: d.referencia ?? '', procedencia: d.procedencia ?? '', tipoDocumento: d.tipoDocumento ?? '',
        dependencia: d.dependencia ?? '', fechaDocumento: d.fechaDocumento ?? '', tipoPeriodo: d.tipoPeriodo ?? '',
        anioPeriodo: d.anioPeriodo ?? '', numeroPeriodo: d.numeroPeriodo ?? '',
      });
      this.modulosSel.set(d.modulos.map((m) => m.id));
      this.archivos.set(
        [...d.archivos].sort((a, b) => a.orden - b.orden).map((a) => ({
          archivoId: a.archivoId, nombre: a.nombreEnPublicacion, tipoValidado: a.tipoValidado, tamanoBytes: a.tamanoBytes, etiqueta: a.etiqueta ?? '',
          codificacion: null, revisado: true,
        })),
      );
    }
    if (this.editable()) this.form.enable({ emitEvent: false });
    else this.form.disable({ emitEvent: false });
  }

  /** Tras un 409: trae la versión vigente (token y estado) sin pisar lo que el usuario escribió. */
  protected recargarConservando(): void {
    const id = this.id();
    if (!id) return;
    this.limpiarAvisos();
    this.ocupado.set(true);
    this.servicio.obtener(id).subscribe({
      next: (d) => {
        this.ocupado.set(false);
        this.aplicarDetalle(d, false);
        this.mensaje.set('Se actualizó la ficha con la versión vigente. Lo que escribió sigue en el formulario: revíselo y guarde de nuevo.');
      },
      error: (e) => {
        this.ocupado.set(false);
        this.fallo(e);
      },
    });
  }

  // ---- Formulario ----

  protected invalido(c: 'titulo'): boolean {
    const x = this.form.controls[c];
    return x.invalid && (x.touched || x.dirty);
  }

  protected errorPeriodo(): string | null {
    const v = this.form.getRawValue();
    return validarPeriodo(v.tipoPeriodo || null, aEnteroONulo(v.anioPeriodo), aEnteroONulo(v.numeroPeriodo));
  }

  protected avisoPeriodo(): string | null {
    const v = this.form.getRawValue();
    const faltan: string[] = [];
    if (aEnteroONulo(v.anioPeriodo) === null) faltan.push('el año');
    if (aEnteroONulo(v.numeroPeriodo) === null) faltan.push('el número de período');
    if (faltan.length === 0) return null;
    return `No se indicó ${faltan.join(' ni ')}. Se guardará vacío y se mostrará como "no informado". El año no se completa solo a partir de la fecha del documento.`;
  }

  protected maximoPeriodo(): number | null {
    return maximoNumeroPeriodo(this.form.getRawValue().tipoPeriodo || null);
  }

  protected alternarModulo(id: string, marcado: boolean): void {
    this.modulosSel.update((l) => (marcado ? [...new Set([...l, id])] : l.filter((x) => x !== id)));
  }

  protected tamano(bytes: number): string {
    return bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} KB` : `${(bytes / 1024 / 1024).toFixed(1).replace('.', ',')} MB`;
  }

  // ---- Archivos ----

  protected elegirArchivo(ev: Event): void {
    const f = (ev.target as HTMLInputElement).files?.[0] ?? null;
    this.archivoElegido.set(f);
    this.error.set(null);
    this.subida.reset({ codificacion: '', confirmarWin: false });
  }

  protected esCsvElegido(): boolean {
    return this.archivoElegido()?.name.toLowerCase().endsWith('.csv') ?? false;
  }

  protected descartarElegido(entrada: HTMLInputElement): void {
    entrada.value = '';
    this.archivoElegido.set(null);
    this.error.set(null);
    this.subida.reset({ codificacion: '', confirmarWin: false });
  }

  protected subirArchivo(): void {
    const f = this.archivoElegido();
    if (!f) { this.fallo(null, 'Elija un archivo para subir.'); return; }
    this.prepararSubida(f)?.subscribe({ error: (e) => this.falloSubida(e) });
  }

  /** Valida y arma la carga; emite una vez, con el archivo ya adjuntado. Devuelve null (con el error a la vista) si no se puede subir. */
  private prepararSubida(f: File): Observable<ProgresoSubida> | null {
    const ext = f.name.split('.').pop()?.toLowerCase() ?? '';
    if (!EXTENSIONES.includes(ext)) { this.fallo(null, 'Tipo de archivo no permitido. Se aceptan PDF, CSV, XLS, XLSX, PNG, JPG, PPTX, MP4 y SVG.'); return null; }
    if (f.size > TOPE_BYTES) { this.fallo(null, 'El archivo supera el máximo de 200 MB.'); return null; }
    const win = this.subida.getRawValue().codificacion === 'windows-1252' && ext === 'csv';
    if (win && !this.subida.getRawValue().confirmarWin) { this.fallo(null, 'Confirme que el archivo está en Windows-1252 para poder subirlo.'); return null; }
    this.limpiarAvisos();
    this.subiendo.set(true);
    this.progresoSubida.set(0);
    return this.archivosServicio
      .subir(f, ext === 'csv' ? { codificacion: this.subida.getRawValue().codificacion || null, confirmarCodificacion: win } : {})
      .pipe(
        tap((p) => this.progresoSubida.set(p.porcentaje)),
        filter((p) => p.archivo !== null),
        take(1),
        tap((p) => this.adjuntar(p.archivo!)),
        finalize(() => { this.subiendo.set(false); this.progresoSubida.set(null); }),
      );
  }

  private adjuntar(a: ArchivoSubido): void {
    this.archivos.update((l) => [...l, { archivoId: a.id, nombre: a.nombreOriginal, tipoValidado: a.tipoValidado, tamanoBytes: a.tamanoBytes, etiqueta: '', codificacion: a.codificacion, revisado: a.codificacion !== 'windows-1252' }]);
    this.archivoElegido.set(null);
    this.subida.reset({ codificacion: '', confirmarWin: false });
    this.mensaje.set(`Archivo "${a.nombreOriginal}" subido.`);
    if (a.tipoValidado === 'csv') this.verVistaPrevia(a.id);
  }

  private falloSubida(e: unknown): void {
    if (codigoDeError(e) === 'codificacion_no_confirmada') {
      this.subida.patchValue({ codificacion: 'windows-1252', confirmarWin: false });
    }
    this.fallo(e, undefined, 'No se subió el archivo.');
  }

  /** Antes de guardar: sube el archivo elegido. Si la subida falla o falta un dato, no continúa. */
  private conArchivoSubido(continuar: () => void): void {
    const f = this.archivoElegido();
    if (!f) { continuar(); return; }
    this.prepararSubida(f)?.subscribe({
      next: () => { if (this.validar()) continuar(); },
      error: (e) => this.falloSubida(e),
    });
  }

  /** En estados no editables no se puede guardar: avanzar el flujo perdería lo adjuntado. */
  private bloqueadoPorArchivoSinGuardar(): boolean {
    if (this.editable() || (!this.archivoElegido() && !this.adjuntosSinGuardar())) return false;
    this.fallo(null, 'Hay un archivo o cambios en los adjuntos sin guardar y la ficha ya no se puede editar. Recargue la página para ver lo que está guardado antes de continuar.');
    return true;
  }

  protected verVistaPrevia(archivoId: string): void {
    this.errorVistaPrevia.set(null);
    this.vistaPreviaDe.set(archivoId);
    this.vistaPrevia.set(null);
    this.archivosServicio.vistaPrevia(archivoId).subscribe({
      next: (v) => this.vistaPrevia.set(v),
      error: (e) => this.errorVistaPrevia.set(mensajeDeError(e, 'No se pudo generar la vista previa.')),
    });
  }

  protected marcarRevisado(archivoId: string, valor: boolean): void {
    this.archivos.update((l) => l.map((a) => (a.archivoId === archivoId ? { ...a, revisado: valor } : a)));
  }

  protected etiquetar(archivoId: string, etiqueta: string): void {
    this.archivos.update((l) => l.map((a) => (a.archivoId === archivoId ? { ...a, etiqueta } : a)));
  }

  protected mover(i: number, delta: number): void {
    this.archivos.update((l) => {
      const j = i + delta;
      if (j < 0 || j >= l.length) return l;
      const c = [...l];
      [c[i], c[j]] = [c[j], c[i]];
      return c;
    });
  }

  protected quitar(archivoId: string): void {
    this.archivos.update((l) => l.filter((a) => a.archivoId !== archivoId));
    if (this.vistaPreviaDe() === archivoId) { this.vistaPrevia.set(null); this.vistaPreviaDe.set(null); }
  }

  protected urlDescarga(archivoId: string): string | null {
    const d = this.detalle();
    return d ? this.archivosServicio.urlDescarga(d.id, archivoId) : null;
  }

  // ---- Acciones ----

  /** Valida el formulario. Devuelve false (y enfoca el primer problema) si no se puede continuar. */
  private validar(): boolean {
    this.form.markAllAsTouched();
    const msg = this.errorPeriodo() ?? (this.pendientesRevision().length ? 'Confirme que revisó la vista previa de los CSV en Windows-1252.' : null);
    if (this.form.controls.titulo.invalid || msg) {
      if (msg) this.fallo(null, msg);
      else setTimeout(() => document.getElementById('p-titulo')?.focus());
      return false;
    }
    return true;
  }

  private guardarObs(): Observable<PublicacionDetalle> {
    const v = this.form.getRawValue();
    const d = this.detalle();
    const body = construirRequest({ ...v, modulosIds: this.modulosSel(), archivos: this.archivos().map((a, i) => ({ archivoId: a.archivoId, orden: i + 1, etiqueta: a.etiqueta })) }, d ? d.tokenConcurrencia : null);
    return d ? this.servicio.actualizar(d.id, body) : this.servicio.crear(body);
  }

  protected guardar(): void {
    if (this.ocupado() || this.subiendo() || !this.editable() || !this.validar()) return;
    this.conArchivoSubido(() => this.guardarFicha());
  }

  private guardarFicha(): void {
    this.iniciar();
    const eraNueva = this.esNueva();
    this.guardarObs().subscribe({
      next: (d) => {
        this.ocupado.set(false);
        this.form.markAsPristine();
        this.aplicarDetalle(d, false);
        this.mensaje.set('Cambios guardados.');
        if (eraNueva) void this.router.navigate(['/admin/publicaciones', d.id], { replaceUrl: true });
      },
      error: (e) => { this.ocupado.set(false); this.fallo(e); },
    });
  }

  protected transicion(accion: AccionTransicion, texto: string): void {
    const d = this.detalle();
    if (!d || this.subiendo()) return;
    if ((accion === 'aprobar' || accion === 'publicar') && this.bloqueadoPorArchivoSinGuardar()) return;
    this.iniciar();
    const motivo = accion === 'rechazar' ? this.form.getRawValue().motivo : undefined;
    this.servicio.transicionar(d.id, accion, d.tokenConcurrencia, motivo).subscribe({
      next: (n) => { this.ocupado.set(false); this.confirmarRetiro.set(false); this.aplicarDetalle(n, false); this.mensaje.set(texto); },
      error: (e) => { this.ocupado.set(false); this.confirmarRetiro.set(false); this.fallo(e); },
    });
  }

  protected enviar(): void {
    // Si hay cambios sin guardar, primero se guardan para no enviar una versión vieja.
    if (this.ocupado() || this.subiendo()) return;
    if (this.editable()) {
      if (!this.validar()) return;
      this.conArchivoSubido(() => {
        this.iniciar();
        this.guardarObs().subscribe({
          next: (d) => { this.aplicarDetalle(d, false); this.ocupado.set(false); this.transicion('enviar-revision', 'Enviada a revisión.'); },
          error: (e) => { this.ocupado.set(false); this.fallo(e); },
        });
      });
    } else {
      this.transicion('enviar-revision', 'Enviada a revisión.');
    }
  }

  protected nuevaVersion(): void {
    const d = this.detalle();
    if (!d) return;
    this.iniciar();
    this.servicio.nuevaVersion(d.id, d.tokenConcurrencia).subscribe({
      next: (n) => { this.ocupado.set(false); this.aplicarDetalle(n, false); this.mensaje.set('Se creó una nueva versión en borrador. La versión publicada sigue visible.'); },
      error: (e) => { this.ocupado.set(false); this.fallo(e); },
    });
  }

  /** Flujo corto: guarda si hace falta y encadena enviar -> aprobar -> publicar. */
  protected publicarAhora(): void {
    if (this.ocupado() || this.subiendo() || this.bloqueadoPorArchivoSinGuardar() || !this.validar()) return;
    this.conArchivoSubido(() => this.encadenarPublicacion());
  }

  private encadenarPublicacion(): void {
    this.iniciar();
    const d = this.detalle();
    const guardarAntes = this.esNueva() || this.editable();
    const base$: Observable<PublicacionDetalle> = guardarAntes ? this.guardarObs() : of(d!);
    const eraNueva = this.esNueva();
    base$
      .pipe(switchMap((det) => { this.aplicarDetalle(det, false); return this.servicio.publicarAhora(det); }))
      .subscribe({
        next: (p) => this.alProgreso(p, eraNueva),
        error: (e) => { this.ocupado.set(false); this.fallo(e); },
      });
  }

  private alProgreso(p: ProgresoPublicarAhora, eraNueva: boolean): void {
    this.aplicarDetalle(p.detalle, false);
    if (p.fase === 'en-curso') {
      this.estadoPublicarAhora.set(`Paso en curso: ${ETIQUETA_PASO[p.paso!]}...`);
    } else if (p.fase === 'listo') {
      this.ocupado.set(false);
      this.estadoPublicarAhora.set(null);
      this.mensaje.set('La publicación quedó publicada.');
      if (eraNueva) void this.router.navigate(['/admin/publicaciones', p.detalle.id], { replaceUrl: true });
    } else {
      this.ocupado.set(false);
      this.estadoPublicarAhora.set(null);
      const donde = `No se pudo ${p.paso ? ETIQUETA_PASO[p.paso] : 'continuar'}. La publicación quedó en estado "${etiquetaEstado(p.detalle.estado)}".`;
      this.fallo(p.error, undefined, donde);
      if (eraNueva) void this.router.navigate(['/admin/publicaciones', p.detalle.id], { replaceUrl: true });
    }
  }

  protected pedirRetiro(): void { this.confirmarRetiro.set(true); }
  protected cancelarRetiro(): void { this.confirmarRetiro.set(false); }

  // ---- Avisos ----

  private iniciar(): void {
    this.limpiarAvisos();
    this.ocupado.set(true);
  }

  private limpiarAvisos(): void {
    this.error.set(null);
    this.conflicto.set(false);
    this.mensaje.set(null);
    this.estadoPublicarAhora.set(null);
  }

  private fallo(e: unknown, texto?: string, prefijo?: string): void {
    const base = texto ?? mensajeDeError(e);
    this.error.set(prefijo ? `${prefijo} ${base}` : base);
    this.conflicto.set(e instanceof HttpErrorResponse && e.status === 409);
    setTimeout(() => document.getElementById('error-publicacion')?.focus());
  }
}
