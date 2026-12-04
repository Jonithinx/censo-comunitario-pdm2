namespace Censo.Application.DTOs;

public record LoginRequestDto(string NombreUsuario, string Password);

public record LoginResponseDto(
    string Token,
    DateTime ExpiraEnUtc,
    UsuarioActualDto Usuario);

public record UsuarioActualDto(
    int Id,
    string NombreCompleto,
    string NombreUsuario,
    string Rol);

