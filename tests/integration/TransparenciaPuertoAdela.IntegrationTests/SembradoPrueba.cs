using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TransparenciaPuertoAdela.Persistence.Identidad;

namespace TransparenciaPuertoAdela.IntegrationTests;

public static class SembradoPrueba
{
    /// <summary>Crea un usuario con rol; si activarMfa, devuelve la clave TOTP compartida.</summary>
    public static async Task<(string Email, string? ClaveMfa)> CrearUsuarioAsync(
        PortalFactory fabrica, string rol, bool activarMfa = false, string? email = null)
    {
        email ??= $"{rol}-{Guid.NewGuid():N}@test.local";
        using var scope = fabrica.Services.CreateScope();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Nombre = "Usuario " + rol,
            Activo = true,
            CreadoEnUtc = DateTimeOffset.UtcNow,
        };
        var r = await um.CreateAsync(user, PortalFactory.PasswordUsuarios);
        Assert.True(r.Succeeded, string.Join(';', r.Errors.Select(e => e.Code)));
        Assert.True((await um.AddToRoleAsync(user, rol)).Succeeded);

        string? clave = null;
        if (activarMfa)
        {
            await um.ResetAuthenticatorKeyAsync(user);
            clave = await um.GetAuthenticatorKeyAsync(user);
            await um.SetTwoFactorEnabledAsync(user, true);
        }

        return (email, clave);
    }

    /// <summary>Inicia sesion (con MFA si corresponde) y devuelve el cliente autenticado.</summary>
    public static async Task<ClienteApi> IniciarSesionAsync(PortalFactory fabrica, string email, string? claveMfa = null)
    {
        var cliente = new ClienteApi(fabrica);
        var codigo = claveMfa is null ? null : Totp.Generar(claveMfa);
        var r = await cliente.LoginAsync(email, PortalFactory.PasswordUsuarios, codigo);
        Assert.Equal(System.Net.HttpStatusCode.OK, r.StatusCode);
        return cliente;
    }
}
