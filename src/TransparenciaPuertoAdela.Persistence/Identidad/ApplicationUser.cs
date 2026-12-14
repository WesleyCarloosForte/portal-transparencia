using Microsoft.AspNetCore.Identity;

namespace TransparenciaPuertoAdela.Persistence.Identidad;

public class ApplicationUser : IdentityUser<Guid>
{
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Baja logica: un usuario inactivo no puede iniciar sesion y se conserva su historia.</summary>
    public bool Activo { get; set; } = true;

    public DateTimeOffset CreadoEnUtc { get; set; }

    public DateTimeOffset? DesactivadoEnUtc { get; set; }

    public string? MotivoDesactivacion { get; set; }
}
