using CensoApp.Services.Interfaces;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;

namespace CensoApp.Services;

public class NotificationService : CensoApp.Services.Interfaces.INotificationService
{
    private const int SyncNotificationId = 1001;
    private const int DailyReminderId = 1002;
    private readonly IDialogService _dialogService;
    private bool _permisoVerificado;

    public NotificationService(IDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    private async Task<bool> AsegurarPermisoAsync()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            var estado = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
            if (estado != PermissionStatus.Granted && !_permisoVerificado)
            {
                _permisoVerificado = true;
                estado = await Permissions.RequestAsync<Permissions.PostNotifications>();
                if (estado != PermissionStatus.Granted)
                {
                    await _dialogService.MostrarPermisoRechazadoAsync("notificaciones");
                    return false;
                }
            }
            return estado == PermissionStatus.Granted;
        }
        return true;
    }

    public async Task NotificarSincronizacionAsync(int enviados, int errores)
    {
        try
        {
            if (!await AsegurarPermisoAsync())
            {
                return;
            }

            var request = new NotificationRequest
            {
                NotificationId = SyncNotificationId,
                Title = "Sincronización del Censo",
                Description = $"Finalizada con {enviados} registros enviados y {errores} errores.",
                CategoryType = NotificationCategoryType.Status
            };

            await LocalNotificationCenter.Current.Show(request);
        }
        catch
        {
        }
    }

    public async Task ActualizarRecordatorioPendientesAsync(int cantidadPendientes)
    {
        try
        {
            if (cantidadPendientes <= 0)
            {
                LocalNotificationCenter.Current.Cancel(DailyReminderId);
                return;
            }

            if (!await AsegurarPermisoAsync())
            {
                return;
            }

            var ahora = DateTime.Now;
            var proxima5Pm = new DateTime(ahora.Year, ahora.Month, ahora.Day, 17, 0, 0);
            if (proxima5Pm <= ahora)
            {
                proxima5Pm = proxima5Pm.AddDays(1);
            }

            var request = new NotificationRequest
            {
                NotificationId = DailyReminderId,
                Title = "Registros pendientes por sincronizar",
                Description = $"Tiene {cantidadPendientes} registros locales pendientes en el Censo Rivera Hernández.",
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = proxima5Pm,
                    RepeatType = NotificationRepeat.Daily
                }
            };

            await LocalNotificationCenter.Current.Show(request);
        }
        catch
        {
        }
    }
}
