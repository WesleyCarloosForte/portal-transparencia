using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

public sealed class PublicacionModuloConfiguracion : IEntityTypeConfiguration<PublicacionModulo>
{
    public void Configure(EntityTypeBuilder<PublicacionModulo> b)
    {
        b.ToTable("publicaciones_modulos");
        b.HasKey(x => new { x.PublicacionId, x.ModuloId });
        b.HasOne(x => x.Modulo).WithMany().HasForeignKey(x => x.ModuloId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ModuloId);
    }
}
