namespace TransparenciaPuertoAdela.Contracts.Modulos;

public sealed record ModuloLetraPublicaDto(
    Guid Id,
    string Letra,
    string Titulo,
    int Orden,
    int TotalPublicaciones);
