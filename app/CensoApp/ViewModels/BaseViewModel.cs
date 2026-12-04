using CensoApp.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CensoApp.ViewModels;

public partial class BaseViewModel : ObservableObject
{
    protected readonly IConnectivityService ConnectivityService;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private bool sinConexion;

    [ObservableProperty]
    private string mensajeError = string.Empty;

    public BaseViewModel(IConnectivityService connectivityService)
    {
        ConnectivityService = connectivityService;
        SinConexion = !connectivityService.EstaConectado;
        connectivityService.ConectividadCambio += (_, conectado) =>
        {
            SinConexion = !conectado;
        };
    }
}

