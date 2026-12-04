using Censo.Domain.Enums;

namespace Censo.Domain.Entities;

public class Usuario
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string NombreUsuario { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public RolUsuario Rol { get; set; }
    public ICollection<Persona> PersonasRegistradas { get; set; } = new List<Persona>();
}

