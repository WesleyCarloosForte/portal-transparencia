using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>
/// Reglas de periodo. Todo puede ser NULL; nunca se infiere el anio desde la fecha del documento.
/// Rangos derivados de la cantidad de periodos de cada tipo (PROVISORIO, no de una fuente legal).
/// Para anual y eventual no hay rango (P3).
/// </summary>
public static class ReglasPeriodo
{
    public static int? MaximoNumero(string tipo) => tipo switch
    {
        TiposPeriodo.Mensual => 12,
        TiposPeriodo.Trimestral => 4,
        TiposPeriodo.Cuatrimestral => 3,
        TiposPeriodo.Semestral => 2,
        _ => null,
    };

    /// <summary>Devuelve los errores por campo, o nulo si el periodo es valido.</summary>
    public static Dictionary<string, string[]>? Validar(string? tipo, int? anio, int? numero)
    {
        var errores = new Dictionary<string, string[]>();
        if (tipo is not null && !TiposPeriodo.Todos.Contains(tipo))
        {
            errores["tipoPeriodo"] = [$"Valores admitidos: {string.Join(", ", TiposPeriodo.Todos)}."];
        }
        else if (tipo is not null && numero is { } n && MaximoNumero(tipo) is { } max && (n < 1 || n > max))
        {
            errores["numeroPeriodo"] = [$"Para {tipo} debe estar entre 1 y {max}."];
        }

        if (anio is { } a && a < 1)
        {
            errores["anioPeriodo"] = ["Debe ser positivo."];
        }

        return errores.Count == 0 ? null : errores;
    }
}
