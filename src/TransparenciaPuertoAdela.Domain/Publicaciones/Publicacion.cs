using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Modulos;

namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>
/// Ficha estable con su version de trabajo editable. Lo publico NO se lee de aqui sino del snapshot de la revision
/// publicada, por eso editar o crear una nueva version no cambia lo visible hasta publicar.
/// Cada operacion valida <c>versionEsperada</c> contra <see cref="TokenConcurrencia"/> y deja las revisiones por
/// persistir en <see cref="RevisionesPendientes"/>.
/// </summary>
public sealed class Publicacion
{
    public const int TituloMaximo = 300;
    public const int ResumenMaximo = 4000;
    public const int ReferenciaMaxima = 200;
    public const int ProcedenciaMaxima = 500;
    public const int TipoDocumentoMaximo = 100;
    public const int DependenciaMaxima = 200;
    public const int EtiquetaMaxima = 200;
    public const int MotivoMaximo = 500;

    private readonly List<PublicacionRevision> _pendientes = [];

    public Guid Id { get; private set; }
    public string SlugId { get; private set; } = string.Empty;
    public string Titulo { get; private set; } = string.Empty;
    public string? Resumen { get; private set; }
    public string? Referencia { get; private set; }
    public string? Procedencia { get; private set; }
    public string? TipoDocumento { get; private set; }
    public string? Dependencia { get; private set; }
    public DateOnly? FechaDocumento { get; private set; }
    public string? TipoPeriodo { get; private set; }
    public int? AnioPeriodo { get; private set; }
    public int? NumeroPeriodo { get; private set; }

    public EstadoPublicacion Estado { get; private set; }
    public int VersionActual { get; private set; }

    /// <summary>NULL si nunca se publico. Solo cambia en publicar (y no se borra al archivar).</summary>
    public int? VersionPublicada { get; private set; }

    public DateTimeOffset? PublicadoEnUtc { get; private set; }
    public Guid? PublicadoPor { get; private set; }
    public Guid CreadoPor { get; private set; }
    public Guid? EditadoPor { get; private set; }
    public Guid? EnviadoPor { get; private set; }
    public Guid? AprobadoPor { get; private set; }
    public DateTimeOffset CreadoEnUtc { get; private set; }
    public DateTimeOffset ActualizadoEnUtc { get; private set; }

    /// <summary>Se incrementa en cada cambio; es la base de <c>versionEsperada</c> y token optimista de EF.</summary>
    public int TokenConcurrencia { get; private set; }

    public bool Activo { get; private set; } = true;
    public DateTimeOffset? ArchivadoEnUtc { get; private set; }
    public Guid? ArchivadoPor { get; private set; }
    public string? ArchivadoMotivo { get; private set; }

    public List<PublicacionModulo> Modulos { get; private set; } = [];
    public List<PublicacionArchivo> Archivos { get; private set; } = [];

    public IReadOnlyList<PublicacionRevision> RevisionesPendientes => _pendientes;

    private Publicacion()
    {
    }

    public void LimpiarPendientes() => _pendientes.Clear();

    public static ResultadoDominio<Publicacion> Crear(
        DatosPublicacion datos, IReadOnlyList<Modulo> modulos, IReadOnlyList<AdjuntoPublicacion> adjuntos,
        ActorPublicacion actor, DateTimeOffset ahora, Guid? id = null)
    {
        var errores = ValidarDatos(datos) ?? ValidarRelaciones(modulos, adjuntos);
        if (errores is not null)
        {
            return ResultadoDominio<Publicacion>.Falla(CodigoError.Validacion, "Datos de publicacion invalidos.", errores);
        }

        var nuevoId = id ?? Guid.NewGuid();
        var p = new Publicacion
        {
            Id = nuevoId,
            SlugId = Slugs.ParaFicha(datos.Titulo, nuevoId),
            Estado = EstadoPublicacion.Draft,
            VersionActual = 1,
            TokenConcurrencia = 1,
            CreadoPor = actor.Id,
            EditadoPor = actor.Id,
            CreadoEnUtc = ahora,
            ActualizadoEnUtc = ahora,
        };
        p.AplicarDatos(datos);
        p.SincronizarModulos(modulos);
        p.SincronizarArchivos(adjuntos);
        p.Registrar(EventosRevision.Creada, null, EstadoPublicacion.Draft, p.VersionActual, actor, ahora, null);
        return ResultadoDominio<Publicacion>.Ok(p);
    }

