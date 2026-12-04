using System.Text.RegularExpressions;
using Censo.Domain.Enums;
using Censo.Domain.Exceptions;

namespace Censo.Domain.Entities;

public class Persona
{
    private static readonly Regex DniRegex = new(@"^\d{4}-\d{4}-\d{5}$", RegexOptions.Compiled);
    private static readonly Regex TelefonoRegex = new(@"^\d{4}-\d{4}$", RegexOptions.Compiled);

    public Guid Id { get; set; }
    public string Dni { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public DateOnly FechaNacimiento { get; set; }
    public Sexo Sexo { get; set; }
    public string? Telefono { get; set; }
    public int SectorId { get; set; }
    public Sector? Sector { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public string FotoBase64 { get; set; } = string.Empty;
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public int RegistradoPorId { get; set; }
    public Usuario? RegistradoPor { get; set; }
    public DateTime FechaRegistro { get; set; }
    public DateTime FechaModificacion { get; set; }
    public bool Eliminado { get; set; }

    public int CalcularEdad(DateOnly? fechaReferencia = null)
    {
        var hoy = fechaReferencia ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var edad = hoy.Year - FechaNacimiento.Year;
        if (FechaNacimiento > hoy.AddYears(-edad))
        {
            edad--;
        }
        return edad;
    }

    public static int CalcularEdad(DateOnly fechaNacimiento, DateOnly? fechaReferencia = null)
    {
        var hoy = fechaReferencia ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var edad = hoy.Year - fechaNacimiento.Year;
        if (fechaNacimiento > hoy.AddYears(-edad))
        {
            edad--;
        }
        return edad;
    }

    public static void ValidarFechaNacimiento(DateOnly fechaNacimiento, DateOnly? fechaReferencia = null)
    {
        var hoy = fechaReferencia ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (fechaNacimiento > hoy)
        {
            throw new DomainValidationException("La fecha de nacimiento no puede ser futura.");
        }

        var edad = CalcularEdad(fechaNacimiento, hoy);
        if (edad < 0 || edad > 120)
        {
            throw new DomainValidationException("La edad calculada debe estar entre 0 y 120 años.");
        }
    }

    public static void ValidarDni(string dni)
    {
        if (string.IsNullOrWhiteSpace(dni) || !DniRegex.IsMatch(dni.Trim()))
        {
            throw new DomainValidationException("El DNI es obligatorio y debe tener el formato 0000-0000-00000.");
        }
    }

    public static void ValidarTelefono(string? telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
        {
            return;
        }

        if (!TelefonoRegex.IsMatch(telefono.Trim()))
        {
            throw new DomainValidationException("El teléfono debe tener el formato 0000-0000.");
        }
    }

    public static void ValidarCoordenadas(double? latitud, double? longitud)
    {
        if (!latitud.HasValue && !longitud.HasValue)
        {
            return;
        }

        if (!latitud.HasValue || !longitud.HasValue)
        {
            throw new DomainValidationException("Debe proporcionar tanto la latitud como la longitud.");
        }

        if (latitud.Value < 12.9 || latitud.Value > 16.6 || longitud.Value < -89.4 || longitud.Value > -83.1)
        {
            throw new DomainValidationException("Las coordenadas deben ubicarse dentro de Honduras, latitud entre 12.9 y 16.6 y longitud entre -89.4 y -83.1.");
        }
    }

    public void ValidarDatos(DateOnly? fechaReferencia = null)
    {
        if (Id == Guid.Empty)
        {
            throw new DomainValidationException("El identificador de la persona es obligatorio.");
        }

        ValidarDni(Dni);

        if (string.IsNullOrWhiteSpace(Nombres) || Nombres.Trim().Length > 80)
        {
            throw new DomainValidationException("Los nombres son obligatorios y admiten un máximo de 80 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(Apellidos) || Apellidos.Trim().Length > 80)
        {
            throw new DomainValidationException("Los apellidos son obligatorios y admiten un máximo de 80 caracteres.");
        }

        ValidarFechaNacimiento(FechaNacimiento, fechaReferencia);

        if (!Enum.IsDefined(typeof(Sexo), Sexo))
        {
            throw new DomainValidationException("El sexo seleccionado no es válido.");
        }

        ValidarTelefono(Telefono);

        if (SectorId <= 0)
        {
            throw new DomainValidationException("El sector es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(Direccion) || Direccion.Trim().Length > 200)
        {
            throw new DomainValidationException("La dirección es obligatoria y admite un máximo de 200 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(FotoBase64))
        {
            throw new DomainValidationException("La fotografía es obligatoria.");
        }

        ValidarCoordenadas(Latitud, Longitud);
    }
}

