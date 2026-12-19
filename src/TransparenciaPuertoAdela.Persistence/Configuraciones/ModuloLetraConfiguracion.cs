using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Modulos;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

public sealed class ModuloLetraConfiguracion : IEntityTypeConfiguration<ModuloLetra>
{
    public void Configure(EntityTypeBuilder<ModuloLetra> b)
    {
        b.ToTable("modulos_letras");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Letra).HasMaxLength(ModuloLetra.LetraMaxima).IsRequired();
        b.Property(x => x.Titulo).HasMaxLength(ModuloLetra.TituloMaximo).IsRequired();
        b.Property(x => x.Orden).IsRequired();

        b.HasIndex(x => new { x.ModuloId, x.Letra }).IsUnique();
        b.HasOne<Modulo>().WithMany().HasForeignKey(x => x.ModuloId).OnDelete(DeleteBehavior.Cascade);
    }
}
