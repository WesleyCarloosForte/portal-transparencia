using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Auditoria;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

public sealed class AuditoriaEventoConfiguracion : IEntityTypeConfiguration<AuditoriaEvento>
{
    public void Configure(EntityTypeBuilder<AuditoriaEvento> b)
    {
        b.ToTable("auditoria_eventos");
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).UseIdentityAlwaysColumn();
        b.Property(e => e.OcurridoEnUtc).IsRequired();
        b.Property(e => e.ActorEmail).HasMaxLength(256);
        b.Property(e => e.Accion).HasMaxLength(100).IsRequired();
        b.Property(e => e.Resultado).HasMaxLength(20).IsRequired();
        b.Property(e => e.Entidad).HasMaxLength(100);
        b.Property(e => e.EntidadId).HasMaxLength(100);
        b.Property(e => e.Ip).HasMaxLength(64);
        b.Property(e => e.UserAgent).HasMaxLength(256);
        b.Property(e => e.Detalle).HasMaxLength(1000);
        b.HasIndex(e => e.OcurridoEnUtc);
        b.HasIndex(e => e.Accion);
        b.HasIndex(e => e.ActorId);
    }
}
