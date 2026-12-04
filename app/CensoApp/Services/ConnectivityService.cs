using CensoApp.Services.Interfaces;

namespace CensoApp.Services;

public class ConnectivityService : IConnectivityService
{
    public ConnectivityService()
    {
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    }

    public bool EstaConectado => Connectivity.Current.NetworkAccess == NetworkAccess.Internet;

    public event EventHandler<bool>? ConectividadCambio;

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        var conectado = e.NetworkAccess == NetworkAccess.Internet;
        ConectividadCambio?.Invoke(this, conectado);
    }
}

