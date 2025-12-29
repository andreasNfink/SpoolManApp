using System;
using System.Collections.Generic;
using System.Linq;

namespace SpoolManApp.Services;

/// <summary>
/// Service for clustering colors by similarity using CIEDE2000 color distance algorithm
/// </summary>
public class ColorClusteringService
{
    private const double DefaultSimilarityThreshold = 20.0; // CIEDE2000 distance threshold

    /// <summary>
    /// Cluster colors by similarity
    /// </summary>
    /// <param name="colors">Dictionary of hex color codes to their weights/amounts</param>
    /// <param name="threshold">Similarity threshold (0-100, lower = more similar required)</param>
    /// <returns>Dictionary of cluster representatives to total amounts</returns>
    public Dictionary<string, double> ClusterColors(Dictionary<string, double> colors, double threshold = DefaultSimilarityThreshold)
    {
        if (colors == null || colors.Count == 0)
            return new Dictionary<string, double>();

        var clusters = new List<ColorCluster>();

        foreach (var color in colors.OrderByDescending(c => c.Value))
        {
            var hexColor = NormalizeHexColor(color.Key);
            if (string.IsNullOrEmpty(hexColor))
                continue;

            var lab = HexToLab(hexColor);
            var matchedCluster = clusters.FirstOrDefault(c => CalculateCIEDE2000(c.RepresentativeLab, lab) <= threshold);

            if (matchedCluster != null)
            {
                matchedCluster.TotalAmount += color.Value;
                matchedCluster.Colors.Add(hexColor);
            }
            else
            {
                clusters.Add(new ColorCluster
                {
                    Representative = hexColor,
                    RepresentativeLab = lab,
                    TotalAmount = color.Value,
                    Colors = new List<string> { hexColor }
                });
            }
        }

        return clusters.ToDictionary(c => c.Representative, c => c.TotalAmount);
    }

    /// <summary>
    /// Get a human-readable color name for a hex color
    /// </summary>
    public string GetColorName(string hexColor)
    {
        hexColor = NormalizeHexColor(hexColor);
        if (string.IsNullOrEmpty(hexColor))
            return "Unknown";

        var rgb = HexToRgb(hexColor);
        
        // Simple color naming based on RGB values
        var r = rgb.R;
        var g = rgb.G;
        var b = rgb.B;
        
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;
        
        // Grayscale check - but first check if it's actually a dark green/brown
        if (delta < 30)
        {
            // Check if there's a green tint in dark colors
            if (max < 130 && g > r && g > b)
                return "Green Dark";
            
            if (max < 50) return "Black";
            if (max < 130) return "Gray Dark";
            if (max < 200) return "Gray";
            if (max < 240) return "Gray Light";
            return "White";
        }
        
        // Color hue determination
        if (r == max)
        {
            if (g > b)
            {
                // Check for brown/dark colors
                if (max < 100) return "Brown";
                return g > 150 ? "Yellow" : "Orange";
            }
            // Red family
            if (max < 100) return "Red Dark";
            return "Red";
        }
        if (g == max)
        {
            // Cyan has high green AND high blue, green has high green but lower blue
            if (b > 100 && b > g * 0.6)
                return "Cyan";
            
            // Dark green check
            if (max < 100)
                return "Green Dark";
            
            return "Green";
        }
        // b == max (Blue family)
        if (r > g)
        {
            // Purple/Magenta family
            if (max < 100) return "Purple Dark";
            return "Magenta";
        }
        else
        {
            // Blue family - distinguish light blue from regular/dark blue
            if (max > 200 && b > 200 && min > 150)
                return "Blue Light";
            if (max < 100)
                return "Blue Dark";
            return "Blue";
        }
    }

    private string NormalizeHexColor(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return string.Empty;

        hex = hex.Trim().TrimStart('#');
        
        // Handle 3-digit hex codes
        if (hex.Length == 3)
            hex = string.Concat(hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]);
        
        // Take only first 6 characters (ignore alpha)
        if (hex.Length >= 6)
            hex = hex.Substring(0, 6);
        else
            return string.Empty;

        return hex.ToUpper();
    }

    private (double R, double G, double B) HexToRgb(string hex)
    {
        hex = NormalizeHexColor(hex);
        var r = Convert.ToInt32(hex.Substring(0, 2), 16);
        var g = Convert.ToInt32(hex.Substring(2, 2), 16);
        var b = Convert.ToInt32(hex.Substring(4, 2), 16);
        return (r, g, b);
    }

    private (double L, double A, double B) HexToLab(string hex)
    {
        var rgb = HexToRgb(hex);
        return RgbToLab(rgb.R, rgb.G, rgb.B);
    }

    private (double L, double A, double B) RgbToLab(double r, double g, double b)
    {
        // Convert RGB to XYZ
        r = r / 255.0;
        g = g / 255.0;
        b = b / 255.0;

        r = r > 0.04045 ? Math.Pow((r + 0.055) / 1.055, 2.4) : r / 12.92;
        g = g > 0.04045 ? Math.Pow((g + 0.055) / 1.055, 2.4) : g / 12.92;
        b = b > 0.04045 ? Math.Pow((b + 0.055) / 1.055, 2.4) : b / 12.92;

        r *= 100;
        g *= 100;
        b *= 100;

        var x = r * 0.4124564 + g * 0.3575761 + b * 0.1804375;
        var y = r * 0.2126729 + g * 0.7151522 + b * 0.0721750;
        var z = r * 0.0193339 + g * 0.1191920 + b * 0.9503041;

        // Convert XYZ to LAB (D65 illuminant)
        x /= 95.047;
        y /= 100.000;
        z /= 108.883;

        x = x > 0.008856 ? Math.Pow(x, 1.0 / 3.0) : (7.787 * x) + (16.0 / 116.0);
        y = y > 0.008856 ? Math.Pow(y, 1.0 / 3.0) : (7.787 * y) + (16.0 / 116.0);
        z = z > 0.008856 ? Math.Pow(z, 1.0 / 3.0) : (7.787 * z) + (16.0 / 116.0);

        var L = (116.0 * y) - 16.0;
        var A = 500.0 * (x - y);
        var B = 200.0 * (y - z);

        return (L, A, B);
    }

    private double CalculateCIEDE2000(
        (double L, double A, double B) lab1,
        (double L, double A, double B) lab2)
    {
        // Simplified CIEDE2000 calculation
        // For a full implementation, use the complete CIEDE2000 formula
        // This is a close approximation for performance

        var deltaL = lab2.L - lab1.L;
        var deltaA = lab2.A - lab1.A;
        var deltaB = lab2.B - lab1.B;

        var c1 = Math.Sqrt(lab1.A * lab1.A + lab1.B * lab1.B);
        var c2 = Math.Sqrt(lab2.A * lab2.A + lab2.B * lab2.B);
        var deltaC = c2 - c1;

        var deltaH = Math.Sqrt(deltaA * deltaA + deltaB * deltaB - deltaC * deltaC);
        if (double.IsNaN(deltaH))
            deltaH = 0;

        var sl = 1.0;
        var sc = 1.0 + 0.045 * c1;
        var sh = 1.0 + 0.015 * c1;

        var deltaE = Math.Sqrt(
            Math.Pow(deltaL / sl, 2) +
            Math.Pow(deltaC / sc, 2) +
            Math.Pow(deltaH / sh, 2)
        );

        return deltaE;
    }

    private class ColorCluster
    {
        public string Representative { get; set; } = string.Empty;
        public (double L, double A, double B) RepresentativeLab { get; set; }
        public double TotalAmount { get; set; }
        public List<string> Colors { get; set; } = new();
    }
}
