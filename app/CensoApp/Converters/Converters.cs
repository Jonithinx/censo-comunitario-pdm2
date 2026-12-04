using System.Globalization;
using CensoApp.Models;

namespace CensoApp.Converters;

public class Base64ToImageSourceConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string base64 || string.IsNullOrWhiteSpace(base64))
        {
            return null;
        }

        try
        {
            var limpio = base64.Trim();
            var coma = limpio.IndexOf(',');
            if (limpio.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) && coma > 0)
            {
                limpio = limpio[(coma + 1)..];
            }

            var bytes = System.Convert.FromBase64String(limpio);
            return ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        catch
        {
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return null;
    }
}

public class InvertedBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is bool b ? !b : true;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is bool b ? !b : false;
    }
}

public class StringNotEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is string s && !string.IsNullOrWhiteSpace(s);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return false;
    }
}

public class SyncStatusColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is EstadoSync estado)
        {
            return estado switch
            {
                EstadoSync.PendienteCrear => Color.FromArgb("#D97706"),
                EstadoSync.PendienteEditar => Color.FromArgb("#2563EB"),
                EstadoSync.PendienteEliminar => Color.FromArgb("#DC2626"),
                _ => Color.FromArgb("#0F766E")
            };
        }
        return Color.FromArgb("#0F766E");
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return EstadoSync.Sincronizado;
    }
}

