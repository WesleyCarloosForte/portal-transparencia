using System.Text.Json;
using System.Text.Json.Serialization;

namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>
/// Copia inmutable de una version (metadatos, modulos y archivos). Es lo unico que lee el publico.
/// No contiene actores ni emails. Se serializa a <c>jsonb</c>.
/// </summary>
public sealed record SnapshotPublicacion(
    int Version,
    string Titulo,
    string? Resumen,
    string? Referencia,
    string? Procedencia,
    string? TipoDocumento,
    string? Dependencia,
    DateOnly? FechaDocumento,
    string? TipoPeriodo,
    int? AnioPeriodo,
    int? NumeroPeriodo,
    IReadOnlyList<SnapshotModulo> Modulos,
    IReadOnlyList<SnapshotArchivo> Archivos)
{
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public string ToJson() => JsonSerializer.Serialize(this, Opciones);

    public static SnapshotPublicacion Desde(string json) =>
        JsonSerializer.Deserialize<SnapshotPublicacion>(json, Opciones)
        ?? throw new InvalidOperationException("Snapshot vacio.");
}
