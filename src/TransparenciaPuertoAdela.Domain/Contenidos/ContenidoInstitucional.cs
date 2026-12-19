using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.Domain.Contenidos;

/// <summary>
/// Texto institucional editable (servicio, autoridad, dato de la ciudad o de contacto). Texto plano, sin HTML.
/// La clave es estable y no cambia; no hay borrado fisico (se oculta con <see cref="Visible"/>).
/// </summary>
public sealed class ContenidoInstitucional
{
    public const int ClaveMaxima = 100;
    public const int CategoriaMaxima = 100;
    public const int TituloMaximo = 200;
    public const int TextoMaximo = 4000;
    public const int EnlaceMaximo = 500;

    public Guid Id { get; private set; }
    public string Clave { get; private set; } = string.Empty;
    public string Grupo { get; private set; } = string.Empty;
    public string? Categoria { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string Texto { get; private set; } = string.Empty;
    public string? Enlace { get; private set; }
    public bool PendienteConfirmacion { get; private set; }
    public int Orden { get; private set; }
    public bool Visible { get; private set; } = true;

    /// <summary>Token de concurrencia: se incrementa en cada cambio y se compara con <c>versionEsperada</c>.</summary>
    public int TokenConcurrencia { get; private set; }

    public DateTimeOffset CreadoEnUtc { get; private set; }
    public Guid CreadoPor { get; private set; }
    public DateTimeOffset EditadoEnUtc { get; private set; }
    public Guid EditadoPor { get; private set; }

    private ContenidoInstitucional()
    {
    }

    public static ResultadoDominio<ContenidoInstitucional> Crear(
        string? clave, string? grupo, string? categoria, string? titulo, string? texto, string? enlace,
        bool pendienteConfirmacion, int orden, bool visible, Guid actor, DateTimeOffset ahora)
    {
        var claveFinal = (clave ?? string.Empty).Trim();
        var errores = Validar(grupo, categoria, titulo, texto, enlace);
        if (!Slugs.EsValido(claveFinal))
        {
            errores ??= [];
            errores["clave"] = ["Clave invalida: minusculas, numeros y guiones, hasta 100 caracteres."];
        }

        if (errores is not null)
        {
            return ResultadoDominio<ContenidoInstitucional>.Falla(CodigoError.Validacion, "Datos de contenido invalidos.", errores);
        }

        return ResultadoDominio<ContenidoInstitucional>.Ok(new ContenidoInstitucional
        {
            Id = Guid.NewGuid(),
            Clave = claveFinal,
            Grupo = grupo!.Trim(),
            Categoria = Limpiar(categoria),
            Titulo = titulo!.Trim(),
            Texto = (texto ?? string.Empty).Trim(),
            Enlace = Limpiar(enlace),
            PendienteConfirmacion = pendienteConfirmacion,
            Orden = orden,
            Visible = visible,
            TokenConcurrencia = 1,
            CreadoEnUtc = ahora,
            CreadoPor = actor,
            EditadoEnUtc = ahora,
            EditadoPor = actor,
        });
    }

    /// <summary>Edita el contenido. La clave y el grupo no cambian nunca.</summary>
    public ResultadoDominio<ContenidoInstitucional> Actualizar(
        string? categoria, string? titulo, string? texto, string? enlace, bool pendienteConfirmacion, int orden, bool visible,
        int versionEsperada, Guid actor, DateTimeOffset ahora)
    {
        if (versionEsperada != TokenConcurrencia)
        {
            return Desactualizado();
        }

        var errores = Validar(Grupo, categoria, titulo, texto, enlace);
        if (errores is not null)
        {
            return ResultadoDominio<ContenidoInstitucional>.Falla(CodigoError.Validacion, "Datos de contenido invalidos.", errores);
        }

        Categoria = Limpiar(categoria);
        Titulo = titulo!.Trim();
        Texto = (texto ?? string.Empty).Trim();
        Enlace = Limpiar(enlace);
        PendienteConfirmacion = pendienteConfirmacion;
        Orden = orden;
        Visible = visible;
        Marcar(actor, ahora);
        return ResultadoDominio<ContenidoInstitucional>.Ok(this);
    }

    public ResultadoDominio<ContenidoInstitucional> CambiarVisibilidad(bool visible, int versionEsperada, Guid actor, DateTimeOffset ahora)
    {
        if (versionEsperada != TokenConcurrencia)
        {
            return Desactualizado();
        }

        Visible = visible;
        Marcar(actor, ahora);
        return ResultadoDominio<ContenidoInstitucional>.Ok(this);
    }

    private void Marcar(Guid actor, DateTimeOffset ahora)
    {
        TokenConcurrencia++;
        EditadoEnUtc = ahora;
        EditadoPor = actor;
    }

    private static ResultadoDominio<ContenidoInstitucional> Desactualizado() =>
        ResultadoDominio<ContenidoInstitucional>.Falla(CodigoError.VersionDesactualizada,
            "El contenido fue modificado por otra persona. Recargue e intente de nuevo.");

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    /// <summary>Solo ruta interna ("/..." sin "//" ni barra invertida) o URL https; sin espacios ni caracteres de control.</summary>
    public static bool EnlaceValido(string? enlace)
    {
        if (string.IsNullOrWhiteSpace(enlace))
        {
            return true;
        }

        var e = enlace.Trim();
        if (e.Length > EnlaceMaximo || e.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c == '\\'))
        {
            return false;
        }

        if (e.StartsWith('/'))
        {
            return !e.StartsWith("//", StringComparison.Ordinal);
        }

        return Uri.TryCreate(e, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host) && string.IsNullOrEmpty(uri.UserInfo);
    }

    private static bool TieneMarcado(string? s) => s is not null && (s.Contains('<') || s.Contains('>'));

    private static Dictionary<string, string[]>? Validar(string? grupo, string? categoria, string? titulo, string? texto, string? enlace)
    {
        var errores = new Dictionary<string, string[]>();
        if (!GruposContenido.EsValido(grupo?.Trim()))
        {
            errores["grupo"] = [$"Debe ser uno de: {string.Join(", ", GruposContenido.Todos)}."];
        }

        if (categoria is { Length: > CategoriaMaxima } || TieneMarcado(categoria))
        {
            errores["categoria"] = [$"Hasta {CategoriaMaxima} caracteres, texto plano."];
        }

        if (string.IsNullOrWhiteSpace(titulo) || titulo.Trim().Length > TituloMaximo || TieneMarcado(titulo))
        {
            errores["titulo"] = [$"Obligatorio, hasta {TituloMaximo} caracteres, texto plano."];
        }

        if (texto is { Length: > TextoMaximo } || TieneMarcado(texto))
        {
            errores["texto"] = [$"Hasta {TextoMaximo} caracteres, texto plano (sin < ni >)."];
        }

        if (!EnlaceValido(enlace))
        {
            errores["enlace"] = ["Solo una ruta interna que empiece con / (no //) o una URL https."];
        }

        return errores.Count == 0 ? null : errores;
    }
}
