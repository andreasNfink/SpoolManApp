using System;
using System.Globalization;
using Avalonia.Data.Converters;
using SpoolManApp.Services;

namespace SpoolManApp.Converters;

/// <summary>
/// Converts hex color code to human-readable color name
/// </summary>
public class ColorHexToNameConverter : IValueConverter
{
    private static readonly ColorClusteringService _colorService = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string hexColor || string.IsNullOrWhiteSpace(hexColor))
            return "Unknown";

        return _colorService.GetColorName(hexColor);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
