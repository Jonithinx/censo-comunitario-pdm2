using System.Net;
using System.Net.Http.Headers;
using CensoApp.Services.Interfaces;

namespace CensoApp.Services;

public class AuthHandler : DelegatingHandler
{
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigationService;

    public AuthHandler(ISessionService sessionService, INavigationService navigationService)
    {
        _sessionService = sessionService;
        _navigationService = navigationService;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var esLogin = request.RequestUri?.AbsolutePath.EndsWith("/api/auth/login", StringComparison.OrdinalIgnoreCase) == true;

        if (!esLogin)
        {
            var token = await _sessionService.ObtenerTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && !esLogin)
        {
            await _sessionService.CerrarSesionAsync();
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await _navigationService.IrAAsync("//login");
            });
        }

        return response;
    }
}

