using Censo.Application.DTOs;
using Censo.Application.Exceptions;
using Censo.Application.Interfaces;
using Censo.Domain.Exceptions;

namespace Censo.Application.Services;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<UsuarioActualDto> ObtenerUsuarioActualAsync(int usuarioId, CancellationToken cancellationToken = default);
}

public class AuthService : IAuthService
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(
        IUsuarioRepository usuarioRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _usuarioRepository = usuarioRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.NombreUsuario) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new DomainValidationException("Debe ingresar usuario y contraseña.");
        }

        var usuario = await _usuarioRepository.ObtenerPorNombreUsuarioAsync(request.NombreUsuario.Trim(), cancellationToken);
        if (usuario is null || !_passwordHasher.Verify(request.Password, usuario.PasswordHash))
        {
            throw new UnauthorizedException("Credenciales inválidas.");
        }

        var (token, expiraEnUtc) = _jwtTokenService.GenerarToken(usuario);
        var usuarioDto = new UsuarioActualDto(
            usuario.Id,
            usuario.NombreCompleto,
            usuario.NombreUsuario,
            usuario.Rol.ToString());

        return new LoginResponseDto(token, expiraEnUtc, usuarioDto);
    }

    public async Task<UsuarioActualDto> ObtenerUsuarioActualAsync(int usuarioId, CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarioRepository.ObtenerPorIdAsync(usuarioId, cancellationToken);
        if (usuario is null)
        {
            throw new UnauthorizedException("Usuario no encontrado o sesión inválida.");
        }

        return new UsuarioActualDto(
            usuario.Id,
            usuario.NombreCompleto,
            usuario.NombreUsuario,
            usuario.Rol.ToString());
    }
}

