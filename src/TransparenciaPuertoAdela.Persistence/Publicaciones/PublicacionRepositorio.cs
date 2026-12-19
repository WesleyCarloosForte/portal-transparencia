using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Contracts.Common;
using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Persistence.Comunes;
using TransparenciaPuertoAdela.Persistence.Funciones;

namespace TransparenciaPuertoAdela.Persistence.Publicaciones;

public sealed class PublicacionRepositorio(PortalDbContext db, TimeProvider reloj) : IPublicacionRepositorio
{
    private const int MaxTamano = 100;
    private const string EventoPublicada = EventosRevision.Publicada;

    public Task<Publicacion?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        db.Publicaciones
            .Include(p => p.Modulos).ThenInclude(m => m.Modulo)
            .Include(p => p.Archivos).ThenInclude(a => a.Archivo)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task AgregarAsync(Publicacion publicacion, AuditoriaEvento? auditoria, CancellationToken ct = default)
    {
        db.Publicaciones.Add(publicacion);
        MarcarExistentes(publicacion);
        await GuardarCambiosAsync(publicacion, auditoria is null ? [] : [auditoria], ct);
    }

    public Task GuardarAsync(Publicacion publicacion, AuditoriaEvento? auditoria, CancellationToken ct = default) =>
        GuardarConAuditoriasAsync(publicacion, auditoria is null ? [] : [auditoria], ct);

    public async Task GuardarConAuditoriasAsync(Publicacion publicacion, IReadOnlyList<AuditoriaEvento> auditorias, CancellationToken ct = default)
    {
        MarcarExistentes(publicacion);
        await GuardarCambiosAsync(publicacion, auditorias, ct);
    }

    private async Task GuardarCambiosAsync(
        Publicacion publicacion, IReadOnlyList<AuditoriaEvento> auditorias, CancellationToken ct)
    {
        foreach (var pendiente in publicacion.RevisionesPendientes)
        {
            if (pendiente.Snapshot is null)
            {
                // reemplazada: copia el contenido de la revision publicada de esa version.
                var origen = await db.PublicacionesRevisiones.AsNoTracking().FirstOrDefaultAsync(
                    r => r.PublicacionId == pendiente.PublicacionId && r.Evento == EventoPublicada && r.Version == pendiente.Version, ct)
                    ?? throw new InvalidOperationException(
                        $"No hay revision publicada de la version {pendiente.Version}; el historial es inconsistente.");
                pendiente.CompletarDesde(origen);
            }
        }

        db.PublicacionesRevisiones.AddRange(publicacion.RevisionesPendientes);
        AyudaPersistencia.AgregarAuditorias(db, reloj, auditorias);
        await AyudaPersistencia.GuardarAsync(db, ct);
        publicacion.LimpiarPendientes();
    }

    /// <summary>Modulos y archivos referenciados ya existen: que el grafo no intente insertarlos.</summary>
    private void MarcarExistentes(Publicacion p)
    {
        foreach (var m in p.Modulos.Where(m => m.Modulo is not null))
        {
            if (db.Entry(m.Modulo!).State == EntityState.Added)
            {
                db.Entry(m.Modulo!).State = EntityState.Unchanged;
            }
        }

        foreach (var a in p.Archivos.Where(a => a.Archivo is not null))
        {
            if (db.Entry(a.Archivo!).State == EntityState.Added)
            {
                db.Entry(a.Archivo!).State = EntityState.Unchanged;
            }
        }
    }

    public async Task<PagedResult<PublicacionResumenDto>> ListarAdminAsync(
        FiltroPublicacionesAdmin f, CancellationToken ct = default)
    {
        var pagina = Math.Max(1, f.Pagina);
        var tamano = Math.Clamp(f.Tamano, 1, MaxTamano);
        var q = db.Publicaciones.AsNoTracking().AsQueryable();
        if (f.SoloCreadoPor is { } dueno)
        {
            q = q.Where(p => p.CreadoPor == dueno);
        }

        if (!string.IsNullOrWhiteSpace(f.Estado) && TextosEstado.TryParsear(f.Estado, out var estado))
        {
            q = q.Where(p => p.Estado == estado);
        }

        if (f.ModuloId is { } moduloId)
        {
            q = q.Where(p => p.Modulos.Any(m => m.ModuloId == moduloId));
        }

        if (f.AnioPeriodo is { } anio)
        {
            q = q.Where(p => p.AnioPeriodo == anio);
        }

        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var patron = "%" + FuncionesBd.EscaparLike(f.Q.Trim()) + "%";
            q = q.Where(p => EF.Functions.Like(FuncionesBd.Normalizar(p.Titulo), FuncionesBd.Normalizar(patron), "\\"));
        }

