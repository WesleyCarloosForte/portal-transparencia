using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

public sealed class PublicacionArchivoConfiguracion : IEntityTypeConfiguration<PublicacionArchivo>
{
    public void Configure(EntityTypeBuilder<PublicacionArchivo> b)
    {
        b.ToTable("publicaciones_archivos");
        b.HasKey(x => new { x.PublicacionId, x.ArchivoId });
        b.Property(x => x.Etiqueta).HasMaxLength(Publicacion.EtiquetaMaxima);
        b.Property(x => x.NombreEnPublicacion).HasMaxLength(255).IsRequired();
        b.HasOne(x => x.Archivo).WithMany().HasForeignKey(x => x.ArchivoId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ArchivoId);
    }
}
