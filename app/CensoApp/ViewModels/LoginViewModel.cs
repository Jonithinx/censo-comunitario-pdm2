using CensoApp.Models;
using CensoApp.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CensoApp.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigationService;
    private readonly ISyncService _syncService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private string nombreUsuario = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private bool ocultarPassword = true;

    [ObservableProperty]
    private bool recordarUsuario = true;

    [ObservableProperty]
    private string textoBotonPassword = "Mostrar";

    public LoginViewModel(
        IApiService apiService,
        ISessionService sessionService,
        INavigationService navigationService,
        ISyncService syncService,
        IDialogService dialogService,
        IConnectivityService connectivityService) : base(connectivityService)
    {
        _apiService = apiService;
        _sessionService = sessionService;
        _navigationService = navigationService;
        _syncService = syncService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    public async Task InicializarAsync()
    {
        MensajeError = string.Empty;
        var usuarioRecordado = await _sessionService.ObtenerUsuarioRecordadoAsync();
        if (!string.IsNullOrWhiteSpace(usuarioRecordado))
        {
            NombreUsuario = usuarioRecordado;
            RecordarUsuario = true;
        }

        if (await _sessionService.TieneTokenVigenteAsync())
        {
            _syncService.IniciarEscuchaRed();
            await _navigationService.IrAAsync("//main");
        }
    }

    [RelayCommand]
    private void AlternarVisibilidadPassword()
    {
        OcultarPassword = !OcultarPassword;
        TextoBotonPassword = OcultarPassword ? "Mostrar" : "Ocultar";
    }

    [RelayCommand]
    public async Task IniciarSesionAsync()
    {
        if (IsBusy)
        {
            return;
        }

        MensajeError = string.Empty;

        if (string.IsNullOrWhiteSpace(NombreUsuario) || string.IsNullOrWhiteSpace(Password))
        {
            MensajeError = "Ingrese su nombre de usuario y contraseña.";
            return;
        }

        if (!ConnectivityService.EstaConectado)
        {
            MensajeError = "Se requiere conexión a internet para iniciar sesión por primera vez.";
            return;
        }

        IsBusy = true;
        try
        {
            var respuesta = await _apiService.LoginAsync(new LoginRequest(NombreUsuario.Trim(), Password));
            if (!respuesta.Exitoso || respuesta.Data is null)
            {
                MensajeError = respuesta.Error ?? "No se pudo iniciar sesión.";
                return;
            }

            await _sessionService.GuardarSesionAsync(respuesta.Data, RecordarUsuario);
            Password = string.Empty;
            _syncService.IniciarEscuchaRed();
            await _dialogService.MostrarToastAsync($"Bienvenido, {respuesta.Data.Usuario.NombreCompleto}");
            await _navigationService.IrAAsync("//main");
        }
        finally
        {
            IsBusy = false;
        }
    }
}

