namespace TransparenciaPuertoAdela.Api.Infraestructura;

public static class Paginacion
{
    public const int TamanoMaximo = 100;

    /// <summary>Devuelve un 400 si pagina/tamano estan fuera de rango; null si son validos.</summary>
    public static IResult? Validar(int pagina, int tamano)
    {
        var errores = new Dictionary<string, string[]>();
        if (pagina < 1)
        {
            errores["pagina"] = ["Debe ser >= 1."];
        }

        if (tamano is < 1 or > TamanoMaximo)
        {
            errores["tamano"] = [$"Debe estar entre 1 y {TamanoMaximo}."];
        }

        return errores.Count == 0 ? null : Results.ValidationProblem(errores);
    }
}
