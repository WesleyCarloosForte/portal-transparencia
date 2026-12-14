using Microsoft.AspNetCore.Identity;

namespace TransparenciaPuertoAdela.Persistence.Identidad;

public class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole()
    {
    }

    public ApplicationRole(string nombre) : base(nombre)
    {
    }
}
