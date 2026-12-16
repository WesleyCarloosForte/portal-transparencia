using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.Domain.Comunes;

/// <summary>Alcance de datos segun rol (D4): el responsable de area solo ve y opera lo propio; los demas roles ven todo.</summary>
public static class Alcance
{
    public static bool SoloPropio(IEnumerable<string> roles)
    {
        var lista = roles.ToList();
        return lista.Contains(Roles.ResponsableArea)
               && !lista.Any(r => r is Roles.SuperadministradorTecnico or Roles.AdministradorInstitucional
                   or Roles.EditorPublicador or Roles.AuditorUta);
    }
}
