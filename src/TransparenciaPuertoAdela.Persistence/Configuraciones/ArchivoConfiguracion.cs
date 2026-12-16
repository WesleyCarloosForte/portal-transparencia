using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransparenciaPuertoAdela.Domain.Archivos;

namespace TransparenciaPuertoAdela.Persistence.Configuraciones;

public sealed class ArchivoConfiguracion : IEntityTypeConfiguration<Archivo>
{
    public void Configure(EntityTypeBuilder<Archivo> b)
    {
        b.ToTable("archivos", t =>
        {
            t.HasCheckConstraint("ck_archivos_tipo_validado",
                "tipo_validado IN ('pdf','csv','xls','xlsx','png','jpeg','pptx','mp4','svg')");
            t.HasCheckConstraint("ck_archivos_scan_status",
                "scan_status IN ('no_escaneado','limpio','infectado')");
            t.HasCheckConstraint("ck_archivos_codificacion",
                "codificacion IS NULL OR codificacion IN ('utf-8','utf-8-bom','windows-1252')");
            t.HasCheckConstraint("ck_archivos_tamano", "tamano_bytes >= 0");
        });
        b.HasKey(a => a.Id);
        b.Property(a => a.Id).ValueGeneratedNever();
        b.Property(a => a.Sha256).HasColumnType("char(64)").IsRequired();
        b.Property(a => a.StorageKey).HasMaxLength(200).IsRequired();
        b.Property(a => a.NombreOriginal).HasMaxLength(255).IsRequired();
        b.Property(a => a.MimeType).HasMaxLength(100).IsRequired();
        b.Property(a => a.TipoValidado).HasMaxLength(10).IsRequired();
        b.Property(a => a.Codificacion).HasMaxLength(20);
        b.Property(a => a.ScanStatus).HasMaxLength(20).IsRequired();
        // sha256 NO es unico: una fila por carga; la copia en disco se reutiliza por storage_key.
        b.HasIndex(a => a.Sha256);
        b.HasIndex(a => a.StorageKey);
        b.HasIndex(a => a.CreadoPor);
    }
}
