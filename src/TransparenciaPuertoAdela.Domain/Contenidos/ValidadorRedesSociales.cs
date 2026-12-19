namespace TransparenciaPuertoAdela.Domain.Contenidos;

/// <summary>Validacion estricta de URLs de redes sociales (sin API de Meta).</summary>
public static class ValidadorRedesSociales
{
    public const int MaxInstagramPosts = 6;
    public const string ClaveFacebook = "redes-facebook-url";
    public const string ClaveInstagram = "redes-instagram-url";
    public const string ClaveInstagramPosts = "redes-instagram-posts";
    public const string ClaveVisibleInicio = "redes-activo-inicio";

    private static readonly HashSet<string> HostsFacebook = new(StringComparer.OrdinalIgnoreCase)
    {
        "facebook.com", "www.facebook.com", "fb.com"
    };

    private static readonly HashSet<string> HostsInstagram = new(StringComparer.OrdinalIgnoreCase)
    {
        "instagram.com", "www.instagram.com"
    };

    public static Dictionary<string, string[]> Validar(
        string? facebookUrl, string? instagramUrl, IReadOnlyList<string>? instagramPostsUrls)
    {
        var errores = new Dictionary<string, string[]>();

        if (!string.IsNullOrWhiteSpace(facebookUrl) && !EsUrlValida(facebookUrl.Trim(), HostsFacebook, soloPostInstagram: false))
        {
            errores["facebookUrl"] = ["Debe ser una URL https:// valida de facebook.com, www.facebook.com o fb.com."];
        }

        if (!string.IsNullOrWhiteSpace(instagramUrl) && !EsUrlValida(instagramUrl.Trim(), HostsInstagram, soloPostInstagram: false))
        {
            errores["instagramUrl"] = ["Debe ser una URL https:// valida de instagram.com o www.instagram.com."];
        }

        if (instagramPostsUrls is { Count: > 0 })
        {
            if (instagramPostsUrls.Count > MaxInstagramPosts)
            {
                errores["instagramPostsUrls"] = [$"Se permiten como maximo {MaxInstagramPosts} publicaciones de Instagram."];
            }
            else
            {
                for (var i = 0; i < instagramPostsUrls.Count; i++)
                {
                    var u = instagramPostsUrls[i]?.Trim();
                    if (string.IsNullOrWhiteSpace(u) || !EsUrlValida(u, HostsInstagram, soloPostInstagram: true))
                    {
                        errores[$"instagramPostsUrls[{i}]"] = ["Debe ser una URL https:// valida de instagram.com con ruta /p/ o /reel/."];
                    }
                }
            }
        }

        return errores;
    }

    private static bool EsUrlValida(string valor, HashSet<string> hostsPermitidos, bool soloPostInstagram)
    {
        if (!Uri.TryCreate(valor, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!hostsPermitidos.Contains(uri.Host))
        {
            return false;
        }

        if (soloPostInstagram)
        {
            var path = uri.AbsolutePath;
            if (!path.StartsWith("/p/", StringComparison.OrdinalIgnoreCase) &&
                !path.StartsWith("/reel/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }
}
