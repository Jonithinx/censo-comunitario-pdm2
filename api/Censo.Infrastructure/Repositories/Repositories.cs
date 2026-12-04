using Censo.Application.Interfaces;
using Censo.Domain.Entities;
using Censo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Censo.Infrastructure.Repositories;

public class PersonaRepository : IPersonaRepository
{
    private readonly CensoDbContext _context;

    public PersonaRepository(CensoDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<Persona> Items, int Total)> ObtenerPaginadoAsync(
        string? search,
        int? sectorId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Personas
            .AsNoTracking()
            .Include(p => p.Sector)
            .Include(p => p.RegistradoPor)
            .Where(p => !p.Eliminado);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var filtro = search.Trim();
            query = query.Where(p =>
                p.Dni.Contains(filtro) ||
                p.Nombres.Contains(filtro) ||
                p.Apellidos.Contains(filtro) ||
                p.Direccion.Contains(filtro));
        }

        if (sectorId.HasValue && sectorId.Value > 0)
        {
            query = query.Where(p => p.SectorId == sectorId.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(p => p.FechaModificacion)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<Persona?> ObtenerPorIdAsync(Guid id, bool incluirEliminados = false, CancellationToken cancellationToken = default)
    {
        var query = _context.Personas
            .Include(p => p.Sector)
            .Include(p => p.RegistradoPor)
            .AsQueryable();

        if (!incluirEliminados)
        {
            query = query.Where(p => !p.Eliminado);
        }

        return await query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<bool> ExisteIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Personas.AnyAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<bool> ExisteDniAsync(string dni, Guid? excluirId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Personas.Where(p => p.Dni == dni);
        if (excluirId.HasValue)
        {
            query = query.Where(p => p.Id != excluirId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Persona>> ObtenerCambiosDesdeAsync(DateTime desdeUtc, CancellationToken cancellationToken = default)
    {
        return await _context.Personas
            .AsNoTracking()
            .Include(p => p.Sector)
            .Include(p => p.RegistradoPor)
            .Where(p => p.FechaModificacion >= desdeUtc)
            .OrderBy(p => p.FechaModificacion)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Persona>> ObtenerTodasActivasAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Personas
            .AsNoTracking()
            .Include(p => p.Sector)
            .Where(p => !p.Eliminado)
            .ToListAsync(cancellationToken);
    }

    public async Task AgregarAsync(Persona persona, CancellationToken cancellationToken = default)
    {
        await _context.Personas.AddAsync(persona, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ActualizarAsync(Persona persona, CancellationToken cancellationToken = default)
    {
        _context.Personas.Update(persona);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

public class SectorRepository : ISectorRepository
{
    private readonly CensoDbContext _context;

    public SectorRepository(CensoDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Sector>> ObtenerTodosAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Sectores
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Sector?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Sectores.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }
}

public class UsuarioRepository : IUsuarioRepository
{
    private readonly CensoDbContext _context;

    public UsuarioRepository(CensoDbContext context)
    {
        _context = context;
    }

    public async Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken = default)
    {
        return await _context.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario, cancellationToken);
    }

    public async Task<Usuario?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }
}

