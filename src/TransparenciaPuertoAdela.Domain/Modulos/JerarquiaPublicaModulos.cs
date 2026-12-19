namespace TransparenciaPuertoAdela.Domain.Modulos;

/// <summary>
/// Reglas de jerarquia publica. Un modulo es publico si esta activo y visible. El subarbol de un modulo incluye solo
/// descendientes publicos alcanzables por una cadena ininterrumpida de modulos publicos: un hijo de un padre oculto o
/// archivado no se alcanza a traves de ese padre.
/// </summary>
public static class JerarquiaPublicaModulos
{
    /// <summary>
    /// Slugs del modulo y de sus descendientes publicos. Vacio si el modulo no existe o no es publico.
    /// </summary>
    public static IReadOnlySet<string> SlugsDelSubarbol(string slug, IReadOnlyCollection<NodoModulo> nodos)
    {
        var raiz = nodos.FirstOrDefault(n => string.Equals(n.Slug, slug, StringComparison.Ordinal));
        if (raiz is null || !raiz.EsPublico)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        return Subarbol(raiz, nodos.Where(n => n.EsPublico).ToLookup(n => n.ParentId));
    }

    /// <summary>Slugs del subarbol de cada modulo publico (clave: slug). Una pasada sobre los nodos.</summary>
    public static IReadOnlyDictionary<string, IReadOnlySet<string>> SubarbolesPublicos(IReadOnlyCollection<NodoModulo> nodos)
    {
        var publicos = nodos.Where(n => n.EsPublico).ToList();
        var hijos = publicos.ToLookup(n => n.ParentId);
        return publicos.ToDictionary(n => n.Slug, n => (IReadOnlySet<string>)Subarbol(n, hijos), StringComparer.Ordinal);
    }

    /// <summary>
    /// Padre a exponer en la API publica: el ancestro publico mas cercano (se saltan los ocultos o archivados, sin revelar
    /// nada de ellos) o nulo si no hay ninguno. Protegido contra ciclos de datos corruptos.
    /// </summary>
    public static Guid? PadrePublico(Guid id, IReadOnlyDictionary<Guid, Guid?> padres, IReadOnlySet<Guid> publicos)
    {
        var visitados = new HashSet<Guid> { id };
        var actual = padres.TryGetValue(id, out var p) ? p : null;
        while (actual is { } a && visitados.Add(a))
        {
            if (publicos.Contains(a))
            {
                return a;
            }

            actual = padres.TryGetValue(a, out var siguiente) ? siguiente : null;
        }

        return null;
    }

    private static HashSet<string> Subarbol(NodoModulo raiz, ILookup<Guid?, NodoModulo> hijosPublicos)
    {
        var slugs = new HashSet<string>(StringComparer.Ordinal) { raiz.Slug };
        var visitados = new HashSet<Guid> { raiz.Id };
        var pila = new Stack<NodoModulo>();
        pila.Push(raiz);
        while (pila.Count > 0)
        {
            foreach (var hijo in hijosPublicos[pila.Pop().Id])
            {
                if (visitados.Add(hijo.Id))
                {
                    slugs.Add(hijo.Slug);
                    pila.Push(hijo);
                }
            }
        }

        return slugs;
    }
}
