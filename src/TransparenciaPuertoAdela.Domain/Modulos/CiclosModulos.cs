namespace TransparenciaPuertoAdela.Domain.Modulos;

/// <summary>Deteccion de ciclos en el arbol de modulos.</summary>
public static class CiclosModulos
{
    /// <summary>
    /// Indica si asignar <paramref name="nuevoPadreId"/> como padre de <paramref name="moduloId"/> crea un ciclo
    /// (incluye el caso de ser su propio padre). <paramref name="padres"/> mapea id -> padre actual.
    /// </summary>
    public static bool CreariaCiclo(Guid moduloId, Guid? nuevoPadreId, IReadOnlyDictionary<Guid, Guid?> padres)
    {
        var visitados = new HashSet<Guid>();
        var actual = nuevoPadreId;
        while (actual is { } id)
        {
            if (id == moduloId || !visitados.Add(id))
            {
                return true;
            }

            actual = padres.TryGetValue(id, out var padre) ? padre : null;
        }

        return false;
    }
}
