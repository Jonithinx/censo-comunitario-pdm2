using Censo.Domain.Entities;

namespace Censo.Application.Interfaces;

public interface IPersonaRepository
{
    Task<(IReadOnlyList<Persona> Items, int Total)> ObtenerPaginadoAsync(string? search, int? sectorId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<Persona?> ObtenerPorIdAsync(Guid id, bool incluirEliminados = false, CancellationToken cancellationToken = default);
    Task<bool> ExisteIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExisteDniAsync(string dni, Guid? excluirId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Persona>> ObtenerCambiosDesdeAsync(DateTime desdeUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Persona>> ObtenerTodasActivasAsync(CancellationToken cancellationToken = default);
    Task AgregarAsync(Persona persona, CancellationToken cancellationToken = default);
    Task ActualizarAsync(Persona persona, CancellationToken cancellationToken = default);
}

public interface ISectorRepository
{
    Task<IReadOnlyList<Sector>> ObtenerTodosAsync(CancellationToken cancellationToken = default);
    Task<Sector?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default);
}

public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken = default);
    Task<Usuario?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiraEnUtc) GenerarToken(Usuario usuario);
}

