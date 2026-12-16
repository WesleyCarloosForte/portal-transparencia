using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Modulos;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

public sealed class ModuloConfiguracion : IEntityTypeConfiguration<Modulo>
{
    public void Configure(EntityTypeBuilder<Modulo> b)
    {
        b.ToTable("modulos");
        b.HasKey(m => m.Id);
        b.Property(m => m.Id).ValueGeneratedNever();
        b.Property(m => m.Slug).HasMaxLength(100).IsRequired();
        b.Property(m => m.Nombre).HasMaxLength(Modulo.NombreMaximo).IsRequired();
        b.Property(m => m.Descripcion).HasMaxLength(Modulo.DescripcionMaxima);
        b.Property(m => m.BajaMotivo).HasMaxLength(Modulo.MotivoMaximo);
        b.Property(m => m.TokenConcurrencia).IsConcurrencyToken();
        b.HasOne<Modulo>().WithMany().HasForeignKey(m => m.ParentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(m => m.Slug).IsUnique();
        b.HasIndex(m => m.ParentId);
        b.HasIndex(m => new { m.Activo, m.Visible });
        b.ToTable(t => t.HasCheckConstraint("ck_modulos_no_es_su_propio_padre", "parent_id IS NULL OR parent_id <> id"));
    }
}
