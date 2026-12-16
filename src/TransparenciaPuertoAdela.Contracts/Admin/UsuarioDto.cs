namespace TransparenciaPuertoAdela.Contracts.Admin;

public sealed record UsuarioDto(
    Guid Id,
    string Email,
    string Nombre,
    IReadOnlyList<string> Roles,
    bool Activo,
    bool MfaHabilitado,
    DateTimeOffset? BloqueadoHastaUtc,
    DateTimeOffset CreadoEnUtc);
