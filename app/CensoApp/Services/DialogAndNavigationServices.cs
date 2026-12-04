using CensoApp.Services.Interfaces;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace CensoApp.Services;

public class DialogService : IDialogService
{
    public async Task MostrarAlertaAsync(string titulo, string mensaje, string boton = "Aceptar")
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var pagina = Shell.Current?.CurrentPage ?? Application.Current?.Windows.FirstOrDefault()?.Page;
            if (pagina is not null)
            {
                await pagina.DisplayAlertAsync(titulo, mensaje, boton);
            }
        });
    }

    public async Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar = "Sí", string cancelar = "Cancelar")
    {
        return await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var pagina = Shell.Current?.CurrentPage ?? Application.Current?.Windows.FirstOrDefault()?.Page;
            if (pagina is null)
            {
                return false;
            }
            return await pagina.DisplayAlertAsync(titulo, mensaje, aceptar, cancelar);
        });
    }

    public async Task MostrarToastAsync(string mensaje)
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            try
            {
                var toast = Toast.Make(mensaje, ToastDuration.Short, 14);
                await toast.Show();
            }
            catch
            {
            }
        });
    }

    public async Task MostrarSnackbarAsync(string mensaje)
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            try
            {
                var snackbar = Snackbar.Make(mensaje, duration: TimeSpan.FromSeconds(3));
                await snackbar.Show();
            }
            catch
            {
            }
        });
    }

    public async Task MostrarPermisoRechazadoAsync(string permisoNombre)
    {
        var abrir = await ConfirmarAsync(
            "Permiso requerido",
            $"Se necesita el permiso de {permisoNombre} para utilizar esta función. Puede habilitarlo desde los ajustes de la aplicación.",
            "Abrir ajustes",
            "Cancelar");

        if (abrir)
        {
            MainThread.BeginInvokeOnMainThread(() => AppInfo.ShowSettingsUI());
        }
    }

    public async Task AbrirMapaExternoAsync(double latitud, double longitud, string etiqueta)
    {
        var ubicacion = new Location(latitud, longitud);
        var opciones = new MapLaunchOptions
        {
            Name = etiqueta,
            NavigationMode = NavigationMode.None
        };
        await Map.Default.OpenAsync(ubicacion, opciones);
    }

    public async Task LlamarTelefonoAsync(string telefono)
    {
        if (PhoneDialer.Default.IsSupported)
        {
            PhoneDialer.Default.Open(telefono);
            return;
        }
        await MostrarAlertaAsync("Llamada no disponible", "Este dispositivo no admite llamadas telefónicas.");
    }

    public async Task CompartirArchivoAsync(string rutaArchivo, string titulo)
    {
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = titulo,
            File = new ShareFile(rutaArchivo)
        });
    }
}

public class NavigationService : INavigationService
{
    public async Task IrAAsync(string ruta, IDictionary<string, object>? parametros = null)
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Shell.Current is null)
            {
                return;
            }

            if (parametros is not null && parametros.Count > 0)
            {
                await Shell.Current.GoToAsync(ruta, parametros);
            }
            else
            {
                await Shell.Current.GoToAsync(ruta);
            }
        });
    }

    public async Task VolverAsync()
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Shell.Current is not null)
            {
                await Shell.Current.GoToAsync("..");
            }
        });
    }
}

