namespace TransparenciaPuertoAdela.Contracts.Auth;

/// <summary>
/// RequiereMfa = true y Usuario nulo: credenciales validas, falta enviar codigoMfa (sin sesion).
/// RequiereConfigurarMfa = true: sesion iniciada pero limitada hasta activar MFA.
/// </summary>
public sealed record LoginResponse(bool RequiereMfa, bool RequiereConfigurarMfa, UsuarioSesionDto? Usuario);
