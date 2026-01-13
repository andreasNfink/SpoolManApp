using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace SpoolManApp.Converters;

/// <summary>
/// Converts a nullable double to a color for display purposes
/// Used in measure popup to show remaining weight in appropriate color
/// </summary>
public class NullableDoubleToColorConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        // values[0] = RemainingWeight (nullable double)
        // values[1] = InitialWeight (string)
        
        if (values.Count < 2)
            return new SolidColorBrush(Colors.White);

        double? remaining = values[0] as double?;
        
        // Parse initial weight from string
        double? initial = null;
        if (values[1] is string initialStr && !string.IsNullOrWhiteSpace(initialStr))
        {
            if (double.TryParse(initialStr.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                initial = parsed;
        }

        // If remaining is negative or null, return red
        if (!remaining.HasValue || remaining.Value < 0)
            return new SolidColorBrush(Color.Parse("#F44336")); // Red

        // If no initial weight, return light gray
        if (!initial.HasValue || initial.Value == 0)
            return new SolidColorBrush(Colors.LightGray);

        // Calculate percentage and return appropriate color
        var percentage = (remaining.Value / initial.Value) * 100.0;

        if (percentage > 70)
            return new SolidColorBrush(Color.Parse("#4CAF50")); // Green
        if (percentage > 30)
            return new SolidColorBrush(Color.Parse("#FFC107")); // Yellow/Amber
        if (percentage > 10)
            return new SolidColorBrush(Color.Parse("#FF9800")); // Orange
        
        return new SolidColorBrush(Color.Parse("#F44336")); // Red
    }
}
