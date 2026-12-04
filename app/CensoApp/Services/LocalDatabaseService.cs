using CensoApp.Models;
using CensoApp.Services.Interfaces;
using SQLite;

namespace CensoApp.Services;

public class LocalDatabaseService : ILocalDatabaseService
{
    private const string UltimaSyncKey = "censo_ultima_sync_utc";
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _db;

    public async Task InicializarAsync()
    {
        if (_db is not null)
        {
            return;
        }

        await _initLock.WaitAsync();
        try
        {
            if (_db is not null)
            {
                return;
            }

            var ruta = Path.Combine(FileSystem.AppDataDirectory, "censo_rivera_hernandez.db3");
            _db = new SQLiteAsyncConnection(ruta);
            await _db.CreateTableAsync<SectorLocal>();
            await _db.CreateTableAsync<PersonaLocal>();

            var countSectores = await _db.Table<SectorLocal>().CountAsync();
            if (countSectores == 0)
            {
                var sectoresBase = new List<SectorLocal>
                {
                    new() { Id = 1, Nombre = "Central" },
                    new() { Id = 2, Nombre = "Norte" },
                    new() { Id = 3, Nombre = "Sur" },
                    new() { Id = 4, Nombre = "Este" },
                    new() { Id = 5, Nombre = "Oeste" },
                    new() { Id = 6, Nombre = "Bordo" }
                };
                await _db.InsertAllAsync(sectoresBase);
            }
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<List<SectorLocal>> ObtenerSectoresAsync()
    {
        await InicializarAsync();
        return await _db!.Table<SectorLocal>().OrderBy(s => s.Id).ToListAsync();
    }

    public async Task GuardarSectoresAsync(IEnumerable<SectorLocal> sectores)
    {
        await InicializarAsync();
        foreach (var sector in sectores)
        {
            await _db!.InsertOrReplaceAsync(sector);
        }
    }

    public async Task<List<PersonaLocal>> ObtenerPersonasAsync(string? busqueda = null, int? sectorId = null)
    {
        await InicializarAsync();
        var lista = await _db!.Table<PersonaLocal>()
            .Where(p => !p.Eliminado && p.EstadoSync != EstadoSync.PendienteEliminar)
            .OrderByDescending(p => p.FechaModificacionUtc)
            .ToListAsync();

        if (sectorId.HasValue && sectorId.Value > 0)
        {
            lista = lista.Where(p => p.SectorId == sectorId.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var filtro = busqueda.Trim().ToLowerInvariant();
            lista = lista.Where(p =>
                p.Dni.ToLowerInvariant().Contains(filtro) ||
                p.Nombres.ToLowerInvariant().Contains(filtro) ||
                p.Apellidos.ToLowerInvariant().Contains(filtro) ||
                p.Direccion.ToLowerInvariant().Contains(filtro)).ToList();
        }

        return lista;
    }

    public async Task<List<PersonaLocal>> ObtenerPersonasConUbicacionAsync(int? sectorId = null)
    {
        var todas = await ObtenerPersonasAsync(null, sectorId);
        return todas.Where(p => p.Latitud.HasValue && p.Longitud.HasValue).ToList();
    }

    public async Task<PersonaLocal?> ObtenerPersonaPorIdAsync(Guid id)
    {
        await InicializarAsync();
        return await _db!.Table<PersonaLocal>().FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<bool> ExisteDniLocalAsync(string dni, Guid? excluirId = null)
    {
        await InicializarAsync();
        var personas = await _db!.Table<PersonaLocal>()
            .Where(p => p.Dni == dni && !p.Eliminado && p.EstadoSync != EstadoSync.PendienteEliminar)
            .ToListAsync();

        if (excluirId.HasValue)
        {
            personas = personas.Where(p => p.Id != excluirId.Value).ToList();
        }

        return personas.Count > 0;
    }

    public async Task GuardarPersonaAsync(PersonaLocal persona)
    {
        await InicializarAsync();
        await _db!.InsertOrReplaceAsync(persona);
    }

    public async Task GuardarPersonasDesdeServidorAsync(IEnumerable<PersonaApiDto> personas)
    {
        await InicializarAsync();
        foreach (var dto in personas)
        {
            var existente = await _db!.Table<PersonaLocal>().FirstOrDefaultAsync(p => p.Id == dto.Id);
            if (existente is not null && existente.EstadoSync != EstadoSync.Sincronizado)
            {
                continue;
            }

            if (dto.Eliminado)
            {
                if (existente is not null)
                {
                    await _db.DeleteAsync(existente);
                }
                continue;
            }

            var local = new PersonaLocal
            {
                Id = dto.Id,
                Dni = dto.Dni,
                Nombres = dto.Nombres,
                Apellidos = dto.Apellidos,
                FechaNacimientoIso = dto.FechaNacimiento.ToString("yyyy-MM-dd"),
                Sexo = dto.Sexo,
                Telefono = dto.Telefono,
                SectorId = dto.SectorId,
                SectorNombre = dto.SectorNombre,
                Direccion = dto.Direccion,
                FotoBase64 = dto.FotoBase64,
                Latitud = dto.Latitud,
                Longitud = dto.Longitud,
                RegistradoPorId = dto.RegistradoPorId,
                RegistradoPorNombre = dto.RegistradoPorNombre,
                FechaRegistroUtc = dto.FechaRegistro,
                FechaModificacionUtc = dto.FechaModificacion,
                Eliminado = dto.Eliminado,
                EstadoSync = EstadoSync.Sincronizado,
                UltimoErrorSync = null
            };

            await _db.InsertOrReplaceAsync(local);
        }
    }

    public async Task EliminarFisicamenteAsync(Guid id)
    {
        await InicializarAsync();
        await _db!.DeleteAsync<PersonaLocal>(id);
    }

    public async Task<List<PersonaLocal>> ObtenerPendientesAsync()
    {
        await InicializarAsync();
        return await _db!.Table<PersonaLocal>()
            .Where(p => p.EstadoSync != EstadoSync.Sincronizado)
            .OrderBy(p => p.FechaModificacionUtc)
            .ToListAsync();
    }

    public async Task<int> ContarPendientesAsync()
    {
        await InicializarAsync();
        return await _db!.Table<PersonaLocal>()
            .Where(p => p.EstadoSync != EstadoSync.Sincronizado)
            .CountAsync();
    }

    public Task<DateTime?> ObtenerUltimaSincronizacionUtcAsync()
    {
        var texto = Preferences.Default.Get<string?>(UltimaSyncKey, null);
        if (DateTime.TryParse(texto, null, System.Globalization.DateTimeStyles.RoundtripKind, out var fecha))
        {
            return Task.FromResult<DateTime?>(fecha);
        }
        return Task.FromResult<DateTime?>(null);
    }

    public Task GuardarUltimaSincronizacionUtcAsync(DateTime fechaUtc)
    {
        Preferences.Default.Set(UltimaSyncKey, fechaUtc.ToUniversalTime().ToString("O"));
        return Task.CompletedTask;
    }
}