    public ResultadoDominio<Publicacion> Editar(
        DatosPublicacion datos, IReadOnlyList<Modulo> modulos, IReadOnlyList<AdjuntoPublicacion> adjuntos,
        int versionEsperada, ActorPublicacion actor, DateTimeOffset ahora)
    {
        var previo = VerificarVersion(versionEsperada);
        if (previo is not null)
        {
            return previo;
        }

        var transicion = MaquinaEstadosPublicacion.Evaluar(Estado, AccionPublicacion.Editar);
        if (!transicion.EsOk)
        {
            return ResultadoDominio<Publicacion>.Falla(transicion.Error!);
        }

        var errores = ValidarDatos(datos) ?? ValidarRelaciones(modulos, adjuntos);
        if (errores is not null)
        {
            return ResultadoDominio<Publicacion>.Falla(CodigoError.Validacion, "Datos de publicacion invalidos.", errores);
        }

        var anterior = Estado;
        AplicarDatos(datos);
        SincronizarModulos(modulos);
        SincronizarArchivos(adjuntos);
        EditadoPor = actor.Id;
        Aplicar(transicion.Valor!, actor, ahora, motivo: null, anterior);
        return ResultadoDominio<Publicacion>.Ok(this);
    }

    /// <summary>Abre una nueva version de trabajo desde una ficha publicada. Lo publico no cambia hasta publicar.</summary>
    public ResultadoDominio<Publicacion> NuevaVersion(int versionEsperada, ActorPublicacion actor, DateTimeOffset ahora) =>
        Transitar(AccionPublicacion.NuevaVersion, versionEsperada, actor, ahora, null);

    public ResultadoDominio<Publicacion> EnviarRevision(
        int versionEsperada, ActorPublicacion actor, DateTimeOffset ahora, string? motivo = null)
    {
        var r = Transitar(AccionPublicacion.EnviarRevision, versionEsperada, actor, ahora, motivo);
        if (r.EsOk)
        {
            EnviadoPor = actor.Id;
        }

        return r;
    }

    public ResultadoDominio<Publicacion> Aprobar(
        int versionEsperada, ActorPublicacion actor, DateTimeOffset ahora, string? motivo = null)
    {
        var r = Transitar(AccionPublicacion.Aprobar, versionEsperada, actor, ahora, motivo);
        if (r.EsOk)
        {
            AprobadoPor = actor.Id;
        }

        return r;
    }

    public ResultadoDominio<Publicacion> Rechazar(
        int versionEsperada, ActorPublicacion actor, DateTimeOffset ahora, string? motivo = null) =>
        Transitar(AccionPublicacion.Rechazar, versionEsperada, actor, ahora, motivo);

    /// <summary>
    /// Fija <see cref="VersionPublicada"/> = <see cref="VersionActual"/> y marca la anterior como <c>reemplazada</c>.
    /// Dos publicar simultaneos: el segundo falla por token (la persistencia lo convierte en 409).
    /// </summary>
    public ResultadoDominio<Publicacion> Publicar(
        int versionEsperada, ActorPublicacion actor, DateTimeOffset ahora, string? motivo = null)
    {
        var anteriorPublicada = VersionPublicada;
        var r = Transitar(AccionPublicacion.Publicar, versionEsperada, actor, ahora, motivo);
        if (!r.EsOk)
        {
            return r;
        }

        VersionPublicada = VersionActual;
        PublicadoEnUtc = ahora;
        PublicadoPor = actor.Id;
        if (anteriorPublicada is { } v)
        {
            // El snapshot se completa en persistencia copiando el de la revision publicada de esa version.
            _pendientes.Add(PublicacionRevision.Crear(Id, v, EventosRevision.Reemplazada,
                EstadoPublicacion.Published, EstadoPublicacion.Published, actor, ahora, null, null));
        }

        return r;
    }

