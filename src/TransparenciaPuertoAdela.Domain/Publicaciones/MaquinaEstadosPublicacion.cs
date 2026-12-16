using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>
/// Maquina de estados pura (sin permisos, sin I/O). Una transicion invalida devuelve un error tipado y no cambia nada.
/// Sin regla de dos personas ni motivo obligatorio (D2, D5, D9). <c>approved -> draft</c> no existe (C2).
/// </summary>
public static class MaquinaEstadosPublicacion
{
    public static ResultadoDominio<Transicion> Evaluar(EstadoPublicacion actual, AccionPublicacion accion)
    {
        if (actual == EstadoPublicacion.Archived)
        {
            return Falla(CodigoError.EstadoTerminal, "La ficha esta archivada; no admite mas cambios.");
        }

        return (accion, actual) switch
        {
            (AccionPublicacion.Editar, EstadoPublicacion.Draft) =>
                Ok(EstadoPublicacion.Draft, EventosRevision.Editada, incrementa: false),
            (AccionPublicacion.Editar, EstadoPublicacion.Rejected) =>
                Ok(EstadoPublicacion.Draft, EventosRevision.NuevaVersion, incrementa: true),
            (AccionPublicacion.NuevaVersion, EstadoPublicacion.Published) =>
                Ok(EstadoPublicacion.Draft, EventosRevision.NuevaVersion, incrementa: true),
            (AccionPublicacion.NuevaVersion, _) =>
                Falla(CodigoError.TrabajoAbierto, "Ya hay una version de trabajo abierta; solo se crea una nueva desde una ficha publicada."),
            (AccionPublicacion.EnviarRevision, EstadoPublicacion.Draft) =>
                Ok(EstadoPublicacion.InReview, EventosRevision.Enviada, incrementa: false),
            (AccionPublicacion.Aprobar, EstadoPublicacion.InReview) =>
                Ok(EstadoPublicacion.Approved, EventosRevision.Aprobada, incrementa: false),
            (AccionPublicacion.Rechazar, EstadoPublicacion.InReview or EstadoPublicacion.Approved) =>
                Ok(EstadoPublicacion.Rejected, EventosRevision.Rechazada, incrementa: false),
            (AccionPublicacion.Publicar, EstadoPublicacion.Approved) =>
                Ok(EstadoPublicacion.Published, EventosRevision.Publicada, incrementa: false),
            (AccionPublicacion.Archivar, _) =>
                Ok(EstadoPublicacion.Archived, EventosRevision.Archivada, incrementa: false),
            _ => Falla(CodigoError.TransicionInvalida,
                $"No se puede ejecutar {accion} desde el estado {actual.Texto()}."),
        };
    }

    private static ResultadoDominio<Transicion> Ok(EstadoPublicacion nuevo, string evento, bool incrementa) =>
        ResultadoDominio<Transicion>.Ok(new Transicion(nuevo, evento, incrementa));

    private static ResultadoDominio<Transicion> Falla(CodigoError codigo, string mensaje) =>
        ResultadoDominio<Transicion>.Falla(codigo, mensaje);
}
