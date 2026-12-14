namespace TransparenciaPuertoAdela.Contracts.Auth;

public sealed record MfaConfigurarResponse(string ClaveCompartida, string UriAutenticador);
