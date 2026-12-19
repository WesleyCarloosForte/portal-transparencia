using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Contenidos;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Persistence.Funciones;
using TransparenciaPuertoAdela.Persistence.Identidad;

namespace TransparenciaPuertoAdela.Persistence;

public sealed partial class PortalDbContext(DbContextOptions<PortalDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<AuditoriaEvento> AuditoriaEventos => Set<AuditoriaEvento>();

    public DbSet<Modulo> Modulos => Set<Modulo>();

    public DbSet<ModuloLetra> ModulosLetras => Set<ModuloLetra>();

    public DbSet<ContenidoInstitucional> ContenidosInstitucionales => Set<ContenidoInstitucional>();

    public DbSet<Archivo> Archivos => Set<Archivo>();

    public DbSet<Publicacion> Publicaciones => Set<Publicacion>();

    public DbSet<PublicacionModulo> PublicacionesModulos => Set<PublicacionModulo>();

    public DbSet<PublicacionLetra> PublicacionesLetras => Set<PublicacionLetra>();

    public DbSet<PublicacionArchivo> PublicacionesArchivos => Set<PublicacionArchivo>();

    public DbSet<PublicacionRevision> PublicacionesRevisiones => Set<PublicacionRevision>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(PortalDbContext).Assembly);

        builder.Entity<ApplicationUser>(e =>
        {
            e.ToTable("usuarios");
            e.Property(u => u.Nombre).HasMaxLength(200).IsRequired();
            e.Property(u => u.MotivoDesactivacion).HasMaxLength(500);
        });
        builder.Entity<ApplicationRole>().ToTable("roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("usuarios_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("usuarios_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("usuarios_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("usuarios_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("roles_claims");
        builder.Entity<DataProtectionKey>().ToTable("claves_proteccion_datos");

        builder.HasDbFunction(typeof(FuncionesBd).GetMethod(nameof(FuncionesBd.Normalizar), [typeof(string)])!)
            .HasName("normalizar_busqueda");

        AplicarSnakeCase(builder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ProtegerAuditoria();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ProtegerAuditoria();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>La auditoria es append-only tambien a nivel de aplicacion (ademas del trigger en BD).</summary>
    private void ProtegerAuditoria()
    {
        var violacion = ChangeTracker.Entries<AuditoriaEvento>()
            .Any(e => e.State is EntityState.Modified or EntityState.Deleted);
        if (violacion)
        {
            throw new InvalidOperationException("La auditoria es de solo insercion.");
        }

        var violacionRevisiones = ChangeTracker.Entries<PublicacionRevision>()
            .Any(e => e.State is EntityState.Modified or EntityState.Deleted);
        if (violacionRevisiones)
        {
            throw new InvalidOperationException("El historial de revisiones es de solo insercion.");
        }
    }

    private static void AplicarSnakeCase(ModelBuilder builder)
    {
        foreach (var entidad in builder.Model.GetEntityTypes())
        {
            var tabla = entidad.GetTableName();
            if (tabla is null)
            {
                continue;
            }

            entidad.SetTableName(Snake(tabla));
            var objeto = StoreObjectIdentifier.Table(Snake(tabla), entidad.GetSchema());
            foreach (var propiedad in entidad.GetProperties())
            {
                propiedad.SetColumnName(Snake(propiedad.GetColumnName(objeto) ?? propiedad.Name));
            }

            foreach (var clave in entidad.GetKeys())
            {
                clave.SetName(Snake(clave.GetName() ?? string.Empty));
            }

            foreach (var fk in entidad.GetForeignKeys())
            {
                fk.SetConstraintName(Snake(fk.GetConstraintName() ?? string.Empty));
            }

            foreach (var indice in entidad.GetIndexes())
            {
                indice.SetDatabaseName(Snake(indice.GetDatabaseName() ?? string.Empty));
            }
        }
    }

    private static string Snake(string nombre) =>
        SnakeRegex().Replace(nombre, "$1_$2").ToLowerInvariant();

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex SnakeRegex();
}
