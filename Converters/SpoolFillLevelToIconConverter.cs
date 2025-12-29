using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SpoolManApp.Converters;

public class SpoolFillLevelToIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not SpoolManApp.Models.Spool spool)
            return null;

        // Berechne Füllstand in Prozent
        double fillPercentage = 0;
        
        if (spool.InitialWeight.HasValue && spool.InitialWeight.Value > 0)
        {
            var remaining = spool.RemainingWeight ?? 0;
            fillPercentage = (remaining / spool.InitialWeight.Value) * 100.0;
        }
        else if (spool.RemainingWeight.HasValue)
        {
            // Fallback: Wenn InitialWeight nicht gesetzt ist, schätze basierend auf RemainingWeight
            // Annahme: 1000g ist "voll"
            fillPercentage = (spool.RemainingWeight.Value / 1000.0) * 100.0;
        }

        // Wähle Icon basierend auf Füllstand
        string iconName = fillPercentage switch
        {
            >= 80 => "spool_full.png",
            >= 60 => "spool_high.png",
            >= 40 => "spool_medium.png",
            >= 20 => "spool_low.png",
            _ => "spool_empty.png"
        };

        var uri = new Uri($"avares://SpoolManApp/Assets/{iconName}");
        return new Bitmap(AssetLoader.Open(uri));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
