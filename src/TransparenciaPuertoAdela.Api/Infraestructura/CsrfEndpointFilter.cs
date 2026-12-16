using Microsoft.AspNetCore.Antiforgery;

namespace TransparenciaPuertoAdela.Api.Infraestructura;

/// <summary>Exige el header X-XSRF-TOKEN (doble envio con la cookie antiforgery) en toda mutacion.</summary>
public sealed class CsrfEndpointFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    private static readonly HashSet<string> MetodosSeguros =
        new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS", "TRACE" };

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (MetodosSeguros.Contains(http.Request.Method))
        {
            return await next(context);
        }

        try
        {
            await antiforgery.ValidateRequestAsync(http);
        }
        catch (AntiforgeryValidationException)
        {
            return Respuestas.Problema(StatusCodes.Status400BadRequest, "Token CSRF invalido o ausente",
                "Obtenga un token con GET /api/auth/csrf y envielo en el header X-XSRF-TOKEN.", "csrf_invalido");
        }

        return await next(context);
    }
}
