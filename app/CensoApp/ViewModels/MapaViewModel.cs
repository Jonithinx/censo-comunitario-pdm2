using System.Collections.ObjectModel;
using CensoApp.Models;
using CensoApp.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CensoApp.ViewModels;

public record MapaPinItem(
    string Label,
    string Address,
    Location Location,
    string CoordenadasTexto);

public partial class MapaViewModel : BaseViewModel
{
    private readonly ILocalDatabaseService _localDb;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private ObservableCollection<SectorLocal> sectores = new();

    [ObservableProperty]
    private SectorLocal? sectorSeleccionado;

    [ObservableProperty]
    private ObservableCollection<MapaPinItem> pines = new();

    [ObservableProperty]
    private int totalConUbicacion;

    public MapaViewModel(
        ILocalDatabaseService localDb,
        IDialogService dialogService,
        IConnectivityService connectivityService) : base(connectivityService)
    {
        _localDb = localDb;
        _dialogService = dialogService;
    }

    partial void OnSectorSeleccionadoChanged(SectorLocal? value)
    {
        _ = CargarPinesAsync();
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        await _localDb.InicializarAsync();
        var guardados = await _localDb.ObtenerSectoresAsync();
        var lista = new List<SectorLocal> { new() { Id = 0, Nombre = "Todos los sectores" } };
        lista.AddRange(guardados);

        var actualId = SectorSeleccionado?.Id ?? 0;
        Sectores = new ObservableCollection<SectorLocal>(lista);
        SectorSeleccionado = Sectores.FirstOrDefault(s => s.Id == actualId) ?? Sectores.First();

        await CargarPinesAsync();
    }

    [RelayCommand]
    public async Task CargarPinesAsync()
    {
        var sectorId = SectorSeleccionado is not null && SectorSeleccionado.Id > 0
            ? SectorSeleccionado.Id
            : (int?)null;

        var personas = await _localDb.ObtenerPersonasConUbicacionAsync(sectorId);
        var nuevosPines = personas
            .Where(p => p.Latitud.HasValue && p.Longitud.HasValue)
            .Select(p => new MapaPinItem(
                p.NombreCompleto,
                $"{p.SectorNombre} - {p.Direccion}",
                new Location(p.Latitud!.Value, p.Longitud!.Value),
                $"Lat {p.Latitud:F5}, Lon {p.Longitud:F5}"))
            .ToList();

        Pines = new ObservableCollection<MapaPinItem>(nuevosPines);
        TotalConUbicacion = nuevosPines.Count;
    }

    [RelayCommand]
    private async Task AbrirPinEnMapaExternoAsync(MapaPinItem? pin)
    {
        if (pin is null)
        {
            return;
        }

        await _dialogService.AbrirMapaExternoAsync(pin.Location.Latitude, pin.Location.Longitude, pin.Label);
    }
}
