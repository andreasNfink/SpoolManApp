using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SpoolManApp.Converters;

/// <summary>
/// Converts manufacturer name to logo path
/// Logo filename is manufacturer name lowercase, trimmed, no spaces
/// </summary>
public class ManufacturerNameToLogoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string manufacturerName || string.IsNullOrWhiteSpace(manufacturerName))
            return null;

        try
        {
            // Normalize manufacturer name: lowercase, trimmed, no spaces
            var logoFileName = manufacturerName.Trim().ToLowerInvariant().Replace(" ", "");
            
            // Try PNG first, then JPG
            foreach (var extension in new[] { ".png", ".jpg" })
            {
                try
                {
                    var assetPath = $"avares://SpoolManApp/Assets/manufacturerlogos/{logoFileName}{extension}";
                    var uri = new Uri(assetPath);
                    return new Bitmap(AssetLoader.Open(uri));
                }
                catch
                {
                    // Try next extension
                }
            }
            
            return null;
        }
        catch
        {
            // Logo not found, return null to hide image
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
