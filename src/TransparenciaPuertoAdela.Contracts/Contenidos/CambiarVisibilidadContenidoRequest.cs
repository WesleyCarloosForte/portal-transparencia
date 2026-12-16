namespace TransparenciaPuertoAdela.Contracts.Contenidos;

public sealed record CambiarVisibilidadContenidoRequest(bool Visible, int VersionEsperada);
