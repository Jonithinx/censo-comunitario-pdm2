using Censo.Application.Exceptions;
using Censo.Domain.Exceptions;

namespace Censo.Application.Services;

public static class FotoValidator
{
    private const int MaxBytes = 1048576;

    public static string ValidarYNormalizar(string fotoBase64)
    {
        if (string.IsNullOrWhiteSpace(fotoBase64))
        {
            throw new DomainValidationException("La fotografía es obligatoria.");
        }

        var limpio = fotoBase64.Trim();
        var indiceComa = limpio.IndexOf(',');
        if (limpio.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) && indiceComa > 0)
        {
            limpio = limpio[(indiceComa + 1)..];
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(limpio);
        }
        catch (FormatException)
        {
            throw new DomainValidationException("La fotografía no contiene un texto Base64 válido.");
        }

        if (bytes.Length == 0)
        {
            throw new DomainValidationException("La fotografía está vacía.");
        }

        if (bytes.Length > MaxBytes)
        {
            throw new PayloadTooLargeException("La fotografía supera el tamaño máximo permitido de 1 MB.");
        }

        if (!EsJpeg(bytes) && !EsPng(bytes))
        {
            throw new DomainValidationException("La fotografía debe estar en formato JPEG o PNG válido.");
        }

        return limpio;
    }

    private static bool EsJpeg(byte[] bytes)
    {
        return bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
    }

    private static bool EsPng(byte[] bytes)
    {
        return bytes.Length >= 8
            && bytes[0] == 0x89
            && bytes[1] == 0x50
            && bytes[2] == 0x4E
            && bytes[3] == 0x47
            && bytes[4] == 0x0D
            && bytes[5] == 0x0A
            && bytes[6] == 0x1A
            && bytes[7] == 0x0A;
    }
}

