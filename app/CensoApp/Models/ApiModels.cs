namespace CensoApp.Models;

public record LoginRequest(string NombreUsuario, string Password);

public record UsuarioSesion(int Id, string NombreCompleto, string NombreUsuario, string Rol);

public record LoginResponse(string Token, DateTime ExpiraEnUtc, UsuarioSesion Usuario);

public record SectorApiDto(int Id, string Nombre);

public record PersonaApiDto(
    Guid Id,
    string Dni,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    int Edad,
    string Sexo,
    string? Telefono,
    int SectorId,
    string SectorNombre,
    string Direccion,
    string FotoBase64,
    double? Latitud,
    double? Longitud,
    int RegistradoPorId,
    string RegistradoPorNombre,
    DateTime FechaRegistro,
    DateTime FechaModificacion,
    bool Eliminado);

public record PersonasPaginadasResponse(
    List<PersonaApiDto> Items,
    int TotalRegistros,
    int Page,
    int PageSize,
    int TotalPaginas);

public record CrearPersonaRequest(
    Guid Id,
    string Dni,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string Sexo,
    string? Telefono,
    int SectorId,
    string Direccion,
    string FotoBase64,
    double? Latitud,
    double? Longitud);

public record ActualizarPersonaRequest(
    string Dni,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string Sexo,
    string? Telefono,
    int SectorId,
    string Direccion,
    string FotoBase64,
    double? Latitud,
    double? Longitud);

public record ConteoCategoriaItem(string Categoria, int Cantidad);

public record ResumenCensoResponse(
    int TotalPersonas,
    List<ConteoCategoriaItem> PorSector,
    List<ConteoCategoriaItem> PorSexo,
    List<ConteoCategoriaItem> PorRangoEdad);

public record ProblemDetailsResponse(int? Status, string? Title, string? Detail);

public record SyncResultado(int Enviados, int Descargados, int Errores, string Mensaje);

public record UbicacionCaptura(double Latitud, double Longitud, double? PrecisionMetros);

public class ApiResult<T>
{
    public bool Exitoso { get; init; }
    public int StatusCode { get; init; }
    public T? Data { get; init; }
    public string? Error { get; init; }

    public static ApiResult<T> Ok(T data, int statusCode = 200) =>
        new() { Exitoso = true, StatusCode = statusCode, Data = data };

    public static ApiResult<T> Fail(string error, int statusCode) =>
        new() { Exitoso = false, StatusCode = statusCode, Error = error };
}

