using System;
using System.Collections.Generic;
using System.Linq;

namespace SpoolManApp.Services;

/// <summary>
/// Service for clustering colors by similarity using CIEDE2000 color distance algorithm
/// </summary>
public class ColorClusteringService
{
    // Fixed color clusters
    private static readonly Dictionary<string, string> FixedClusters = new()
    {
        { "000000", "Black" },
        { "40A0FF", "Light Blue" },      // Brighter blue to differentiate from grey
        { "0000FF", "Blue" },
        { "FF0000", "Red" },
        { "FFFF00", "Yellow" },
        { "FFA500", "Orange" },
        { "A0FFA0", "Light Green" },     // Brighter green to differentiate from white
        { "006400", "Dark Green" },
        { "F0F0F0", "White" },           // Off-white to catch bone/natural colors
        { "A0A0A0", "Grey" }             // Lighter grey to catch silver/transparent
    };

    private static readonly Dictionary<string, (double L, double A, double B)> ClusterLab = new();

    static ColorClusteringService()
    {
        // Pre-calculate LAB values for all cluster colors
        foreach (var cluster in FixedClusters.Keys)
        {
            ClusterLab[cluster] = HexToLab(cluster);
        }
    }

    /// <summary>
    /// Get the cluster name for a hex color
    /// </summary>
    public string GetColorName(string hexColor)
    {
        var normalized = NormalizeHexColor(hexColor);
        if (string.IsNullOrEmpty(normalized))
            return "Unknown";

        var lab = HexToLab(normalized);
        
        // Find nearest cluster
        var nearest = ClusterLab
            .Select(c => new { Hex = c.Key, Distance = CalculateCIEDE2000(c.Value, lab) })
            .OrderBy(x => x.Distance)
            .First();

        return FixedClusters[nearest.Hex];
    }

    /// <summary>
    /// Cluster colors by fixed clusters
    /// </summary>
    /// <param name="colors">Dictionary of hex color codes to their weights/amounts</param>
    /// <returns>Dictionary of cluster names to total amounts</returns>
    public Dictionary<string, double> ClusterColorsByName(Dictionary<string, double> colors)
    {
        var clusterTotals = new Dictionary<string, double>();

        foreach (var color in colors)
        {
            var clusterName = GetColorName(color.Key);
            if (!clusterTotals.ContainsKey(clusterName))
            {
                clusterTotals[clusterName] = 0;
            }
            clusterTotals[clusterName] += color.Value;
        }

        return clusterTotals;
    }

    /// <summary>
    /// Get the representative hex color for a cluster name
    /// </summary>
    public string GetClusterHex(string clusterName)
    {
        return FixedClusters.FirstOrDefault(x => x.Value == clusterName).Key ?? "808080";
    }

    private static string NormalizeHexColor(string hex)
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

    private static (double R, double G, double B) HexToRgb(string hex)
    {
        hex = NormalizeHexColor(hex);
        var r = Convert.ToInt32(hex.Substring(0, 2), 16);
        var g = Convert.ToInt32(hex.Substring(2, 2), 16);
        var b = Convert.ToInt32(hex.Substring(4, 2), 16);
        return (r, g, b);
    }

    private static (double L, double A, double B) HexToLab(string hex)
    {
        var rgb = HexToRgb(hex);
        return RgbToLab(rgb.R, rgb.G, rgb.B);
    }

    private static (double L, double A, double B) RgbToLab(double r, double g, double b)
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

    private static double CalculateCIEDE2000(
        (double L, double A, double B) lab1,
        (double L, double A, double B) lab2)
    {
        // Simplified CIEDE2000 calculation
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
}