    public ResultadoDominio<Publicacion> Archivar(
        int versionEsperada, ActorPublicacion actor, DateTimeOffset ahora, string? motivo = null)
    {
        var r = Transitar(AccionPublicacion.Archivar, versionEsperada, actor, ahora, motivo);
        if (r.EsOk)
        {
            Activo = false;
            ArchivadoEnUtc = ahora;
            ArchivadoPor = actor.Id;
            ArchivadoMotivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
        }

        return r;
    }

    /// <summary>Snapshot de la version de trabajo actual (necesita modulos y archivos cargados).</summary>
    public SnapshotPublicacion CrearSnapshot() => new(
        VersionActual, Titulo, Resumen, Referencia, Procedencia, TipoDocumento, Dependencia, FechaDocumento,
        TipoPeriodo, AnioPeriodo, NumeroPeriodo,
        Modulos.Where(m => m.Modulo is not null)
            .Select(m => new SnapshotModulo(m.Modulo!.Id, m.Modulo.Slug, m.Modulo.Nombre))
            .OrderBy(m => m.Slug, StringComparer.Ordinal).ToList(),
        Archivos.Where(a => a.Archivo is not null).OrderBy(a => a.Orden)
            .Select(a => new SnapshotArchivo(a.ArchivoId, a.Orden, a.Etiqueta, a.NombreEnPublicacion,
                a.Archivo!.TipoValidado, a.Archivo.TamanoBytes, a.Archivo.Sha256)).ToList());

    private ResultadoDominio<Publicacion> Transitar(
        AccionPublicacion accion, int versionEsperada, ActorPublicacion actor, DateTimeOffset ahora, string? motivo)
    {
        var previo = VerificarVersion(versionEsperada);
        if (previo is not null)
        {
            return previo;
        }

        var transicion = MaquinaEstadosPublicacion.Evaluar(Estado, accion);
        if (!transicion.EsOk)
        {
            return ResultadoDominio<Publicacion>.Falla(transicion.Error!);
        }

        if (motivo is { Length: > MotivoMaximo })
        {
            return ResultadoDominio<Publicacion>.Falla(CodigoError.Validacion, "Motivo demasiado largo.",
                new Dictionary<string, string[]> { ["motivo"] = [$"Maximo {MotivoMaximo} caracteres."] });
        }

        var anterior = Estado;
        Aplicar(transicion.Valor!, actor, ahora, motivo, anterior);
        return ResultadoDominio<Publicacion>.Ok(this);
    }

    private void Aplicar(Transicion t, ActorPublicacion actor, DateTimeOffset ahora, string? motivo, EstadoPublicacion anterior)
    {
        if (t.IncrementaVersion)
        {
            VersionActual++;
        }

        Estado = t.Nuevo;
        TokenConcurrencia++;
        ActualizadoEnUtc = ahora;
        Registrar(t.Evento, anterior, t.Nuevo, VersionActual, actor, ahora, motivo);
    }

    private void Registrar(
        string evento, EstadoPublicacion? anterior, EstadoPublicacion nuevo, int version,
        ActorPublicacion actor, DateTimeOffset ahora, string? motivo) =>
        _pendientes.Add(PublicacionRevision.Crear(Id, version, evento, anterior, nuevo, actor, ahora, motivo, CrearSnapshot()));

    private ResultadoDominio<Publicacion>? VerificarVersion(int versionEsperada) =>
        versionEsperada == TokenConcurrencia
            ? null
            : ResultadoDominio<Publicacion>.Falla(CodigoError.VersionDesactualizada,
                "La ficha fue modificada por otra persona. Recargue e intente de nuevo.");

    private void AplicarDatos(DatosPublicacion d)
    {
        Titulo = d.Titulo.Trim();
        Resumen = Limpiar(d.Resumen);
        Referencia = Limpiar(d.Referencia);
        Procedencia = Limpiar(d.Procedencia);
        TipoDocumento = Limpiar(d.TipoDocumento);
        Dependencia = Limpiar(d.Dependencia);
        FechaDocumento = d.FechaDocumento;
        TipoPeriodo = Limpiar(d.TipoPeriodo);
        AnioPeriodo = d.AnioPeriodo;
        NumeroPeriodo = d.NumeroPeriodo;
    }

