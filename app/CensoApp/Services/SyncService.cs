using CensoApp.Models;
using CensoApp.Services.Interfaces;

namespace CensoApp.Services;

public class SyncService : ISyncService
{
    private readonly IApiService _apiService;
    private readonly ILocalDatabaseService _localDb;
    private readonly IConnectivityService _connectivity;
    private readonly ISessionService _sessionService;
    private readonly INotificationService _notificationService;
    private readonly SemaphoreSlim _syncLock = new(1, 1);
    private bool _escuchando;

    public SyncService(
        IApiService apiService,
        ILocalDatabaseService localDb,
        IConnectivityService connectivity,
        ISessionService sessionService,
        INotificationService notificationService)
    {
        _apiService = apiService;
        _localDb = localDb;
        _connectivity = connectivity;
        _sessionService = sessionService;
        _notificationService = notificationService;
    }

    public bool Sincronizando { get; private set; }

    public event EventHandler<SyncResultado>? SincronizacionCompletada;

    public void IniciarEscuchaRed()
    {
        if (_escuchando)
        {
            return;
        }

        _escuchando = true;
        _connectivity.ConectividadCambio += async (_, conectado) =>
        {
            if (conectado && await _sessionService.TieneTokenVigenteAsync())
            {
                await SincronizarAsync();
            }
        };
    }

    public async Task<SyncResultado> SincronizarAsync(CancellationToken cancellationToken = default)
    {
        if (!_connectivity.EstaConectado)
        {
            return new SyncResultado(0, 0, 0, "Sin conexión a internet.");
        }

        if (!await _sessionService.TieneTokenVigenteAsync())
        {
            return new SyncResultado(0, 0, 0, "No hay sesión activa para sincronizar.");
        }

        if (!await _syncLock.WaitAsync(0, cancellationToken))
        {
            return new SyncResultado(0, 0, 0, "Ya existe una sincronización en curso.");
        }

        Sincronizando = true;
        var enviados = 0;
        var descargados = 0;
        var errores = 0;

        try
        {
            var sectoresResp = await _apiService.ObtenerSectoresAsync(cancellationToken);
            if (sectoresResp.Exitoso && sectoresResp.Data is not null)
            {
                var locales = sectoresResp.Data.Select(s => new SectorLocal { Id = s.Id, Nombre = s.Nombre });
                await _localDb.GuardarSectoresAsync(locales);
            }

            var pendientes = await _localDb.ObtenerPendientesAsync();
            foreach (var item in pendientes)
            {
                if (!DateOnly.TryParse(item.FechaNacimientoIso, out var fechaNac))
                {
                    fechaNac = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-20));
                }

                if (item.EstadoSync == EstadoSync.PendienteCrear)
                {
                    var req = new CrearPersonaRequest(
                        item.Id,
                        item.Dni,
                        item.Nombres,
                        item.Apellidos,
                        fechaNac,
                        item.Sexo,
                        item.Telefono,
                        item.SectorId,
                        item.Direccion,
                        item.FotoBase64,
                        item.Latitud,
                        item.Longitud);

                    var resp = await _apiService.CrearPersonaAsync(req, cancellationToken);
                    if (resp.Exitoso && resp.Data is not null)
                    {
                        item.EstadoSync = EstadoSync.Sincronizado;
                        item.UltimoErrorSync = null;
                        item.FechaModificacionUtc = resp.Data.FechaModificacion;
                        item.SectorNombre = resp.Data.SectorNombre;
                        await _localDb.GuardarPersonaAsync(item);
                        enviados++;
                    }
                    else if (resp.StatusCode == 409 && resp.Error?.Contains("identificador", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        item.EstadoSync = EstadoSync.Sincronizado;
                        item.UltimoErrorSync = null;
                        await _localDb.GuardarPersonaAsync(item);
                        enviados++;
                    }
                    else
                    {
                        item.UltimoErrorSync = resp.Error ?? "Error al crear en servidor.";
                        await _localDb.GuardarPersonaAsync(item);
                        errores++;
                    }
                }
                else if (item.EstadoSync == EstadoSync.PendienteEditar)
                {
                    var req = new ActualizarPersonaRequest(
                        item.Dni,
                        item.Nombres,
                        item.Apellidos,
                        fechaNac,
                        item.Sexo,
                        item.Telefono,
                        item.SectorId,
                        item.Direccion,
                        item.FotoBase64,
                        item.Latitud,
                        item.Longitud);

                    var resp = await _apiService.ActualizarPersonaAsync(item.Id, req, cancellationToken);
                    if (resp.Exitoso && resp.Data is not null)
                    {
                        item.EstadoSync = EstadoSync.Sincronizado;
                        item.UltimoErrorSync = null;
                        item.FechaModificacionUtc = resp.Data.FechaModificacion;
                        item.SectorNombre = resp.Data.SectorNombre;
                        await _localDb.GuardarPersonaAsync(item);
                        enviados++;
                    }
                    else
                    {
                        item.UltimoErrorSync = resp.Error ?? "Error al actualizar en servidor.";
                        await _localDb.GuardarPersonaAsync(item);
                        errores++;
                    }
                }
                else if (item.EstadoSync == EstadoSync.PendienteEliminar)
                {
                    var resp = await _apiService.EliminarPersonaAsync(item.Id, cancellationToken);
                    if (resp.Exitoso || resp.StatusCode == 404)
                    {
                        await _localDb.EliminarFisicamenteAsync(item.Id);
                        enviados++;
                    }
                    else
                    {
                        item.UltimoErrorSync = resp.Error ?? "Error al eliminar en servidor.";
                        await _localDb.GuardarPersonaAsync(item);
                        errores++;
                    }
                }
            }

            var desdeUtc = await _localDb.ObtenerUltimaSincronizacionUtcAsync();
            var cambiosResp = await _apiService.ObtenerCambiosAsync(desdeUtc, cancellationToken);
            if (cambiosResp.Exitoso && cambiosResp.Data is not null)
            {
                await _localDb.GuardarPersonasDesdeServidorAsync(cambiosResp.Data);
                descargados = cambiosResp.Data.Count;
                await _localDb.GuardarUltimaSincronizacionUtcAsync(DateTime.UtcNow);
            }

            var restantes = await _localDb.ContarPendientesAsync();
            await _notificationService.NotificarSincronizacionAsync(enviados, errores);
            await _notificationService.ActualizarRecordatorioPendientesAsync(restantes);

            var mensaje = $"Sincronización completa: {enviados} enviados, {descargados} actualizados y {errores} errores.";
            var resultado = new SyncResultado(enviados, descargados, errores, mensaje);
            SincronizacionCompletada?.Invoke(this, resultado);
            return resultado;
        }
        finally
        {
            Sincronizando = false;
            _syncLock.Release();
        }
    }
}

