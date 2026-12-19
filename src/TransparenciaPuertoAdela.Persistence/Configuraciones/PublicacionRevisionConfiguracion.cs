using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

/// <summary>Historial append-only: el trigger de la migracion rechaza UPDATE, DELETE y TRUNCATE.</summary>
public sealed class PublicacionRevisionConfiguracion : IEntityTypeConfiguration<PublicacionRevision>
{
    public const string SqlTipoPeriodo = "snapshot->>'tipoPeriodo'";

    public const string SqlFechaDocumentoNum =
        "CASE WHEN snapshot->>'fechaDocumento' ~ '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' THEN " +
        "substr(snapshot->>'fechaDocumento', 1, 4)::integer * 10000 + substr(snapshot->>'fechaDocumento', 6, 2)::integer * 100 + " +
        "substr(snapshot->>'fechaDocumento', 9, 2)::integer END";

    public void Configure(EntityTypeBuilder<PublicacionRevision> b)
    {
        b.ToTable("publicaciones_revisiones", t =>
        {
            t.HasCheckConstraint("ck_publicaciones_revisiones_evento",
                "evento IN ('creada','editada','nueva_version','enviada','aprobada','rechazada','publicada','reemplazada','archivada')");
            t.HasCheckConstraint("ck_publicaciones_revisiones_estado_nuevo",
                "estado_nuevo IN ('draft','in_review','approved','rejected','published','archived')");
        });
        b.HasKey(r => r.Id);
        b.Property(r => r.Id).UseIdentityAlwaysColumn();
        b.Property(r => r.Evento).HasMaxLength(20).IsRequired();
        b.Property(r => r.EstadoAnterior).HasMaxLength(20);
        b.Property(r => r.EstadoNuevo).HasMaxLength(20).IsRequired();
        b.Property(r => r.ActorEmail).HasMaxLength(256);
        b.Property(r => r.Motivo).HasMaxLength(Publicacion.MotivoMaximo);
        b.Property(r => r.Snapshot).HasColumnType("jsonb").IsRequired();
        b.Property(r => r.TipoDocumento).HasMaxLength(Publicacion.TipoDocumentoMaximo);
        b.Property(r => r.Dependencia).HasMaxLength(Publicacion.DependenciaMaxima);
        b.Property(r => r.ModulosSlugs).HasColumnType("text[]");
        // Lo calcula el trigger BEFORE INSERT (normalizar_busqueda); la aplicacion no lo escribe.
        b.Property(r => r.TextoBusqueda).HasColumnType("text").ValueGeneratedOnAdd();
        b.Property(r => r.TextoBusqueda).Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
        b.Property(r => r.TextoBusqueda).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
        // Columnas generadas (STORED) desde el snapshot: permiten ordenar/filtrar por periodo y fecha del documento en SQL.
        b.Property(r => r.TipoPeriodo).HasColumnType("text").HasComputedColumnSql(SqlTipoPeriodo, stored: true);
        b.Property(r => r.FechaDocumentoNum).HasColumnType("integer").HasComputedColumnSql(SqlFechaDocumentoNum, stored: true);
        b.HasOne<Publicacion>().WithMany().HasForeignKey(r => r.PublicacionId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(r => new { r.PublicacionId, r.Evento, r.Version });
        // Una sola revision publicada por (ficha, version): defensa extra contra doble publicar.
        b.HasIndex(r => new { r.PublicacionId, r.Version })
            .IsUnique()
            .HasFilter("evento = 'publicada'")
            .HasDatabaseName("ux_publicaciones_revisiones_publicada");
        b.HasIndex(r => r.ModulosSlugs).HasMethod("gin");
    }
}
