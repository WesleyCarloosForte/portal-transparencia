namespace TransparenciaPuertoAdela.Contracts.Auth;

public sealed record LoginRequest(string? Email, string? Password, string? CodigoMfa);
