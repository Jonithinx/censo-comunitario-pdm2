using CensoApp.Models;
using CensoApp.Services.Interfaces;

namespace CensoApp.Services;

public class LocationService : ILocationService
{
    private readonly IDialogService _dialogService;

    public LocationService(IDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    public async Task<UbicacionCaptura?> CapturarUbicacionAsync()
    {
        var estado = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (estado != PermissionStatus.Granted)
        {
            estado = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        }

        if (estado != PermissionStatus.Granted)
        {
            await _dialogService.MostrarPermisoRechazadoAsync("ubicación");
            return null;
        }

        try
        {
            var solicitud = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var ubicacion = await Geolocation.Default.GetLocationAsync(solicitud, cts.Token);
            if (ubicacion is null)
            {
                return null;
            }

            return new UbicacionCaptura(ubicacion.Latitude, ubicacion.Longitude, ubicacion.Accuracy);
        }
        catch
        {
            return null;
        }
    }
}

