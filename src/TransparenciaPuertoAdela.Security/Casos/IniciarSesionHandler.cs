using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Auth;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Resultados;
using TransparenciaPuertoAdela.Persistence.Identidad;
using TransparenciaPuertoAdela.Security.Autorizacion;
using TransparenciaPuertoAdela.Security.Identidad;

namespace TransparenciaPuertoAdela.Security.Casos;

public sealed class IniciarSesionHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IAuditoriaRepositorio auditoria,
    IOptions<OpcionesSeguridad> seguridad) : RequestHandlerAsync<IniciarSesionCommand>
{
    private static readonly ApplicationUser UsuarioFicticio = new() { UserName = "ficticio" };

    private static readonly string HashFicticio =
        new PasswordHasher<ApplicationUser>().HashPassword(UsuarioFicticio, Guid.NewGuid().ToString("N"));

    public override async Task<IniciarSesionCommand> HandleAsync(IniciarSesionCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<LoginResponse>> EjecutarAsync(IniciarSesionCommand cmd, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(cmd.Email) || string.IsNullOrEmpty(cmd.Password))
        {
            return Resultado<LoginResponse>.Falla(EstadoResultado.Invalido, "Email y contrasena son obligatorios.");
        }

        var user = await userManager.FindByEmailAsync(cmd.Email.Trim());
        if (user is null || !user.Activo)
        {
            // Costo de hash equivalente para no filtrar existencia de usuarios por tiempo.
            userManager.PasswordHasher.VerifyHashedPassword(UsuarioFicticio, HashFicticio, cmd.Password);
            await RegistrarAsync(cmd, user, AccionesAuditoria.LoginFallido, ResultadoAuditoria.Fallo,
                user is null ? "usuario_desconocido" : "usuario_inactivo", ct);
            return Resultado<LoginResponse>.Falla(EstadoResultado.NoAutenticado, "Credenciales invalidas.");
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            await RegistrarAsync(cmd, user, AccionesAuditoria.LoginBloqueado, ResultadoAuditoria.Fallo, "cuenta_bloqueada", ct);
            return Resultado<LoginResponse>.Falla(EstadoResultado.Bloqueado, "Cuenta bloqueada temporalmente.");
        }

        if (!await userManager.CheckPasswordAsync(user, cmd.Password))
        {
            return await FalloAsync(cmd, user, "password_invalido", ct);
        }

        var mfaObligatorio = seguridad.Value.MfaObligatorio;
        if (mfaObligatorio && user.TwoFactorEnabled)
        {
            if (string.IsNullOrWhiteSpace(cmd.CodigoMfa))
            {
                // Password correcto pero falta el segundo factor: sin sesion, sin reiniciar el contador.
                return Resultado<LoginResponse>.Ok(new LoginResponse(true, false, null));
            }

            var codigo = cmd.CodigoMfa.Replace(" ", string.Empty).Replace("-", string.Empty);
            var valido = await userManager.VerifyTwoFactorTokenAsync(
                user, userManager.Options.Tokens.AuthenticatorTokenProvider, codigo);
            if (!valido)
            {
                return await FalloAsync(cmd, user, "mfa_invalido", ct);
            }
        }

        await userManager.ResetAccessFailedCountAsync(user);
        await signInManager.SignInAsync(user, isPersistent: false);

        var roles = (await userManager.GetRolesAsync(user)).OrderBy(r => r, StringComparer.Ordinal).ToList();
        var configurarMfa = mfaObligatorio && MapaPermisos.RequiereMfa(roles) && !user.TwoFactorEnabled;
        await RegistrarAsync(cmd, user, AccionesAuditoria.LoginOk, ResultadoAuditoria.Ok,
            mfaObligatorio ? $"mfa={(user.TwoFactorEnabled ? "si" : "no")}" : "sin_mfa;Seguridad:MfaObligatorio=false", ct);
        return Resultado<LoginResponse>.Ok(new LoginResponse(
            false, configurarMfa, new UsuarioSesionDto(user.Id, user.Email!, user.Nombre, roles)));
    }

    private async Task<Resultado<LoginResponse>> FalloAsync(
        IniciarSesionCommand cmd, ApplicationUser user, string motivo, CancellationToken ct)
    {
        await userManager.AccessFailedAsync(user);
        if (await userManager.IsLockedOutAsync(user))
        {
            await RegistrarAsync(cmd, user, AccionesAuditoria.LoginBloqueado, ResultadoAuditoria.Fallo,
                $"{motivo};bloqueo_activado", ct);
            return Resultado<LoginResponse>.Falla(EstadoResultado.Bloqueado, "Cuenta bloqueada temporalmente.");
        }

        await RegistrarAsync(cmd, user, AccionesAuditoria.LoginFallido, ResultadoAuditoria.Fallo, motivo, ct);
        return Resultado<LoginResponse>.Falla(EstadoResultado.NoAutenticado, "Credenciales invalidas.");
    }

    private Task RegistrarAsync(IniciarSesionCommand cmd, ApplicationUser? user, string accion, string resultado,
        string detalle, CancellationToken ct) =>
        auditoria.RegistrarAsync(new AuditoriaEvento
        {
            ActorId = user?.Id,
            ActorEmail = user?.Email ?? cmd.Email?.Trim(),
            Accion = accion,
            Resultado = resultado,
            Entidad = "usuarios",
            EntidadId = user?.Id.ToString(),
            Ip = cmd.Contexto.Ip,
            UserAgent = cmd.Contexto.UserAgent,
            Detalle = detalle,
        }, ct);
}
