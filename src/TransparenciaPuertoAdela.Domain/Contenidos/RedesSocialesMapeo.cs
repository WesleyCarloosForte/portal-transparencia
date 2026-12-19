using System.Text.Json;
using TransparenciaPuertoAdela.Contracts.Contenidos;

namespace TransparenciaPuertoAdela.Domain.Contenidos;

/// <summary>Convierte los registros del grupo 'redes' de <see cref="ContenidoInstitucional"/> a <see cref="RedesSocialesDto"/>.</summary>
public static class RedesSocialesMapeo
{
    public static RedesSocialesDto ADto(IReadOnlyList<ContenidoInstitucional> items)
    {
        var fb = items.FirstOrDefault(x => x.Clave == ValidadorRedesSociales.ClaveFacebook);
        var ig = items.FirstOrDefault(x => x.Clave == ValidadorRedesSociales.ClaveInstagram);
        var posts = items.FirstOrDefault(x => x.Clave == ValidadorRedesSociales.ClaveInstagramPosts);
        var visible = items.FirstOrDefault(x => x.Clave == ValidadorRedesSociales.ClaveVisibleInicio);

        var postsUrls = ParsearPosts(posts?.Texto);
        var version = items.Count == 0 ? 0 : items.Max(x => x.TokenConcurrencia);

        return new RedesSocialesDto(
            string.IsNullOrWhiteSpace(fb?.Enlace) ? null : fb.Enlace,
            string.IsNullOrWhiteSpace(ig?.Enlace) ? null : ig.Enlace,
            postsUrls,
            visible?.Visible ?? false,
            version);
    }

    private static IReadOnlyList<string> ParsearPosts(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return [];
        }

        try
        {
            var arr = JsonSerializer.Deserialize<List<string>>(texto);
            if (arr is not null)
            {
                return arr.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList();
            }
        }
        catch (JsonException)
        {
        }

        return texto.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
