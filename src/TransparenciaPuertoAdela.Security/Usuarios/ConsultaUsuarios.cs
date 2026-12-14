using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Contracts.Admin;
using TransparenciaPuertoAdela.Contracts.Auth;
using TransparenciaPuertoAdela.Contracts.Common;
using TransparenciaPuertoAdela.Persistence;
using TransparenciaPuertoAdela.Security.Autorizacion;

namespace TransparenciaPuertoAdela.Security.Usuarios;

/// <summary>Consultas de solo lectura (sin comando): listado de usuarios y datos de sesion.</summary>
public sealed class ConsultaUsuarios(PortalDbContext db, TimeProvider reloj)
{
    public const int MaxTamano = 100;

    public async Task<PagedResult<UsuarioDto>> ListarAsync(int pagina, int tamano, CancellationToken ct)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, MaxTamano);

        var total = await db.Users.CountAsync(ct);
        var pag = await db.Users.AsNoTracking()
            .OrderBy(u => u.Email).ThenBy(u => u.Id)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .ToListAsync(ct);

        var ids = pag.Select(u => u.Id).ToList();
        var roles = await (from ur in db.UserRoles.AsNoTracking()
                           join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                           where ids.Contains(ur.UserId)
                           select new { ur.UserId, r.Name }).ToListAsync(ct);
        var porUsuario = roles.GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.Name!).Order(StringComparer.Ordinal).ToList());

        var ahora = reloj.GetUtcNow();
        var items = pag.Select(u => new UsuarioDto(
            u.Id, u.Email ?? string.Empty, u.Nombre,
            porUsuario.GetValueOrDefault(u.Id, []),
            u.Activo, u.TwoFactorEnabled,
            u.LockoutEnd is { } fin && fin > ahora ? fin : null,
            u.CreadoEnUtc)).ToList();
        return new PagedResult<UsuarioDto>(items, total, pagina, tamano);
    }

    public async Task<MeResponse?> ObtenerMeAsync(Guid id, bool mfaPendiente, CancellationToken ct)
    {
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.Activo, ct);
        if (u is null)
        {
            return null;
        }

        var roles = await (from ur in db.UserRoles.AsNoTracking()
                           join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
                           where ur.UserId == id
                           select r.Name!).ToListAsync(ct);
        roles.Sort(StringComparer.Ordinal);
        // Con MFA pendiente no se exponen permisos: la UI debe llevar al usuario a configurar MFA.
        var permisos = mfaPendiente ? [] : MapaPermisos.PermisosDe(roles);
        return new MeResponse(u.Id, u.Email ?? string.Empty, u.Nombre, roles, permisos, u.TwoFactorEnabled);
    }
}
