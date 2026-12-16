namespace TransparenciaPuertoAdela.Contracts.Auth;

public sealed record MeResponse(
    Guid Id,
    string Email,
    string Nombre,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permisos,
    bool MfaHabilitado);
