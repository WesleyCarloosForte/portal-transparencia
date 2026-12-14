using Microsoft.AspNetCore.Identity;
using Paramore.Brighter;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Resultados;
using TransparenciaPuertoAdela.Persistence.Identidad;

namespace TransparenciaPuertoAdela.Security.Casos;

public sealed class CerrarSesionHandler(
    SignInManager<ApplicationUser> signInManager,
    IAuditoriaRepositorio auditoria) : RequestHandlerAsync<CerrarSesionCommand>
{
    public override async Task<CerrarSesionCommand> HandleAsync(CerrarSesionCommand cmd, CancellationToken ct = default)
    {
        await signInManager.SignOutAsync();
        await auditoria.RegistrarAsync(new AuditoriaEvento
        {
            ActorId = cmd.ActorId,
            ActorEmail = cmd.ActorEmail,
            Accion = AccionesAuditoria.Logout,
            Resultado = ResultadoAuditoria.Ok,
            Entidad = "usuarios",
            EntidadId = cmd.ActorId?.ToString(),
            Ip = cmd.Contexto.Ip,
            UserAgent = cmd.Contexto.UserAgent,
        }, ct);
        cmd.Resultado = Resultado<SinValor>.Ok(SinValor.Instancia);
        return await base.HandleAsync(cmd, ct);
    }
}
