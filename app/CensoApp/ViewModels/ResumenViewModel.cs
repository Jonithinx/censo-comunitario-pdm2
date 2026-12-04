using System.Collections.ObjectModel;
using System.Text;
using CensoApp.Models;
using CensoApp.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CensoApp.ViewModels;

public partial class ResumenViewModel : BaseViewModel
{
    private readonly IApiService _apiService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private int totalPersonas;

    [ObservableProperty]
    private ObservableCollection<ConteoCategoriaItem> porSector = new();

    [ObservableProperty]
    private ObservableCollection<ConteoCategoriaItem> porSexo = new();

    [ObservableProperty]
    private ObservableCollection<ConteoCategoriaItem> porRangoEdad = new();

    public ResumenViewModel(
        IApiService apiService,
        IDialogService dialogService,
        IConnectivityService connectivityService) : base(connectivityService)
    {
        _apiService = apiService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        MensajeError = string.Empty;
        try
        {
            var resp = await _apiService.ObtenerResumenAsync();
            if (!resp.Exitoso || resp.Data is null)
            {
                MensajeError = resp.Error ?? "No se pudo cargar el resumen.";
                if (resp.StatusCode == 403)
                {
                    await _dialogService.MostrarAlertaAsync("Sin permisos", MensajeError);
                }
                return;
            }

            TotalPersonas = resp.Data.TotalPersonas;
            PorSector = new ObservableCollection<ConteoCategoriaItem>(resp.Data.PorSector);
            PorSexo = new ObservableCollection<ConteoCategoriaItem>(resp.Data.PorSexo);
            PorRangoEdad = new ObservableCollection<ConteoCategoriaItem>(resp.Data.PorRangoEdad);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportarCsvAsync()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Grupo,Categoria,Cantidad");
        sb.AppendLine($"Total,Personas censadas,{TotalPersonas}");

        foreach (var item in PorSector)
        {
            sb.AppendLine($"Sector,\"{item.Categoria}\",{item.Cantidad}");
        }

        foreach (var item in PorSexo)
        {
            sb.AppendLine($"Sexo,\"{item.Categoria}\",{item.Cantidad}");
        }

        foreach (var item in PorRangoEdad)
        {
            sb.AppendLine($"Rango de edad,\"{item.Categoria}\",{item.Cantidad}");
        }

        var nombreArchivo = $"resumen_censo_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        var ruta = Path.Combine(FileSystem.CacheDirectory, nombreArchivo);
        await File.WriteAllTextAsync(ruta, sb.ToString(), Encoding.UTF8);

        await _dialogService.CompartirArchivoAsync(ruta, "Exportar resumen del censo en CSV");
    }
}

