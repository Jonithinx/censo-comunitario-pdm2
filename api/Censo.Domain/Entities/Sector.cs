namespace Censo.Domain.Entities;

public class Sector
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public ICollection<Persona> Personas { get; set; } = new List<Persona>();
}

