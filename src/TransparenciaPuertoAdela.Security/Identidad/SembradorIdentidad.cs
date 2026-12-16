using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Persistence;
using TransparenciaPuertoAdela.Persistence.Identidad;
using TransparenciaPuertoAdela.Persistence.Migracion;

namespace TransparenciaPuertoAdela.Security.Identidad;

/// <summary>Crea los roles y, si no existe, el primer superadministrador desde ADMIN_EMAIL / ADMIN_PASSWORD.</summary>
public static class SembradorIdentidad
{
    public static async Task EjecutarAsync(IServiceProvider servicios, CancellationToken ct = default)
    {
        // El lock usa su propio contexto/conexion; la siembra usa los servicios del scope en otras conexiones.
        using var scopeLock = servicios.CreateScope();
        var dbLock = scopeLock.ServiceProvider.GetRequiredService<PortalDbContext>();
        await dbLock.EjecutarBajoAdvisoryLockAsync(() => SembrarAsync(servicios, ct), ct);
    }

    private static async Task SembrarAsync(IServiceProvider servicios, CancellationToken ct)
    {
        using var scope = servicios.CreateScope();
        var sp = scope.ServiceProvider;
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("SembradorIdentidad");
        var roleManager = sp.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var config = sp.GetRequiredService<IConfiguration>();

        foreach (var rol in Roles.Todos)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                var r = await roleManager.CreateAsync(new ApplicationRole(rol));
                if (!r.Succeeded && !r.Errors.Any(e => e.Code == "DuplicateRoleName"))
                {
                    throw new InvalidOperationException($"No se pudo crear el rol {rol}.");
                }
            }
        }

        var email = config["ADMIN_EMAIL"];
        var password = config["ADMIN_PASSWORD"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            log.LogInformation("ADMIN_EMAIL/ADMIN_PASSWORD no definidos: no se siembra superadministrador.");
            return;
        }

        if (await userManager.FindByEmailAsync(email.Trim()) is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email.Trim(),
            Email = email.Trim(),
            EmailConfirmed = true,
            Nombre = "Superadministrador",
            Activo = true,
            CreadoEnUtc = sp.GetRequiredService<TimeProvider>().GetUtcNow(),
        };
        var creado = await userManager.CreateAsync(user, password);
        if (!creado.Succeeded)
        {
            if (creado.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail"))
            {
                return; // otra instancia lo creo primero
            }

            var codigos = string.Join(',', creado.Errors.Select(e => e.Code));
            throw new InvalidOperationException($"ADMIN_PASSWORD no cumple la politica de contrasenas ({codigos}).");
        }

        await userManager.AddToRoleAsync(user, Roles.SuperadministradorTecnico);
        await sp.GetRequiredService<IAuditoriaRepositorio>().RegistrarAsync(new AuditoriaEvento
        {
            ActorEmail = user.Email,
            Accion = AccionesAuditoria.SeedSuperadmin,
            Resultado = ResultadoAuditoria.Ok,
            Entidad = "usuarios",
            EntidadId = user.Id.ToString(),
            Detalle = "seed inicial; MFA obligatorio en el primer login",
        }, ct);
        log.LogInformation("Superadministrador inicial creado.");
    }
}
