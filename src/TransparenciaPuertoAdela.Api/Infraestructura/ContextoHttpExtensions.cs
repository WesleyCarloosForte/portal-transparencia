using System.Security.Claims;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Security.Autorizacion;

namespace TransparenciaPuertoAdela.Api.Infraestructura;

public static class ContextoHttpExtensions
{
    public static ContextoSolicitud ObtenerContexto(this HttpContext ctx) =>
        new(ctx.Connection.RemoteIpAddress?.ToString(), ctx.Request.Headers.UserAgent.ToString());

    public static Guid? ObtenerUsuarioId(this ClaimsPrincipal usuario) =>
        Guid.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static string? ObtenerEmail(this ClaimsPrincipal usuario) => usuario.FindFirstValue(ClaimTypes.Email) ?? usuario.FindFirstValue(ClaimTypes.Name);

    public static IReadOnlyList<string> ObtenerRoles(this ClaimsPrincipal usuario) =>
        usuario.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

    public static bool MfaPendiente(this ClaimsPrincipal usuario) => usuario.HasClaim(c => c.Type == ClaimsPortal.MfaPendiente);
}
