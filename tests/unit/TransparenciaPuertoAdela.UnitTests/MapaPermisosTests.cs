using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Security.Autorizacion;

namespace TransparenciaPuertoAdela.UnitTests;

public class MapaPermisosTests
{
    [Fact]
    public void Superadministrador_tiene_todos_los_permisos()
    {
        var permisos = MapaPermisos.PermisosDe(Roles.SuperadministradorTecnico);
        Assert.Equal(Permisos.Todos.Order().ToList(), permisos.Order().ToList());
    }

    [Theory]
    [InlineData(Roles.AdministradorInstitucional, true)]
    [InlineData(Roles.SuperadministradorTecnico, true)]
    [InlineData(Roles.EditorPublicador, false)]
    [InlineData(Roles.ResponsableArea, false)]
    [InlineData(Roles.AuditorUta, false)]
    public void Solo_users_manage_en_roles_administrativos(string rol, bool esperado)
    {
        Assert.Equal(esperado, MapaPermisos.PermisosDe(rol).Contains(Permisos.UsersManage));
    }

    [Theory]
    [InlineData(Roles.SuperadministradorTecnico, true)]
    [InlineData(Roles.AdministradorInstitucional, true)]
    [InlineData(Roles.EditorPublicador, false)]
    [InlineData(Roles.ResponsableArea, false)]
    [InlineData(Roles.AuditorUta, false)]
    public void Mfa_obligatorio_solo_para_roles_administrativos(string rol, bool esperado)
    {
        Assert.Equal(esperado, MapaPermisos.RolRequiereMfa(rol));
    }

    [Fact]
    public void Solo_auditor_y_administradores_ven_auditoria()
    {
        var conAuditoria = Roles.Todos.Where(r => MapaPermisos.PermisosDe(r).Contains(Permisos.AuditView)).ToList();
        Assert.Equivalent(
            new[] { Roles.SuperadministradorTecnico, Roles.AdministradorInstitucional, Roles.AuditorUta },
            conAuditoria);
    }

    [Fact]
    public void Editor_no_aprueba_importaciones_ni_administra()
    {
        var p = MapaPermisos.PermisosDe(Roles.EditorPublicador);
        Assert.DoesNotContain(Permisos.ImportsApprove, p);
        Assert.DoesNotContain(Permisos.UsersManage, p);
        Assert.DoesNotContain(Permisos.AuditView, p);
    }

    [Fact]
    public void Todos_los_permisos_del_mapa_existen_en_el_catalogo()
    {
        foreach (var rol in Roles.Todos)
        {
            Assert.All(MapaPermisos.PermisosDe(rol), p => Assert.Contains(p, Permisos.Todos));
        }
    }

    [Fact]
    public void Rol_desconocido_y_visitante_no_tienen_permisos()
    {
        Assert.Empty(MapaPermisos.PermisosDe("inventado"));
        Assert.Empty(MapaPermisos.PermisosDe(Array.Empty<string>()));
    }

    [Fact]
    public void Union_de_roles_sin_duplicados_y_ordenada()
    {
        var p = MapaPermisos.PermisosDe([Roles.EditorPublicador, Roles.AuditorUta]);
        Assert.Equal(p.Distinct().Count(), p.Count);
        Assert.Equal(p.Order(StringComparer.Ordinal).ToList(), p.ToList());
        Assert.Contains(Permisos.AuditView, p);
        Assert.Contains(Permisos.ModulesWrite, p);
    }

    [Fact]
    public void Roles_son_exactamente_los_cinco_del_plan()
    {
        Assert.Equal(5, Roles.Todos.Count);
        Assert.Equal(Roles.Todos.Count, Roles.Todos.Distinct().Count());
    }

    [Fact]
    public void Todo_rol_con_publications_write_tiene_approve_publish_y_retire()
    {
        var conEscritura = Roles.Todos.Where(r => MapaPermisos.PermisosDe(r).Contains(Permisos.PublicationsWrite)).ToList();
        Assert.NotEmpty(conEscritura);
        foreach (var rol in conEscritura)
        {
            var p = MapaPermisos.PermisosDe(rol);
            Assert.Contains(Permisos.PublicationsApprove, p);
            Assert.Contains(Permisos.PublicationsPublish, p);
            Assert.Contains(Permisos.PublicationsRetire, p);
        }
    }

    [Fact]
    public void Rol_sin_publications_write_no_aprueba_ni_publica_ni_retira()
    {
        var p = MapaPermisos.PermisosDe(Roles.AuditorUta);
        Assert.DoesNotContain(Permisos.PublicationsApprove, p);
        Assert.DoesNotContain(Permisos.PublicationsPublish, p);
        Assert.DoesNotContain(Permisos.PublicationsRetire, p);
    }

    [Fact]
    public void Constantes_nuevas_estan_en_el_catalogo()
    {
        Assert.Contains("publications.publish", Permisos.Todos);
        Assert.Contains("publications.retire", Permisos.Todos);
    }
}
