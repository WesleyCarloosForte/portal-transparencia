namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <param name="Mes">1..12: solo publicaciones de periodo mensual con ese numero.</param>
/// <param name="ExcluirModuloSlug">Deja fuera las publicaciones que pertenezcan a ese modulo (tambien en totales y conteos).</param>
/// <param name="Orden"><see cref="OrdenPublicaciones"/>; nulo equivale a periodo.</param>
public sealed record FiltroPublicacionesPublicas(
    int Pagina = 1,
    int Tamano = 20,
    string? ModuloSlug = null,
    string? TipoDocumento = null,
    int? AnioPeriodo = null,
    int? NumeroPeriodo = null,
    string? Dependencia = null,
    string? Q = null,
    int? Mes = null,
    string? Orden = null,
    string? ExcluirModuloSlug = null,
    string? Letra = null);
