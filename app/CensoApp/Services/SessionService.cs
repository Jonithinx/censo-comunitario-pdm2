using System.Text.Json;
using CensoApp.Models;
using CensoApp.Services.Interfaces;

namespace CensoApp.Services;

public class SessionService : ISessionService
{
    private const string TokenKey = "censo_jwt_token";
    private const string ExpiraKey = "censo_jwt_expira";
    private const string UsuarioKey = "censo_usuario_json";
    private const string RecordarKey = "censo_recordar_usuario";

    public async Task GuardarSesionAsync(LoginResponse login, bool recordarUsuario)
    {
        await SecureStorage.Default.SetAsync(TokenKey, login.Token);
        await SecureStorage.Default.SetAsync(ExpiraKey, login.ExpiraEnUtc.ToString("O"));
        await SecureStorage.Default.SetAsync(UsuarioKey, JsonSerializer.Serialize(login.Usuario));

        if (recordarUsuario)
        {
            Preferences.Default.Set(RecordarKey, login.Usuario.NombreUsuario);
        }
        else
        {
            Preferences.Default.Remove(RecordarKey);
        }
    }

    public async Task<string?> ObtenerTokenAsync()
    {
        try
        {
            return await SecureStorage.Default.GetAsync(TokenKey);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> TieneTokenVigenteAsync()
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        try
        {
            var expiraStr = await SecureStorage.Default.GetAsync(ExpiraKey);
            if (!DateTime.TryParse(expiraStr, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expiraUtc))
            {
                return false;
            }

            return expiraUtc > DateTime.UtcNow.AddMinutes(1);
        }
        catch
        {
            return false;
        }
    }

    public async Task<UsuarioSesion?> ObtenerUsuarioActualAsync()
    {
        try
        {
            var json = await SecureStorage.Default.GetAsync(UsuarioKey);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }
            return JsonSerializer.Deserialize<UsuarioSesion>(json);
        }
        catch
        {
            return null;
        }
    }

    public Task<string?> ObtenerUsuarioRecordadoAsync()
    {
        var guardado = Preferences.Default.Get<string?>(RecordarKey, null);
        return Task.FromResult(guardado);
    }

    public Task CerrarSesionAsync()
    {
        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(ExpiraKey);
        SecureStorage.Default.Remove(UsuarioKey);
        return Task.CompletedTask;
    }
}