    private void SincronizarModulos(IReadOnlyList<Modulo> modulos)
    {
        var ids = modulos.Select(m => m.Id).ToHashSet();
        Modulos.RemoveAll(m => !ids.Contains(m.ModuloId));
        foreach (var m in modulos.Where(m => Modulos.All(x => x.ModuloId != m.Id)))
        {
            Modulos.Add(new PublicacionModulo { PublicacionId = Id, ModuloId = m.Id, Modulo = m });
        }
    }

    private void SincronizarArchivos(IReadOnlyList<AdjuntoPublicacion> adjuntos)
    {
        var ids = adjuntos.Select(a => a.Archivo.Id).ToHashSet();
        Archivos.RemoveAll(a => !ids.Contains(a.ArchivoId));
        foreach (var adj in adjuntos)
        {
            var existente = Archivos.FirstOrDefault(a => a.ArchivoId == adj.Archivo.Id);
            if (existente is null)
            {
                Archivos.Add(new PublicacionArchivo
                {
                    PublicacionId = Id,
                    ArchivoId = adj.Archivo.Id,
                    Orden = adj.Orden,
                    Etiqueta = Limpiar(adj.Etiqueta),
                    NombreEnPublicacion = adj.Archivo.NombreOriginal,
                    Archivo = adj.Archivo,
                });
            }
            else
            {
                existente.Orden = adj.Orden;
                existente.Etiqueta = Limpiar(adj.Etiqueta);
                existente.Archivo = adj.Archivo;
            }
        }
    }

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static Dictionary<string, string[]>? ValidarDatos(DatosPublicacion d)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(d.Titulo) || d.Titulo.Trim().Length > TituloMaximo)
        {
            errores["titulo"] = [$"Obligatorio, hasta {TituloMaximo} caracteres."];
        }

        Largo(errores, "resumen", d.Resumen, ResumenMaximo);
        Largo(errores, "referencia", d.Referencia, ReferenciaMaxima);
        Largo(errores, "procedencia", d.Procedencia, ProcedenciaMaxima);
        Largo(errores, "tipoDocumento", d.TipoDocumento, TipoDocumentoMaximo);
        Largo(errores, "dependencia", d.Dependencia, DependenciaMaxima);

        var periodo = ReglasPeriodo.Validar(Limpiar(d.TipoPeriodo), d.AnioPeriodo, d.NumeroPeriodo);
        if (periodo is not null)
        {
            foreach (var (k, v) in periodo)
            {
                errores[k] = v;
            }
        }

        return errores.Count == 0 ? null : errores;
    }

    private static Dictionary<string, string[]>? ValidarRelaciones(
        IReadOnlyList<Modulo> modulos, IReadOnlyList<AdjuntoPublicacion> adjuntos)
    {
        var errores = new Dictionary<string, string[]>();
        if (modulos.Select(m => m.Id).Distinct().Count() != modulos.Count)
        {
            errores["modulosIds"] = ["Hay modulos repetidos."];
        }
        else if (modulos.Any(m => !m.Activo))
        {
            errores["modulosIds"] = ["No se puede vincular un modulo archivado."];
        }

        if (adjuntos.Select(a => a.Archivo.Id).Distinct().Count() != adjuntos.Count)
        {
            errores["archivos"] = ["Hay archivos repetidos."];
        }
        else if (adjuntos.Any(a => a.Etiqueta is { Length: > EtiquetaMaxima }))
        {
            errores["archivos"] = [$"Etiqueta de hasta {EtiquetaMaxima} caracteres."];
        }

        return errores.Count == 0 ? null : errores;
    }

    private static void Largo(Dictionary<string, string[]> errores, string campo, string? valor, int maximo)
    {
        if (valor is not null && valor.Trim().Length > maximo)
        {
            errores[campo] = [$"Hasta {maximo} caracteres."];
        }
    }
}
