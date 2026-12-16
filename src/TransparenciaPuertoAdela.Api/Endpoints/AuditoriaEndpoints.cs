using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Domain.Auditoria;

namespace TransparenciaPuertoAdela.Api.Endpoints;

public static class AuditoriaEndpoints
{
    public static void MapAuditoria(this RouteGroupBuilder api)
    {
        api.MapGet("/auditoria", async (IAuditoriaRepositorio repo, CancellationToken ct,
            int pagina = 1, int tamano = 20, string? accion = null, string? actor = null,
            string? resultado = null, DateTimeOffset? desde = null, DateTimeOffset? hasta = null) =>
        {
            if (Paginacion.Validar(pagina, tamano) is { } error)
            {
                return error;
            }

            if (desde is not null && hasta is not null && desde > hasta)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["desde"] = ["Debe ser anterior o igual a 'hasta'."],
                });
            }

            var filtro = new FiltroAuditoria(pagina, tamano, accion, actor, resultado, desde, hasta);
            return Results.Ok(await repo.ConsultarAsync(filtro, ct));
        }).RequireAuthorization(Permisos.AuditView);
    }
}
