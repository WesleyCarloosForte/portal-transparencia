namespace TransparenciaPuertoAdela.Contracts.Admin;

/// <summary>Alta de usuario: el admin define la contrasena inicial (minimo 12 caracteres).</summary>
public sealed record CrearUsuarioRequest(string? Email, string? Nombre, string? Password, IReadOnlyList<string>? Roles);
