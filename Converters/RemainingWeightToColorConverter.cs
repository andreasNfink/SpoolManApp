using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using SpoolManApp.Models;

namespace SpoolManApp.Converters;

/// <summary>
/// Converts remaining weight to a color based on fill percentage
/// Green = >70%, Yellow = 30-70%, Orange = 10-30%, Red = <10%
/// </summary>
public class RemainingWeightToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not Spool spool)
            return new SolidColorBrush(Colors.White);

        if (!spool.RemainingWeight.HasValue || !spool.InitialWeight.HasValue || spool.InitialWeight.Value == 0)
            return new SolidColorBrush(Colors.LightGray);

        var percentage = (spool.RemainingWeight.Value / spool.InitialWeight.Value) * 100.0;

        if (percentage > 70)
            return new SolidColorBrush(Color.Parse("#4CAF50")); // Green
        if (percentage > 30)
            return new SolidColorBrush(Color.Parse("#FFC107")); // Yellow/Amber
        if (percentage > 10)
            return new SolidColorBrush(Color.Parse("#FF9800")); // Orange
        
        return new SolidColorBrush(Color.Parse("#F44336")); // Red
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
