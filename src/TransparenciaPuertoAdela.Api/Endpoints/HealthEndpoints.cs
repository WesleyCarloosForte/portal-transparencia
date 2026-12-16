using System.Reflection;
using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Persistence;

namespace TransparenciaPuertoAdela.Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealth(this RouteGroupBuilder api)
    {
        api.MapGet("/health", async (PortalDbContext db, TimeProvider reloj, CancellationToken ct) =>
        {
            var bdOk = await db.Database.CanConnectAsync(ct);
            var cuerpo = new
            {
                estado = bdOk ? "ok" : "degradado",
                baseDatos = bdOk ? "ok" : "error",
                version = Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "0.0.0",
                horaUtc = reloj.GetUtcNow(),
            };
            return Results.Json(cuerpo, statusCode: bdOk ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
        }).AllowAnonymous();
    }
}
