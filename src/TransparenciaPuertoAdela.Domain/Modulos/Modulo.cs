using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.Domain.Modulos;

/// <summary>Modulo jerarquico del portal. La baja es logica: se conserva con actor, instante UTC y motivo.</summary>
public sealed class Modulo
{
    public const int NombreMaximo = 200;
    public const int DescripcionMaxima = 2000;
    public const int MotivoMaximo = 500;

    public Guid Id { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Slug { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public int Orden { get; private set; }
    public bool Visible { get; private set; } = true;
    public bool Activo { get; private set; } = true;

    /// <summary>Token de concurrencia: se incrementa en cada cambio y se compara con <c>versionEsperada</c>.</summary>
    public int TokenConcurrencia { get; private set; }

    public DateTimeOffset CreadoEnUtc { get; private set; }
    public Guid CreadoPor { get; private set; }
    public DateTimeOffset? BajaEnUtc { get; private set; }
    public Guid? BajaPor { get; private set; }
    public string? BajaMotivo { get; private set; }

    private Modulo()
    {
    }

    public static ResultadoDominio<Modulo> Crear(
        Guid? parentId, string? slug, string nombre, string? descripcion, int orden, bool visible,
        Guid actor, DateTimeOffset ahora, Guid? id = null)
    {
        var slugFinal = string.IsNullOrWhiteSpace(slug) ? Slugs.Normalizar(nombre) : slug.Trim();
        var errores = Validar(slugFinal, nombre, descripcion);
        if (errores is not null)
        {
            return ResultadoDominio<Modulo>.Falla(CodigoError.Validacion, "Datos de modulo invalidos.", errores);
        }

        return ResultadoDominio<Modulo>.Ok(new Modulo
        {
            Id = id ?? Guid.NewGuid(),
            ParentId = parentId,
            Slug = slugFinal,
            Nombre = nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim(),
            Orden = orden,
            Visible = visible,
            Activo = true,
            TokenConcurrencia = 1,
            CreadoEnUtc = ahora,
            CreadoPor = actor,
        });
    }

    /// <summary>
    /// Edita el modulo. <paramref name="padreCreariaCiclo"/> lo resuelve el llamador con <see cref="CiclosModulos"/>
    /// (necesita el arbol completo, que el agregado no conoce).
    /// </summary>
    public ResultadoDominio<Modulo> Actualizar(
        Guid? parentId, string slug, string nombre, string? descripcion, int orden, bool visible,
        int versionEsperada, bool padreCreariaCiclo)
    {
        var verificacion = VerificarVersion(versionEsperada);
        if (verificacion is not null)
        {
            return verificacion;
        }

        if (!Activo)
        {
            return ResultadoDominio<Modulo>.Falla(CodigoError.YaArchivado, "El modulo esta archivado.");
        }

        var errores = Validar(slug.Trim(), nombre, descripcion);
        if (errores is not null)
        {
            return ResultadoDominio<Modulo>.Falla(CodigoError.Validacion, "Datos de modulo invalidos.", errores);
        }

        if (padreCreariaCiclo)
        {
            return ResultadoDominio<Modulo>.Falla(CodigoError.CicloModulos, "El padre elegido formaria un ciclo.");
        }

        ParentId = parentId;
        Slug = slug.Trim();
        Nombre = nombre.Trim();
        Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
        Orden = orden;
        Visible = visible;
        TokenConcurrencia++;
        return ResultadoDominio<Modulo>.Ok(this);
    }

    public ResultadoDominio<Modulo> Archivar(int versionEsperada, Guid actor, DateTimeOffset ahora, string? motivo)
    {
        var verificacion = VerificarVersion(versionEsperada);
        if (verificacion is not null)
        {
            return verificacion;
        }

        if (!Activo)
        {
            return ResultadoDominio<Modulo>.Falla(CodigoError.YaArchivado, "El modulo ya esta archivado.");
        }

        if (motivo is { Length: > MotivoMaximo })
        {
            return ResultadoDominio<Modulo>.Falla(CodigoError.Validacion, "Motivo demasiado largo.",
                new Dictionary<string, string[]> { ["motivo"] = [$"Maximo {MotivoMaximo} caracteres."] });
        }

        Activo = false;
        BajaEnUtc = ahora;
        BajaPor = actor;
        BajaMotivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
        TokenConcurrencia++;
        return ResultadoDominio<Modulo>.Ok(this);
    }

    private ResultadoDominio<Modulo>? VerificarVersion(int versionEsperada) =>
        versionEsperada == TokenConcurrencia
            ? null
            : ResultadoDominio<Modulo>.Falla(CodigoError.VersionDesactualizada,
                "El modulo fue modificado por otra persona. Recargue e intente de nuevo.");

    private static Dictionary<string, string[]>? Validar(string slug, string nombre, string? descripcion)
    {
        var errores = new Dictionary<string, string[]>();
        if (!Slugs.EsValido(slug))
        {
            errores["slug"] = ["Slug invalido: minusculas, numeros y guiones, hasta 100 caracteres."];
        }

        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > NombreMaximo)
        {
            errores["nombre"] = [$"Obligatorio, hasta {NombreMaximo} caracteres."];
        }

        if (descripcion is { Length: > DescripcionMaxima })
        {
            errores["descripcion"] = [$"Hasta {DescripcionMaxima} caracteres."];
        }

        return errores.Count == 0 ? null : errores;
    }
}
