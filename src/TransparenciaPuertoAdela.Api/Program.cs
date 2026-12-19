using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using TransparenciaPuertoAdela.Api.Almacenamiento;
using TransparenciaPuertoAdela.Api.Endpoints;
using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Persistence;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Persistence.Migracion;
using TransparenciaPuertoAdela.Persistence.Siembra;
using TransparenciaPuertoAdela.Security.Identidad;

var builder = WebApplication.CreateBuilder(args);

var cadenaConexion = builder.Configuration.GetConnectionString("Portal")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:Portal.");

builder.Services.AgregarPersistencia(cadenaConexion);
builder.Services.AgregarSeguridadPortal(builder.Configuration);
builder.Services.AddProblemDetails();

builder.Services.Configure<OpcionesAlmacenamiento>(builder.Configuration.GetSection(OpcionesAlmacenamiento.Seccion));
builder.Services.AddSingleton<IAlmacenArchivos, AlmacenArchivosLocal>();
var tamanoMaximoArchivo = builder.Configuration.GetValue("Almacenamiento:TamanoMaximoBytes", new OpcionesAlmacenamiento().TamanoMaximoBytes);
// Cuerpo pequeno por defecto; solo la carga de archivos lo amplia (IHttpMaxRequestBodySizeFeature en su endpoint).
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 1024 * 1024);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
{
    o.BufferBody = false;
    o.MemoryBufferThreshold = 64 * 1024;
    o.MultipartBodyLengthLimit = tamanoMaximoArchivo + AdminArchivosEndpoints.SobranteMultipartBytes;
});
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
var limitePublico = builder.Configuration.GetValue("RateLimit:Publico:PermitLimit", 120);
var ventanaPublico = TimeSpan.FromSeconds(builder.Configuration.GetValue("RateLimit:Publico:VentanaSegundos", 60));
var limiteCsv = builder.Configuration.GetValue("RateLimit:Csv:PermitLimit", 60);
var ventanaCsv = TimeSpan.FromSeconds(builder.Configuration.GetValue("RateLimit:Csv:VentanaSegundos", 60));
builder.Services.Configure<OpcionesVistaCsv>(builder.Configuration.GetSection(OpcionesVistaCsv.Seccion));
builder.Services.AddSingleton<CacheVistaCsv>();
builder.Services.AddSingleton<LimitadorVistaCsv>();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(PublicoEndpoints.PoliticaLimite, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limitePublico,
            Window = ventanaPublico,
            QueueLimit = 0,
            AutoReplenishment = true,
        }));
    // Vista tabular de CSV: mas estricta que la publica general (reemplaza a esa politica en ese endpoint).
    o.AddPolicy(PublicoEndpoints.PoliticaLimiteCsv, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limiteCsv,
            Window = ventanaCsv,
            QueueLimit = 0,
            AutoReplenishment = true,
        }));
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
            codigo = "limite_peticiones",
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

var mfaObligatorio = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<TransparenciaPuertoAdela.Security.Identidad.OpcionesSeguridad>>().Value.MfaObligatorio;
TransparenciaPuertoAdela.Security.Identidad.GuardiaMfa.Validar(mfaObligatorio, app.Environment.EnvironmentName);
if (!mfaObligatorio)
{
    app.Logger.LogWarning(
        "ATENCION: Seguridad:MfaObligatorio=false. El login administrativo NO exige codigo MFA. " +
        "Uso permitido solo en entorno local; en produccion debe ser true.");
}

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

    using (var scope = app.Services.CreateScope())
    {
        await SembradorModulos.EjecutarAsync(scope.ServiceProvider.GetRequiredService<PortalDbContext>(),
            scope.ServiceProvider.GetRequiredService<TimeProvider>());
        await SembradorContenidos.EjecutarAsync(scope.ServiceProvider.GetRequiredService<PortalDbContext>(),
            scope.ServiceProvider.GetRequiredService<TimeProvider>());
    }
}

app.UseExceptionHandler();
app.Use(async (ctx, next) =>
{
    ctx.Response.OnStarting(() =>
    {
        var h = ctx.Response.Headers;
        // Valores por defecto: un endpoint puede fijar los suyos (visor en linea de archivos publicos).
        h["X-Content-Type-Options"] = "nosniff";
        h["Referrer-Policy"] = "no-referrer";
        h["Cache-Control"] = "no-store";
        if (!h.ContainsKey("X-Frame-Options"))
        {
            h["X-Frame-Options"] = "DENY";
        }

        if (!h.ContainsKey("Content-Security-Policy"))
        {
            h["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        }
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
api.MapAdminModulos();
api.MapAdminContenidos();
api.MapAdminArchivos();
api.MapAdminPublicaciones();
api.MapPublico();

await app.RunAsync();

public partial class Program;
