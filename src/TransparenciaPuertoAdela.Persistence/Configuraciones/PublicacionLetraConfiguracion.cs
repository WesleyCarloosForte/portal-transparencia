using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

public sealed class PublicacionLetraConfiguracion : IEntityTypeConfiguration<PublicacionLetra>
{
    public void Configure(EntityTypeBuilder<PublicacionLetra> b)
    {
        b.ToTable("publicaciones_letras");
        b.HasKey(x => new { x.PublicacionId, x.ModuloLetraId });
        b.HasOne<Publicacion>().WithMany().HasForeignKey(x => x.PublicacionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.ModuloLetra).WithMany().HasForeignKey(x => x.ModuloLetraId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ModuloLetraId);
    }
}
