using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Paramore.Brighter;
using Paramore.Brighter.Extensions.DependencyInjection;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Persistence;
using TransparenciaPuertoAdela.Persistence.Identidad;
using TransparenciaPuertoAdela.Security.Autorizacion;
using TransparenciaPuertoAdela.Security.Casos;
using TransparenciaPuertoAdela.Security.Usuarios;

namespace TransparenciaPuertoAdela.Security.Identidad;

public static class SeguridadServiceCollectionExtensions
{
    public const string NombreCookieSesion = "portal.sid";

    public static IServiceCollection AgregarSeguridadPortal(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<OpcionesMfa>(config.GetSection(OpcionesMfa.Seccion));
        services.Configure<OpcionesSeguridad>(config.GetSection(OpcionesSeguridad.Seccion));

        services.AddDataProtection()
            .SetApplicationName("TransparenciaPuertoAdela")
            .PersistKeysToDbContext<PortalDbContext>();

        services.AddIdentity<ApplicationUser, ApplicationRole>(o =>
            {
                o.Password.RequiredLength = 12;
                o.Password.RequiredUniqueChars = 4;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.Lockout.AllowedForNewUsers = true;
                o.User.RequireUniqueEmail = true;
                o.SignIn.RequireConfirmedEmail = false;
            })
            .AddEntityFrameworkStores<PortalDbContext>()
            .AddClaimsPrincipalFactory<PortalClaimsPrincipalFactory>()
            .AddDefaultTokenProviders();

        services.TryAddSingleton(TimeProvider.System);
        services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
        services.AddOptions<SecurityStampValidatorOptions>()
            .Configure<TimeProvider>((opciones, reloj) => opciones.TimeProvider = reloj);
        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<TimeProvider>((opciones, reloj) => opciones.TimeProvider = reloj)
            .Configure<IHostEnvironment>((opciones, entorno) =>
                opciones.Cookie.SecurePolicy = entorno.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always);
        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = NombreCookieSesion;
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.Cookie.Path = "/";
            o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            o.SlidingExpiration = true;
            o.Events.OnRedirectToLogin = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            o.Events.OnRedirectToAccessDenied = ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        // Una sesion iniciada sin MFA deja de ser valida en cuanto MFA vuelve a ser obligatorio.
        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .PostConfigure<IOptions<OpcionesSeguridad>>((o, seguridad) =>
            {
                var previo = o.Events.OnValidatePrincipal;
                o.Events.OnValidatePrincipal = async ctx =>
                {
                    if (seguridad.Value.MfaObligatorio && ctx.Principal?.HasClaim(c => c.Type == ClaimsPortal.SesionSinMfa) == true)
                    {
                        ctx.RejectPrincipal();
                        await ctx.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                        return;
                    }

                    await previo(ctx);
                };
            });

        services.AddSingleton<IAuthorizationHandler, PermisoAuthorizationHandler>();
        services.AddAuthorization(o =>
        {
            foreach (var permiso in Permisos.Todos)
            {
                o.AddPolicy(permiso, p => p.RequireAuthenticatedUser().AddRequirements(new PermisoRequirement(permiso)));
            }
        });

        services.AddBrighter(o => o.HandlerLifetime = ServiceLifetime.Scoped)
            .AutoFromAssemblies([typeof(IniciarSesionHandler).Assembly, typeof(TransparenciaPuertoAdela.Domain.Casos.CrearModuloHandler).Assembly]);

        var descriptorBrighter = services.LastOrDefault(d => d.ServiceType == typeof(IAmACommandProcessor));
        if (descriptorBrighter?.ImplementationFactory is { } fabricaBrighter)
        {
            services.Remove(descriptorBrighter);
            services.AddSingleton<CicloVidaLoggerBrighter>();
            services.AddSingleton(sp =>
            {
                _ = sp.GetRequiredService<CicloVidaLoggerBrighter>();
                return (IAmACommandProcessor)fabricaBrighter(
                    new ProveedorServiciosBrighter(sp, LoggerFactoryBrighterEstable.Instancia));
            });
        }

        services.AddScoped<ConsultaUsuarios>();
        return services;
    }
}
