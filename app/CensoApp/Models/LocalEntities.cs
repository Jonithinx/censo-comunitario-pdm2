using SQLite;

namespace CensoApp.Models;

public enum EstadoSync
{
    Sincronizado = 0,
    PendienteCrear = 1,
    PendienteEditar = 2,
    PendienteEliminar = 3
}

[Table("Personas")]
public class PersonaLocal
{
    [PrimaryKey]
    public Guid Id { get; set; }

    [Indexed]
    public string Dni { get; set; } = string.Empty;

    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string FechaNacimientoIso { get; set; } = string.Empty;
    public string Sexo { get; set; } = "Femenino";
    public string? Telefono { get; set; }
    public int SectorId { get; set; }
    public string SectorNombre { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public string FotoBase64 { get; set; } = string.Empty;
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public int RegistradoPorId { get; set; }
    public string RegistradoPorNombre { get; set; } = string.Empty;
    public DateTime FechaRegistroUtc { get; set; }
    public DateTime FechaModificacionUtc { get; set; }
    public bool Eliminado { get; set; }
    public EstadoSync EstadoSync { get; set; }
    public string? UltimoErrorSync { get; set; }

    [Ignore]
    public string NombreCompleto => $"{Nombres} {Apellidos}".Trim();

    [Ignore]
    public int Edad
    {
        get
        {
            if (!DateOnly.TryParse(FechaNacimientoIso, out var fecha))
            {
                return 0;
            }
            var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
            var edad = hoy.Year - fecha.Year;
            if (fecha > hoy.AddYears(-edad))
            {
                edad--;
            }
            return edad < 0 ? 0 : edad;
        }
    }

    [Ignore]
    public bool EsPendiente => EstadoSync != EstadoSync.Sincronizado;

    [Ignore]
    public bool TieneTelefono => !string.IsNullOrWhiteSpace(Telefono);

    [Ignore]
    public bool TieneUbicacion => Latitud.HasValue && Longitud.HasValue;

    [Ignore]
    public string EstadoSyncTexto => EstadoSync switch
    {
        EstadoSync.PendienteCrear => "Pendiente de crear",
        EstadoSync.PendienteEditar => "Pendiente de editar",
        EstadoSync.PendienteEliminar => "Pendiente de eliminar",
        _ => "Sincronizado"
    };
}

[Table("Sectores")]
public class SectorLocal
{
    [PrimaryKey]
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

