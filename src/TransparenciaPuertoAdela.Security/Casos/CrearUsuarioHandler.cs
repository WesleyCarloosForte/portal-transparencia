using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Admin;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Resultados;
using TransparenciaPuertoAdela.Persistence;
using TransparenciaPuertoAdela.Persistence.Identidad;

namespace TransparenciaPuertoAdela.Security.Casos;

public sealed class CrearUsuarioHandler(
    UserManager<ApplicationUser> userManager,
    PortalDbContext db,
    IAuditoriaRepositorio auditoria,
    TimeProvider reloj) : RequestHandlerAsync<CrearUsuarioCommand>
{
    public override async Task<CrearUsuarioCommand> HandleAsync(CrearUsuarioCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<UsuarioDto>> EjecutarAsync(CrearUsuarioCommand cmd, CancellationToken ct)
    {
        var s = cmd.Solicitud;
        var errores = new Dictionary<string, string[]>();
        var email = s.Email?.Trim() ?? string.Empty;
        var nombre = s.Nombre?.Trim() ?? string.Empty;
        var roles = (s.Roles ?? []).Distinct(StringComparer.Ordinal).ToList();

        if (!EmailValido(email))
        {
            errores["email"] = ["Email invalido."];
        }

        if (nombre.Length is 0 or > 200)
        {
            errores["nombre"] = ["El nombre es obligatorio (maximo 200 caracteres)."];
        }

        if (string.IsNullOrEmpty(s.Password))
        {
            errores["password"] = ["La contrasena es obligatoria."];
        }

        if (roles.Count == 0)
        {
            errores["roles"] = ["Debe asignar al menos un rol."];
        }
        else if (roles.Any(r => !Roles.Todos.Contains(r)))
        {
            errores["roles"] = ["Hay roles desconocidos."];
        }

        if (errores.Count > 0)
        {
            return Resultado<UsuarioDto>.Falla(EstadoResultado.Invalido, "Datos invalidos.", errores);
        }

        // Anti-escalada: solo un superadministrador puede crear otro superadministrador.
        if (roles.Contains(Roles.SuperadministradorTecnico) && !cmd.RolesActor.Contains(Roles.SuperadministradorTecnico))
        {
            await RegistrarAsync(cmd, null, AccionesAuditoria.UsuarioCreacionRechazada, ResultadoAuditoria.Fallo,
                "escalada_superadmin", ct);
            return Resultado<UsuarioDto>.Falla(EstadoResultado.Prohibido,
                "Solo un superadministrador puede asignar ese rol.");
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return Resultado<UsuarioDto>.Falla(EstadoResultado.Conflicto, "Ya existe un usuario con ese email.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Nombre = nombre,
            Activo = true,
            CreadoEnUtc = reloj.GetUtcNow(),
        };

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var creado = await userManager.CreateAsync(user, s.Password!);
        if (!creado.Succeeded)
        {
            var duplicado = creado.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail");
            return duplicado
                ? Resultado<UsuarioDto>.Falla(EstadoResultado.Conflicto, "Ya existe un usuario con ese email.")
                : Resultado<UsuarioDto>.Falla(EstadoResultado.Invalido, "Datos invalidos.",
                    creado.Errors.AErrores("password"));
        }

        var rolesOk = await userManager.AddToRolesAsync(user, roles);
        if (!rolesOk.Succeeded)
        {
            return Resultado<UsuarioDto>.Falla(EstadoResultado.Invalido, "Datos invalidos.",
                rolesOk.Errors.AErrores("roles"));
        }

        await RegistrarAsync(cmd, user, AccionesAuditoria.UsuarioCreado, ResultadoAuditoria.Ok,
            $"roles={string.Join(',', roles.Order(StringComparer.Ordinal))}", ct);
        await tx.CommitAsync(ct);

        return Resultado<UsuarioDto>.Ok(new UsuarioDto(
            user.Id, user.Email!, user.Nombre, roles.Order(StringComparer.Ordinal).ToList(),
            user.Activo, user.TwoFactorEnabled, null, user.CreadoEnUtc));
    }

    private static bool EmailValido(string email)
    {
        if (email.Length is 0 or > 256 || !MailAddress.TryCreate(email, out var direccion))
        {
            return false;
        }

        return string.Equals(direccion.Address, email, StringComparison.OrdinalIgnoreCase);
    }

    private Task RegistrarAsync(CrearUsuarioCommand cmd, ApplicationUser? creado, string accion, string resultado,
        string detalle, CancellationToken ct) =>
        auditoria.RegistrarAsync(new AuditoriaEvento
        {
            ActorId = cmd.ActorId,
            ActorEmail = cmd.ActorEmail,
            Accion = accion,
            Resultado = resultado,
            Entidad = "usuarios",
            EntidadId = creado?.Id.ToString(),
            Ip = cmd.Contexto.Ip,
            UserAgent = cmd.Contexto.UserAgent,
            Detalle = detalle,
        }, ct);
}
