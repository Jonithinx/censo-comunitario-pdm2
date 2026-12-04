using CensoApp.Services.Interfaces;
using SkiaSharp;

namespace CensoApp.Services;

public class MediaService : IMediaService
{
    private const int MaxLado = 1280;
    private const int CalidadJpeg = 75;
    private readonly IDialogService _dialogService;

    public MediaService(IDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    public async Task<string?> TomarFotoBase64Async()
    {
        var estado = await Permissions.CheckStatusAsync<Permissions.Camera>();
        if (estado != PermissionStatus.Granted)
        {
            estado = await Permissions.RequestAsync<Permissions.Camera>();
        }

        if (estado != PermissionStatus.Granted)
        {
            await _dialogService.MostrarPermisoRechazadoAsync("cámara");
            return null;
        }

        if (!MediaPicker.Default.IsCaptureSupported)
        {
            await _dialogService.MostrarAlertaAsync("Cámara no disponible", "Este dispositivo no permite capturar fotografías.");
            return null;
        }

        var archivo = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions
        {
            Title = "Tomar fotografía de la persona"
        });

        if (archivo is null)
        {
            return null;
        }

        return await ProcesarImagenABase64Async(archivo);
    }

    public async Task<string?> ElegirDeGaleriaBase64Async()
    {
        var archivos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions
        {
            Title = "Seleccionar fotografía de galería"
        });

        var archivo = archivos?.FirstOrDefault();
        if (archivo is null)
        {
            return null;
        }

        return await ProcesarImagenABase64Async(archivo);
    }

    private static async Task<string?> ProcesarImagenABase64Async(FileResult archivo)
    {
        await using var stream = await archivo.OpenReadAsync();
        using var original = SKBitmap.Decode(stream);
        if (original is null)
        {
            return null;
        }

        var ancho = original.Width;
        var alto = original.Height;

        if (ancho > MaxLado || alto > MaxLado)
        {
            var escala = Math.Min((float)MaxLado / ancho, (float)MaxLado / alto);
            ancho = Math.Max(1, (int)Math.Round(ancho * escala));
            alto = Math.Max(1, (int)Math.Round(alto * escala));
        }

        using var redimensionada = ancho == original.Width && alto == original.Height
            ? original
            : original.Resize(new SKImageInfo(ancho, alto), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));

        if (redimensionada is null)
        {
            return null;
        }

        using var imagen = SKImage.FromBitmap(redimensionada);
        using var datos = imagen.Encode(SKEncodedImageFormat.Jpeg, CalidadJpeg);
        return Convert.ToBase64String(datos.ToArray());
    }
}

