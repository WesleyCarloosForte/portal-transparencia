using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Contracts.Common;
using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Auditoria;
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

        var snapshot = await SnapshotPublicadoAsync(publicacionId, soloActiva: false, ct);
        return snapshot?.Archivos.Any(a => a.ArchivoId == archivoId) == true;
    }

    public Task<bool> ArchivoPerteneceAFichasDeAsync(Guid archivoId, Guid usuarioId, CancellationToken ct = default) =>
        (from pa in db.PublicacionesArchivos
         join p in db.Publicaciones on pa.PublicacionId equals p.Id
         where pa.ArchivoId == archivoId && p.CreadoPor == usuarioId
         select pa.ArchivoId).AnyAsync(ct);

    public async Task<PagedResult<PublicacionPublicaResumenDto>> BuscarPublicasAsync(
        FiltroPublicacionesPublicas f, CancellationToken ct = default)
    {
        var pagina = Math.Max(1, f.Pagina);
        var tamano = Math.Clamp(f.Tamano, 1, MaxTamano);
        var q = from p in db.Publicaciones.AsNoTracking()
                join r in db.PublicacionesRevisiones.AsNoTracking() on p.Id equals r.PublicacionId
                where p.Activo && p.VersionPublicada != null && r.Evento == EventoPublicada && r.Version == p.VersionPublicada
                select new { p, r };

        if (!string.IsNullOrWhiteSpace(f.ModuloSlug))
        {
            var slug = f.ModuloSlug.Trim();
            q = q.Where(x => x.r.ModulosSlugs.Contains(slug));
        }

        if (!string.IsNullOrWhiteSpace(f.TipoDocumento))
        {
            var tipo = f.TipoDocumento.Trim();
            q = q.Where(x => x.r.TipoDocumento == tipo);
        }

        if (f.AnioPeriodo is { } anio)
        {
            q = q.Where(x => x.r.AnioPeriodo == anio);
        }

        if (f.NumeroPeriodo is { } numero)
        {
            q = q.Where(x => x.r.NumeroPeriodo == numero);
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

        var total = await q.CountAsync(ct);
        var filas = await q.OrderByDescending(x => x.p.PublicadoEnUtc).ThenBy(x => x.p.Id)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .Select(x => new { x.p.Id, x.p.SlugId, x.p.PublicadoEnUtc, x.r.Snapshot })
            .ToListAsync(ct);

        var items = filas.Select(x =>
        {
            var s = SnapshotPublicacion.Desde(x.Snapshot!);
            return new PublicacionPublicaResumenDto(
                x.Id, x.SlugId, s.Titulo, s.Resumen, s.TipoDocumento, s.Dependencia, s.FechaDocumento,
                s.TipoPeriodo, s.AnioPeriodo, s.NumeroPeriodo, s.Version, x.PublicadoEnUtc!.Value,
                s.Modulos.Select(m => new ModuloReferenciaDto(m.Id, m.Slug, m.Nombre)).ToList());
        }).ToList();
        return new PagedResult<PublicacionPublicaResumenDto>(items, total, pagina, tamano);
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
            s.Modulos.Select(m => new ModuloReferenciaDto(m.Id, m.Slug, m.Nombre)).ToList(),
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
        var s = await SnapshotPublicadoAsync(publicacionId, soloActiva: true, ct);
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

    private async Task<SnapshotPublicacion?> SnapshotPublicadoAsync(Guid publicacionId, bool soloActiva, CancellationToken ct)
    {
        var json = await (from p in db.Publicaciones.AsNoTracking()
                          join r in db.PublicacionesRevisiones.AsNoTracking() on p.Id equals r.PublicacionId
                          where p.Id == publicacionId && p.VersionPublicada != null && (!soloActiva || p.Activo)
                                && r.Evento == EventoPublicada && r.Version == p.VersionPublicada
                          select r.Snapshot).FirstOrDefaultAsync(ct);
        return json is null ? null : SnapshotPublicacion.Desde(json);
    }
}
