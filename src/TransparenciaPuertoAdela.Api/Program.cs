using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Http.Json;
using TransparenciaPuertoAdela.Api.Endpoints;
using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Persistence;
using TransparenciaPuertoAdela.Persistence.Migracion;
using TransparenciaPuertoAdela.Security.Identidad;

var builder = WebApplication.CreateBuilder(args);

var cadenaConexion = builder.Configuration.GetConnectionString("Portal")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:Portal.");

builder.Services.AgregarPersistencia(cadenaConexion);
builder.Services.AgregarSeguridadPortal(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.Configure<JsonOptions>(o => o.SerializerOptions.Converters.Add(
    new System.Text.Json.Serialization.JsonStringEnumConverter()));

builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = CsrfCookie.NombreHeader;
    o.Cookie.Name = "portal.af";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
});

var limiteLogin = builder.Configuration.GetValue("RateLimit:Login:PermitLimit", 10);
var ventanaLogin = TimeSpan.FromSeconds(builder.Configuration.GetValue("RateLimit:Login:VentanaSegundos", 60));
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limiteLogin,
            Window = ventanaLogin,
            QueueLimit = 0,
            AutoReplenishment = true,
        }));
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
        {
            ctx.HttpContext.Response.Headers.RetryAfter = ((int)espera.TotalSeconds).ToString();
        }

        await ctx.HttpContext.Response.WriteAsJsonAsync(new
        {
            status = 429,
            title = "Demasiados intentos",
            detail = "Espere antes de volver a intentar.",
        }, ct);
    };
});

if (builder.Configuration.GetValue("ForwardedHeaders:Habilitar", false))
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        // Solo se confia en proxies de redes privadas (contenedor web / red de compose).
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
        o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("10.0.0.0/8"));
        o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("172.16.0.0/12"));
        o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("192.168.0.0/16"));
        o.KnownProxies.Add(IPAddress.Loopback);
    });
}

var app = builder.Build();

if (builder.Configuration.GetValue("ForwardedHeaders:Habilitar", false))
{
    app.UseForwardedHeaders();
}

if (builder.Configuration.GetValue("Inicio:AplicarMigraciones", true))
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        await db.AplicarMigracionesAsync();
    }

    await SembradorIdentidad.EjecutarAsync(app.Services);
}

app.UseExceptionHandler();
app.Use(async (ctx, next) =>
{
    ctx.Response.OnStarting(() =>
    {
        var h = ctx.Response.Headers;
        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "no-referrer";
        h["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        h["Cache-Control"] = "no-store";
        return Task.CompletedTask;
    });
    await next();
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api").AddEndpointFilter<CsrfEndpointFilter>();
api.MapHealth();
api.MapAuth();
api.MapAdminUsuarios();
api.MapAuditoria();

await app.RunAsync();

public partial class Program;
