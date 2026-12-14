using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Auth;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class IniciarSesionCommand(string? email, string? password, string? codigoMfa, ContextoSolicitud contexto)
    : Command(Id.Random())
{
    public string? Email { get; } = email;
    public string? Password { get; } = password;
    public string? CodigoMfa { get; } = codigoMfa;
    public ContextoSolicitud Contexto { get; } = contexto;
    public Resultado<LoginResponse>? Resultado { get; set; }
}