        var total = await q.CountAsync(ct);
        var filas = await q.OrderByDescending(p => p.ActualizadoEnUtc).ThenBy(p => p.Id)
            .Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(ct);
        var items = filas.Select(p => new PublicacionResumenDto(
            p.Id, p.SlugId, p.Titulo, p.TipoDocumento, p.Dependencia, p.Estado.Texto(), p.VersionActual,
            p.VersionPublicada, p.TipoPeriodo, p.AnioPeriodo, p.NumeroPeriodo, p.PublicadoEnUtc, p.Activo,
            p.TokenConcurrencia, p.ActualizadoEnUtc)).ToList();
        return new PagedResult<PublicacionResumenDto>(items, total, pagina, tamano);
    }

    public async Task<PublicacionDetalleDto?> ObtenerDetalleAdminAsync(Guid id, CancellationToken ct = default)
    {
        var p = await db.Publicaciones.AsNoTracking()
            .Include(x => x.Modulos).ThenInclude(m => m.Modulo)
            .Include(x => x.Archivos).ThenInclude(a => a.Archivo)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null)
        {
            return null;
        }

        var revisiones = await db.PublicacionesRevisiones.AsNoTracking()
            .Where(r => r.PublicacionId == id)
            .OrderBy(r => r.Id)
            .Select(r => new RevisionDto(r.Id, r.Version, r.Evento, r.EstadoAnterior, r.EstadoNuevo,
                r.ActorId, r.ActorEmail, r.InstanteUtc, r.Motivo))
            .ToListAsync(ct);

        return new PublicacionDetalleDto(
            p.Id, p.SlugId, p.Titulo, p.Resumen, p.Referencia, p.Procedencia, p.TipoDocumento, p.Dependencia,
            p.FechaDocumento, p.TipoPeriodo, p.AnioPeriodo, p.NumeroPeriodo, p.Estado.Texto(), p.VersionActual,
            p.VersionPublicada, p.PublicadoEnUtc, p.Activo, p.TokenConcurrencia, p.CreadoPor, p.EditadoPor,
            p.CreadoEnUtc, p.ActualizadoEnUtc,
            p.Modulos.Where(m => m.Modulo is not null)
                .Select(m => new ModuloReferenciaDto(m.Modulo!.Id, m.Modulo.Slug, m.Modulo.Nombre))
                .OrderBy(m => m.Slug, StringComparer.Ordinal).ToList(),
            p.Archivos.Where(a => a.Archivo is not null).OrderBy(a => a.Orden)
                .Select(a => new ArchivoAdjuntoDto(a.ArchivoId, a.Orden, a.Etiqueta, a.NombreEnPublicacion,
                    a.Archivo!.TipoValidado, a.Archivo.TamanoBytes, a.Archivo.Sha256)).ToList(),
            revisiones);
    }

    public async Task<bool> ArchivoPerteneceAFichaAsync(Guid publicacionId, Guid archivoId, CancellationToken ct = default)
    {
        if (await db.PublicacionesArchivos.AnyAsync(a => a.PublicacionId == publicacionId && a.ArchivoId == archivoId, ct))
        {
            return true;
        }

        var snapshot = await SnapshotPublicadoAsync(publicacionId, soloActiva: false, soloVisible: false, ct);
        return snapshot?.Archivos.Any(a => a.ArchivoId == archivoId) == true;
    }

    public Task<bool> ArchivoPerteneceAFichasDeAsync(Guid archivoId, Guid usuarioId, CancellationToken ct = default) =>
        (from pa in db.PublicacionesArchivos
         join p in db.Publicaciones on pa.PublicacionId equals p.Id
         where pa.ArchivoId == archivoId && p.CreadoPor == usuarioId
         select pa.ArchivoId).AnyAsync(ct);

    /// <summary>
    /// Publica solo si la revision publicada no tiene modulos (como hoy) o pertenece al menos a un modulo activo y visible.
    /// Todo en SQL (EXISTS contra modulos), sin consulta por fila.
    /// </summary>
    private IQueryable<FilaPublica> PublicasBase() =>
        from p in db.Publicaciones.AsNoTracking()
        join r in db.PublicacionesRevisiones.AsNoTracking() on p.Id equals r.PublicacionId
        where p.Activo && p.VersionPublicada != null && r.Evento == EventoPublicada && r.Version == p.VersionPublicada
              && (r.ModulosSlugs.Length == 0
                  || db.Modulos.Any(m => m.Activo && m.Visible && r.ModulosSlugs.Contains(m.Slug)))
        select new FilaPublica { p = p, r = r };

    private async Task<List<NodoModulo>> NodosModulosAsync(CancellationToken ct) =>
        await db.Modulos.AsNoTracking().Select(m => new NodoModulo(m.Id, m.ParentId, m.Slug, m.Activo, m.Visible)).ToListAsync(ct);

    /// <summary>Slugs que abarca el filtro de modulo (subarbol publico), o nulo si no hay filtro de modulo.</summary>
    private async Task<string[]?> SlugsDelFiltroAsync(FiltroPublicacionesPublicas f, CancellationToken ct) =>
        string.IsNullOrWhiteSpace(f.ModuloSlug)
            ? null
            : JerarquiaPublicaModulos.SlugsDelSubarbol(f.ModuloSlug.Trim(), await NodosModulosAsync(ct)).ToArray();

    /// <summary>
    /// Publicaciones distintas por modulo publico (clave: slug) con su subarbol publico. Una consulta agrupa por arreglo de
    /// modulos (pocas combinaciones distintas) y el resto se suma en memoria: cada publicacion cae en un solo grupo.
    /// </summary>
    private async Task<Dictionary<string, int>> ConteosPorSubarbolAsync(IQueryable<FilaPublica> q, CancellationToken ct)
    {
        var grupos = await q.GroupBy(x => x.r.ModulosSlugs).Select(g => new { Slugs = g.Key, Total = g.Count() }).ToListAsync(ct);
        var subarboles = JerarquiaPublicaModulos.SubarbolesPublicos(await NodosModulosAsync(ct));
        return subarboles.ToDictionary(
            kv => kv.Key, kv => grupos.Where(g => g.Slugs.Any(kv.Value.Contains)).Sum(g => g.Total), StringComparer.Ordinal);
    }

    public async Task<IReadOnlyDictionary<string, int>> TotalesPublicosPorModuloAsync(CancellationToken ct = default) =>
        await ConteosPorSubarbolAsync(PublicasBase(), ct);

    /// <summary>Slugs de modulos activos y visibles (una sola consulta, tabla pequena).</summary>
    private async Task<HashSet<string>> SlugsVisiblesAsync(CancellationToken ct) =>
        (await db.Modulos.AsNoTracking().Where(m => m.Activo && m.Visible).Select(m => m.Slug).ToListAsync(ct))
        .ToHashSet(StringComparer.Ordinal);

    private static bool EsVisible(IReadOnlyCollection<string> slugsFicha, HashSet<string> visibles) =>
        slugsFicha.Count == 0 || slugsFicha.Any(visibles.Contains);

    private sealed class FilaPublica
    {
        public Publicacion p { get; init; } = null!;
        public PublicacionRevision r { get; init; } = null!;
    }

    /// <summary>Aplica los filtros del listado publico; cada <c>omitir*</c> deja fuera el filtro propio de esa faceta.</summary>
    private IQueryable<FilaPublica> AplicarFiltros(
        IQueryable<FilaPublica> q, FiltroPublicacionesPublicas f, string[]? slugsModulo, bool omitirModulo = false,
        bool omitirAnio = false, bool omitirMes = false, bool omitirTipo = false)
    {
        if (!string.IsNullOrWhiteSpace(f.ExcluirModuloSlug))
        {
            var excluido = f.ExcluirModuloSlug.Trim();
            q = q.Where(x => !x.r.ModulosSlugs.Contains(excluido));
        }

        if (!omitirModulo && !string.IsNullOrWhiteSpace(f.ModuloSlug))
        {
            // slugsModulo: el modulo y sus descendientes publicos (vacio si el modulo no existe o no es publico).
            var slugs = slugsModulo ?? [];
            q = q.Where(x => x.r.ModulosSlugs.Any(s => slugs.Contains(s)));
        }

        if (!omitirTipo && !string.IsNullOrWhiteSpace(f.TipoDocumento))
        {
            var tipo = f.TipoDocumento.Trim();
            q = q.Where(x => x.r.TipoDocumento == tipo);
        }

        if (!omitirAnio && f.AnioPeriodo is { } anio)
        {
            q = q.Where(x => x.r.AnioPeriodo == anio);
        }

        if (f.NumeroPeriodo is { } numero)
        {
            q = q.Where(x => x.r.NumeroPeriodo == numero);
        }

        if (!omitirMes && f.Mes is { } mes)
        {
            q = q.Where(x => x.r.TipoPeriodo == TiposPeriodo.Mensual && x.r.NumeroPeriodo == mes);
        }

        if (!string.IsNullOrWhiteSpace(f.Dependencia))
        {
            var dep = f.Dependencia.Trim();
            q = q.Where(x => x.r.Dependencia == dep);
        }

        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var patron = "%" + FuncionesBd.EscaparLike(f.Q.Trim()) + "%";
            q = q.Where(x => EF.Functions.Like(x.r.TextoBusqueda!, FuncionesBd.Normalizar(patron), "\\"));
        }

        if (!string.IsNullOrWhiteSpace(f.Letra))
        {
            var letraNorm = f.Letra.Trim().ToUpperInvariant();
            q = q.Where(x => db.PublicacionesLetras.Any(pl => pl.PublicacionId == x.p.Id && pl.ModuloLetra!.Letra == letraNorm));
        }

        return q;
    }

    /// <summary>
    /// Orden estable y traducido a SQL. "periodo": anio desc (sin anio al final), mes de cierre desc, fecha del documento desc
    /// (sin fecha al final), publicacion desc, id. "fecha": fecha del documento desc (sin fecha al final), anio desc (sin anio
    /// al final), publicacion desc, id.
    /// </summary>
    private static IQueryable<FilaPublica> Ordenar(IQueryable<FilaPublica> q, string? orden) =>
        orden == OrdenPublicaciones.Fecha
            ? q.OrderBy(x => x.r.FechaDocumentoNum == null ? 1 : 0).ThenByDescending(x => x.r.FechaDocumentoNum)
                .ThenBy(x => x.r.AnioPeriodo == null ? 1 : 0).ThenByDescending(x => x.r.AnioPeriodo)
                .ThenByDescending(x => x.p.PublicadoEnUtc).ThenBy(x => x.p.Id)
            : q.OrderBy(x => x.r.AnioPeriodo == null ? 1 : 0).ThenByDescending(x => x.r.AnioPeriodo)
                .ThenByDescending(x =>
                    x.r.TipoPeriodo == TiposPeriodo.Mensual ? (x.r.NumeroPeriodo ?? 0)
                    : x.r.TipoPeriodo == TiposPeriodo.Trimestral ? (x.r.NumeroPeriodo ?? 0) * 3
                    : x.r.TipoPeriodo == TiposPeriodo.Cuatrimestral ? (x.r.NumeroPeriodo ?? 0) * 4
                    : x.r.TipoPeriodo == TiposPeriodo.Semestral ? (x.r.NumeroPeriodo ?? 0) * 6
                    : x.r.TipoPeriodo == TiposPeriodo.Anual ? 12
                    : x.r.TipoPeriodo == TiposPeriodo.Eventual && x.r.FechaDocumentoNum != null
                        && x.r.FechaDocumentoNum / 10000 == x.r.AnioPeriodo ? ((x.r.FechaDocumentoNum / 100) % 100) ?? 0
                    : 0)
                .ThenBy(x => x.r.FechaDocumentoNum == null ? 1 : 0).ThenByDescending(x => x.r.FechaDocumentoNum)
                .ThenByDescending(x => x.p.PublicadoEnUtc).ThenBy(x => x.p.Id);

    public async Task<PagedResult<PublicacionPublicaResumenDto>> BuscarPublicasAsync(
        FiltroPublicacionesPublicas f, CancellationToken ct = default)
    {
        var pagina = Math.Max(1, f.Pagina);
        var tamano = Math.Clamp(f.Tamano, 1, MaxTamano);
        var q = AplicarFiltros(PublicasBase(), f, await SlugsDelFiltroAsync(f, ct));

        var total = await q.CountAsync(ct);
        var filas = await Ordenar(q, f.Orden)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .Select(x => new { x.p.Id, x.p.SlugId, x.p.PublicadoEnUtc, x.r.Snapshot })
            .ToListAsync(ct);

        var visibles = await SlugsVisiblesAsync(ct);
        var ids = filas.Select(x => x.Id).ToList();
        var letrasPorPub = ids.Count == 0
            ? []
            : await db.PublicacionesLetras.AsNoTracking()
                .Where(pl => ids.Contains(pl.PublicacionId))
                .Join(db.Modulos.AsNoTracking(), pl => pl.ModuloLetra!.ModuloId, m => m.Id,
                    (pl, m) => new { pl.PublicacionId, m.Slug, pl.ModuloLetra!.Letra, pl.ModuloLetra.Titulo, pl.ModuloLetra.Orden })
                .OrderBy(x => x.Orden)
                .ToListAsync(ct);
        var mapaLetras = letrasPorPub
            .GroupBy(x => x.PublicacionId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<PublicacionLetraDto>)g.Select(x => new PublicacionLetraDto(x.Slug, x.Letra, x.Titulo)).ToList());

        var items = filas.Select(x =>
        {
            var s = SnapshotPublicacion.Desde(x.Snapshot!);
            return new PublicacionPublicaResumenDto(
                x.Id, x.SlugId, s.Titulo, s.Resumen, s.TipoDocumento, s.Dependencia, s.FechaDocumento,
                s.TipoPeriodo, s.AnioPeriodo, s.NumeroPeriodo, s.Version, x.PublicadoEnUtc!.Value,
                s.Modulos.Where(m => visibles.Contains(m.Slug)).Select(m => new ModuloReferenciaDto(m.Id, m.Slug, m.Nombre)).ToList(),
                s.Archivos.OrderBy(a => a.Orden)
                    .Select(a => new ArchivoPublicoDto(a.ArchivoId, a.Orden, a.Etiqueta, a.NombreEnPublicacion,
                        a.TipoValidado, a.TamanoBytes, a.Sha256)).ToList(),
                mapaLetras.GetValueOrDefault(x.Id));
        }).ToList();
        return new PagedResult<PublicacionPublicaResumenDto>(items, total, pagina, tamano);
    }

    public async Task<FiltrosPublicosDto> ObtenerFiltrosPublicosAsync(FiltroPublicacionesPublicas f, CancellationToken ct = default)
    {
        var slugsModulo = await SlugsDelFiltroAsync(f, ct);
        var anios = await AplicarFiltros(PublicasBase(), f, slugsModulo, omitirAnio: true)
            .Where(x => x.r.AnioPeriodo != null)
            .GroupBy(x => x.r.AnioPeriodo!.Value)
            .Select(g => new { Valor = g.Key, Total = g.Count() })
            .OrderByDescending(o => o.Valor)
            .ToListAsync(ct);

        var meses = await AplicarFiltros(PublicasBase(), f, slugsModulo, omitirMes: true)
            .Where(x => x.r.TipoPeriodo == TiposPeriodo.Mensual && x.r.NumeroPeriodo != null)
            .GroupBy(x => x.r.NumeroPeriodo!.Value)
            .Select(g => new { Valor = g.Key, Total = g.Count() })
            .OrderBy(o => o.Valor)
            .ToListAsync(ct);

        var tipos = await AplicarFiltros(PublicasBase(), f, slugsModulo, omitirTipo: true)
            .Where(x => x.r.TipoDocumento != null)
            .GroupBy(x => x.r.TipoDocumento!)
            .Select(g => new { Valor = g.Key, Total = g.Count() })
            .OrderBy(o => o.Valor)
            .ToListAsync(ct);

        // Conteo por seccion incluye a los descendientes publicos (igual que filtrar por el slug de la seccion).
        var conteos = await ConteosPorSubarbolAsync(AplicarFiltros(PublicasBase(), f, slugsModulo, omitirModulo: true), ct);
        var secciones = (await db.Modulos.AsNoTracking()
                .Where(m => m.Activo && m.Visible)
                .OrderBy(m => m.Orden).ThenBy(m => m.Nombre)
                .Select(m => new { m.Slug, m.Nombre })
                .ToListAsync(ct))
            .Select(m => new { m.Slug, m.Nombre, Total = conteos.GetValueOrDefault(m.Slug) })
            .ToList();

        return new FiltrosPublicosDto(
            anios.Select(o => new OpcionFiltroDto<int>(o.Valor, o.Total)).ToList(),
            meses.Select(o => new OpcionFiltroDto<int>(o.Valor, o.Total)).ToList(),
            tipos.Select(o => new OpcionFiltroDto<string>(o.Valor, o.Total)).ToList(),
            secciones.Where(s => s.Total > 0).Select(s => new SeccionFiltroDto(s.Slug, s.Nombre, s.Total)).ToList());
    }

    public async Task<PublicacionPublicaDetalleDto?> ObtenerPublicaAsync(string idOSlugId, CancellationToken ct = default)
    {
        var p = Guid.TryParse(idOSlugId, out var id)
            ? await db.Publicaciones.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct)
            : await db.Publicaciones.AsNoTracking().FirstOrDefaultAsync(x => x.SlugId == idOSlugId, ct);
        if (p is not { VersionPublicada: { } version })
        {
            return null; // nunca se publico (incluye archivada sin publicar)
        }

        var revision = await db.PublicacionesRevisiones.AsNoTracking().FirstOrDefaultAsync(
            r => r.PublicacionId == p.Id && r.Evento == EventoPublicada && r.Version == version, ct);
        if (revision?.Snapshot is null)
        {
            return null;
        }

        var s = SnapshotPublicacion.Desde(revision.Snapshot);
        var visibles = await SlugsVisiblesAsync(ct);
        if (!EsVisible(revision.ModulosSlugs, visibles))
        {
            return null; // solo pertenece a modulos ocultos o archivados
        }

        var historial = await db.PublicacionesRevisiones.AsNoTracking()
            .Where(r => r.PublicacionId == p.Id && r.Evento == EventoPublicada)
            .OrderBy(r => r.Version)
            .Select(r => new VersionPublicaDto(r.Version, r.InstanteUtc))
            .ToListAsync(ct);

        var retirada = !p.Activo;
        return new PublicacionPublicaDetalleDto(
            p.Id, p.SlugId, retirada ? "retirada" : "publicada", s.Titulo, s.Resumen, s.Referencia, s.Procedencia,
            s.TipoDocumento, s.Dependencia, s.FechaDocumento, s.TipoPeriodo, s.AnioPeriodo, s.NumeroPeriodo,
            s.Version, revision.InstanteUtc,
            s.Modulos.Where(m => visibles.Contains(m.Slug)).Select(m => new ModuloReferenciaDto(m.Id, m.Slug, m.Nombre)).ToList(),
            retirada
                ? []
                : s.Archivos.OrderBy(a => a.Orden)
                    .Select(a => new ArchivoPublicoDto(a.ArchivoId, a.Orden, a.Etiqueta, a.NombreEnPublicacion,
                        a.TipoValidado, a.TamanoBytes, a.Sha256)).ToList(),
            historial);
    }

    public async Task<ArchivoPublicoDescarga?> ObtenerArchivoPublicoAsync(
        Guid publicacionId, Guid archivoId, CancellationToken ct = default)
    {
        var s = await SnapshotPublicadoAsync(publicacionId, soloActiva: true, soloVisible: true, ct);
        var adjunto = s?.Archivos.FirstOrDefault(a => a.ArchivoId == archivoId);
        if (adjunto is null)
        {
            return null;
        }

        var archivo = await db.Archivos.AsNoTracking().FirstOrDefaultAsync(a => a.Id == archivoId, ct);
        return archivo is null
            ? null
            : new ArchivoPublicoDescarga(archivo.StorageKey, adjunto.NombreEnPublicacion, archivo.MimeType, archivo.Sha256,
                archivo.TipoValidado, archivo.Codificacion, archivo.TamanoBytes);
    }

    private async Task<SnapshotPublicacion?> SnapshotPublicadoAsync(
        Guid publicacionId, bool soloActiva, bool soloVisible, CancellationToken ct)
    {
        var fila = await (from p in db.Publicaciones.AsNoTracking()
                          join r in db.PublicacionesRevisiones.AsNoTracking() on p.Id equals r.PublicacionId
                          where p.Id == publicacionId && p.VersionPublicada != null && (!soloActiva || p.Activo)
                                && r.Evento == EventoPublicada && r.Version == p.VersionPublicada
                                && (!soloVisible || r.ModulosSlugs.Length == 0
                                    || db.Modulos.Any(m => m.Activo && m.Visible && r.ModulosSlugs.Contains(m.Slug)))
                          select r.Snapshot).FirstOrDefaultAsync(ct);
        return fila is null ? null : SnapshotPublicacion.Desde(fila);
    }
}
