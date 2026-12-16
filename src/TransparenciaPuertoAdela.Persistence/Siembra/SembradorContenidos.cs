using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Domain.Contenidos;
using TransparenciaPuertoAdela.Persistence.Migracion;

namespace TransparenciaPuertoAdela.Persistence.Siembra;

/// <summary>
/// Siembra idempotente de los textos institucionales iniciales. Solo agrega claves que nunca existieron: no pisa
/// ediciones ni repone lo que se oculto desde el panel. Textos neutrales: sin requisitos, costos, plazos, areas ni nombres.
/// </summary>
public static class SembradorContenidos
{
    private sealed record Semilla(string Clave, string Grupo, string? Categoria, string Titulo, string Texto, string? Enlace, bool Pendiente, int Orden);

    private static readonly Semilla[] Semillas =
    [
        new("servicio-impuesto-inmobiliario", GruposContenido.Servicio, "Tributos", "Impuesto inmobiliario",
            "Información general sobre el impuesto inmobiliario municipal.", null, true, 1),
        new("servicio-patente-comercial", GruposContenido.Servicio, "Tributos", "Patente comercial",
            "Información general sobre la patente comercial municipal.", null, true, 2),
        new("servicio-licencia-de-conducir", GruposContenido.Servicio, "Tránsito", "Licencia de conducir",
            "Información general sobre la licencia de conducir.", null, true, 3),
        new("servicio-obras-y-construcciones", GruposContenido.Servicio, "Obras", "Obras y construcciones",
            "Información general sobre obras y construcciones en el distrito.", null, true, 4),
        new("servicio-consultas-y-solicitudes", GruposContenido.Servicio, "Ciudadanía", "Consultas y solicitudes",
            "Canal para realizar consultas y solicitudes a la municipalidad.", null, true, 5),
        new("servicio-documentos-municipales", GruposContenido.Servicio, "Ciudadanía", "Documentos municipales",
            "Acceso a los documentos municipales publicados.", "/transparencia", false, 6),

        new("autoridad-intendencia-municipal", GruposContenido.Autoridad, null, "Intendencia Municipal",
            "Órgano ejecutivo de la municipalidad.", null, true, 1),
        new("autoridad-junta-municipal", GruposContenido.Autoridad, null, "Junta Municipal",
            "Órgano deliberativo y legislativo de la municipalidad.", null, true, 2),

        // Fuente de los textos de "ciudad": noticia municipal del 14/06/2025 "El Distrito de Puerto Adela cumple su 7mo.
        // Aniversario de Emancipación!" (https://puertoadela.gov.py/2025/06/14/el-distrito-de-puerto-adela-cumple-su-7mo-aniversario-de-emancipacion/).
        new("ciudad-puerto-adela", GruposContenido.Ciudad, null, "Puerto Adela",
            "Puerto Adela, departamento de Canindeyú, Paraguay.", null, false, 1),
        new("ciudad-aniversario", GruposContenido.Ciudad, null, "7.º aniversario del distrito",
            "El sitio municipal publicó el 14/06/2025 el 7.º aniversario del distrito.", null, false, 2),

        new("contacto-direccion", GruposContenido.Contacto, null, "Dirección", string.Empty, null, true, 1),
        new("contacto-correo", GruposContenido.Contacto, null, "Correo", string.Empty, null, true, 2),
        new("contacto-telefono", GruposContenido.Contacto, null, "Teléfono", string.Empty, null, true, 3),
        new("contacto-horario", GruposContenido.Contacto, null, "Horario", string.Empty, null, true, 4),
    ];

    /// <summary>Actor de sistema de la siembra (no es un usuario).</summary>
    public static readonly Guid ActorSistema = Guid.Empty;

    public static async Task EjecutarAsync(PortalDbContext db, TimeProvider reloj, CancellationToken ct = default)
    {
        await db.EjecutarBajoAdvisoryLockAsync(async () =>
        {
            var existentes = (await db.ContenidosInstitucionales.Select(c => c.Clave).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
            var ahora = reloj.GetUtcNow();
            var nuevos = false;
            foreach (var s in Semillas.Where(s => !existentes.Contains(s.Clave)))
            {
                var r = ContenidoInstitucional.Crear(s.Clave, s.Grupo, s.Categoria, s.Titulo, s.Texto, s.Enlace, s.Pendiente,
                    s.Orden, visible: true, ActorSistema, ahora);
                db.ContenidosInstitucionales.Add(r.Valor ?? throw new InvalidOperationException($"Semilla invalida: {s.Clave}"));
                nuevos = true;
            }

            if (nuevos)
            {
                await db.SaveChangesAsync(ct);
            }
        }, ct);
    }
}
