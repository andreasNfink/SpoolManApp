using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace SpoolManApp.Converters;

/// <summary>
/// Converts a boolean to a color (true = red for warnings, false = green)
/// </summary>
public class BoolToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isNegative)
        {
            return isNegative 
                ? new SolidColorBrush(Color.Parse("#FF4444"))  // Red for negative
                : new SolidColorBrush(Color.Parse("#90EE90")); // Light green for positive
        }

        return new SolidColorBrush(Color.Parse("#E0E0E0")); // Default
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
