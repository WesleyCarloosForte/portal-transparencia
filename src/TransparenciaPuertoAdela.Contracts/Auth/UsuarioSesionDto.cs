namespace TransparenciaPuertoAdela.Contracts.Auth;

public sealed record UsuarioSesionDto(Guid Id, string Email, string Nombre, IReadOnlyList<string> Roles);
