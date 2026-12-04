using System.Collections.ObjectModel;
using CensoApp.Models;
using CensoApp.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CensoApp.ViewModels;

public partial class PendientesViewModel : BaseViewModel
{
    private readonly ILocalDatabaseService _localDb;
    private readonly ISyncService _syncService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private ObservableCollection<PersonaLocal> pendientes = new();

    [ObservableProperty]
    private string estadoResumen = "Sin registros pendientes";

    public PendientesViewModel(
        ILocalDatabaseService localDb,
        ISyncService syncService,
        IDialogService dialogService,
        IConnectivityService connectivityService) : base(connectivityService)
    {
        _localDb = localDb;
        _syncService = syncService;
        _dialogService = dialogService;

        _syncService.SincronizacionCompletada += async (_, resultado) =>
        {
            EstadoResumen = resultado.Mensaje;
            await CargarAsync();
        };
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        var lista = await _localDb.ObtenerPendientesAsync();
        Pendientes = new ObservableCollection<PersonaLocal>(lista);
        EstadoResumen = lista.Count == 0
            ? "Todos los registros están sincronizados con el servidor."
            : $"Hay {lista.Count} registros locales esperando sincronización.";
    }

    [RelayCommand]
    private async Task SincronizarAhoraAsync()
    {
        if (IsBusy)
        {
            return;
        }

        if (!ConnectivityService.EstaConectado)
        {
            await _dialogService.MostrarAlertaAsync("Sin conexión", "Conecte el dispositivo a internet para sincronizar los registros pendientes.");
            return;
        }

        IsBusy = true;
        try
        {
            var resultado = await _syncService.SincronizarAsync();
            EstadoResumen = resultado.Mensaje;
            await CargarAsync();
            await _dialogService.MostrarSnackbarAsync(resultado.Mensaje);
        }
        finally
        {
            IsBusy = false;
        }
    }
}

