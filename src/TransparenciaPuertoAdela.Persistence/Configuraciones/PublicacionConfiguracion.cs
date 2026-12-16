using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

public sealed class PublicacionConfiguracion : IEntityTypeConfiguration<Publicacion>
{
    public void Configure(EntityTypeBuilder<Publicacion> b)
    {
        b.ToTable("publicaciones", t =>
        {
            t.HasCheckConstraint("ck_publicaciones_estado",
                "estado IN ('draft','in_review','approved','rejected','published','archived')");
            t.HasCheckConstraint("ck_publicaciones_tipo_periodo",
                "tipo_periodo IS NULL OR tipo_periodo IN ('mensual','trimestral','cuatrimestral','semestral','anual','eventual')");
            // Rangos derivados de la cantidad de periodos (PROVISORIO). anual y eventual: sin CHECK; NULL siempre permitido.
            t.HasCheckConstraint("ck_publicaciones_numero_periodo",
                "numero_periodo IS NULL OR tipo_periodo IS NULL OR tipo_periodo IN ('anual','eventual') OR " +
                "(tipo_periodo = 'mensual' AND numero_periodo BETWEEN 1 AND 12) OR " +
                "(tipo_periodo = 'trimestral' AND numero_periodo BETWEEN 1 AND 4) OR " +
                "(tipo_periodo = 'cuatrimestral' AND numero_periodo BETWEEN 1 AND 3) OR " +
                "(tipo_periodo = 'semestral' AND numero_periodo BETWEEN 1 AND 2)");
            t.HasCheckConstraint("ck_publicaciones_versiones",
                "version_actual >= 1 AND (version_publicada IS NULL OR (version_publicada >= 1 AND version_publicada <= version_actual))");
            t.HasCheckConstraint("ck_publicaciones_published_tiene_version",
                "estado <> 'published' OR version_publicada = version_actual");
        });
        b.HasKey(p => p.Id);
        b.Property(p => p.Id).ValueGeneratedNever();
        b.Property(p => p.SlugId).HasMaxLength(100).IsRequired();
        b.Property(p => p.Titulo).HasMaxLength(Publicacion.TituloMaximo).IsRequired();
        b.Property(p => p.Resumen).HasMaxLength(Publicacion.ResumenMaximo);
        b.Property(p => p.Referencia).HasMaxLength(Publicacion.ReferenciaMaxima);
        b.Property(p => p.Procedencia).HasMaxLength(Publicacion.ProcedenciaMaxima);
        b.Property(p => p.TipoDocumento).HasMaxLength(Publicacion.TipoDocumentoMaximo);
        b.Property(p => p.Dependencia).HasMaxLength(Publicacion.DependenciaMaxima);
        b.Property(p => p.TipoPeriodo).HasMaxLength(20);
        b.Property(p => p.ArchivadoMotivo).HasMaxLength(Publicacion.MotivoMaximo);
        b.Property(p => p.Estado).HasMaxLength(20).IsRequired()
            .HasConversion(e => e.Texto(), s => TextosEstado.Parsear(s));
        b.Property(p => p.TokenConcurrencia).IsConcurrencyToken();
        b.Ignore(p => p.RevisionesPendientes);
        b.HasMany(p => p.Modulos).WithOne().HasForeignKey(m => m.PublicacionId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(p => p.Archivos).WithOne().HasForeignKey(a => a.PublicacionId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(p => p.SlugId).IsUnique();
        b.HasIndex(p => p.Estado);
        b.HasIndex(p => new { p.Activo, p.VersionPublicada });
        b.HasIndex(p => p.CreadoPor);
        b.HasIndex(p => p.AnioPeriodo);
    }
}
