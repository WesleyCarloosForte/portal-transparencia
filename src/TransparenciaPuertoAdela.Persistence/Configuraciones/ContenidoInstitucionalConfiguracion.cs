using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Contenidos;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

public sealed class ContenidoInstitucionalConfiguracion : IEntityTypeConfiguration<ContenidoInstitucional>
{
    public void Configure(EntityTypeBuilder<ContenidoInstitucional> b)
    {
        b.ToTable("contenidos_institucionales");
        b.HasKey(c => c.Id);
        b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.Clave).HasMaxLength(ContenidoInstitucional.ClaveMaxima).IsRequired();
        b.Property(c => c.Grupo).HasMaxLength(20).IsRequired();
        b.Property(c => c.Categoria).HasMaxLength(ContenidoInstitucional.CategoriaMaxima);
        b.Property(c => c.Titulo).HasMaxLength(ContenidoInstitucional.TituloMaximo).IsRequired();
        b.Property(c => c.Texto).HasMaxLength(ContenidoInstitucional.TextoMaximo).IsRequired();
        b.Property(c => c.Enlace).HasMaxLength(ContenidoInstitucional.EnlaceMaximo);
        b.Property(c => c.TokenConcurrencia).IsConcurrencyToken();
        b.HasIndex(c => c.Clave).IsUnique();
        b.HasIndex(c => new { c.Grupo, c.Visible, c.Orden });
    }
}
