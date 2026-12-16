using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace TransparenciaPuertoAdela.Api.Infraestructura;

public static class CsrfCookie
{
    public const string NombreCookie = "XSRF-TOKEN";
    public const string NombreHeader = "X-XSRF-TOKEN";

    /// <summary>
    /// Emite la cookie XSRF-TOKEN (legible por JS). El token queda atado a la identidad:
    /// por eso se reemite tras login/logout, indicando la identidad resultante.
    /// </summary>
    public static void Emitir(HttpContext ctx, IAntiforgery antiforgery, Guid? usuarioId)
    {
        var original = ctx.User;
        ctx.User = usuarioId is { } id
            ? new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], "portal"))
            : new ClaimsPrincipal(new ClaimsIdentity());
        try
        {
            var entorno = ctx.RequestServices.GetService<IHostEnvironment>();
            var tokens = antiforgery.GetAndStoreTokens(ctx);
            ctx.Response.Cookies.Append(NombreCookie, tokens.RequestToken!, new CookieOptions
            {
                HttpOnly = false,
                Secure = entorno is null || !entorno.IsDevelopment() || ctx.Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path = "/",
            });
        }
        finally
        {
            ctx.User = original;
        }
    }
}
