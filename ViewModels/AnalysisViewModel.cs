using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using SpoolManApp.Models;
using SpoolManApp.Services;

namespace SpoolManApp.ViewModels;

public partial class AnalysisViewModel : ViewModelBase
{
    private readonly SpoolmanApiService _apiService;
    private readonly ColorClusteringService _colorService;

    [ObservableProperty]
    private bool _isLoading;
    
    [ObservableProperty]
    private string _statusMessage = string.Empty;
    
    [ObservableProperty]
    private ObservableCollection<ISeries> _filamentTypePieChart = new();
    
    [ObservableProperty]
    private ObservableCollection<ISeries> _colorPieChart = new();
    
    [ObservableProperty]
    private ObservableCollection<PivotGridRow> _colorPivotData = new();
    
    [ObservableProperty]
    private double _totalFilamentKg;

    public AnalysisViewModel()
    {
        _apiService = new SpoolmanApiService();
        _colorService = new ColorClusteringService();
        
        LoadDataCommand = new AsyncRelayCommand(LoadDataAsync);
    }

    public ICommand LoadDataCommand { get; }

    private string NormalizeMaterialType(string? material)
    {
        if (string.IsNullOrWhiteSpace(material))
            return "Unknown";

        var normalized = material.Trim().ToUpperInvariant();

        // Normalize PLA variants
        if (normalized.Contains("PLA"))
            return "PLA";

        // Normalize ABS variants
        if (normalized.Contains("ABS"))
            return "ABS";

        // Normalize PETG variants
        if (normalized.Contains("PETG"))
            return "PETG";

        // Normalize TPU variants
        if (normalized.Contains("TPU") || normalized.Contains("FLEX"))
            return "TPU";

        // Normalize Nylon variants
        if (normalized.Contains("NYLON") || normalized.Contains("PA"))
            return "Nylon";

        // Normalize ASA variants
        if (normalized.Contains("ASA"))
            return "ASA";

        // Normalize PC variants
        if (normalized.Contains("POLYCARBONATE") || normalized.StartsWith("PC"))
            return "PC";

        // Return as-is if no normalization needed
        return material;
    }

    public async Task LoadDataAsync()
    {
        IsLoading = true;
        StatusMessage = "Connecting to Spoolman API...";        Console.WriteLine("LoadDataAsync started");
        try
        {
            // Check API health
            StatusMessage = "Checking API connection...";
            var isHealthy = await _apiService.CheckHealthAsync();
            if (!isHealthy)
            {
                StatusMessage = "Error: Cannot connect to Spoolman API at http://homeassistant.local:7912/api/v1/\nPlease verify the server is running and accessible.";
                return;
            }

            StatusMessage = "Loading spools from Spoolman API...";
            
            // Get all spools
            var spools = await _apiService.GetSpoolsAsync(allowArchived: false);
            if (spools == null || spools.Count == 0)
            {
                StatusMessage = "Connected successfully but no spools found in the database";
                return;
            }

            StatusMessage = $"Processing {spools.Count} spools...";

            // Calculate statistics
            CalculateFilamentTypeStatistics(spools);
            CalculateColorStatistics(spools);
            Console.WriteLine("About to call CalculateColorPivotData");
            CalculateColorPivotData(spools);
            Console.WriteLine($"After CalculateColorPivotData, ColorPivotData.Count = {ColorPivotData?.Count ?? -1}");

            StatusMessage = $"✓ Analysis complete - {spools.Count} spools, {TotalFilamentKg:F2} kg total";
        }
        catch (HttpRequestException ex)
        {
            StatusMessage = $"Network Error: Cannot reach Spoolman server\n{ex.Message}\n\nPlease check:\n- Server is running\n- Network connection\n- URL is correct";
        }
        catch (TaskCanceledException)
        {
            StatusMessage = "Error: Request timed out. Server took too long to respond.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.GetType().Name}: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void CalculateFilamentTypeStatistics(List<Spool> spools)
    {
        // Group by filament type/material and calculate total weight
        var materialGroups = spools
            .Where(s => s.Filament != null && s.RemainingWeight.HasValue)
            .GroupBy(s => NormalizeMaterialType(s.Filament!.Material))
            .Select(g => new
            {
                Material = g.Key,
                TotalKg = g.Sum(s => s.RemainingWeight!.Value) / 1000.0 // Convert g to kg
            })
            .OrderByDescending(x => x.TotalKg)
            .ToList();

        TotalFilamentKg = materialGroups.Sum(m => m.TotalKg);

        // Create pie chart series
        var pieSeries = new List<ISeries>();
        var colorIndex = 0;
        var colors = new[]
        {
            SKColors.DeepSkyBlue,
            SKColors.LimeGreen,
            SKColors.Orange,
            SKColors.MediumPurple,
            SKColors.Crimson,
            SKColors.Gold,
            SKColors.Teal,
            SKColors.HotPink
        };

        foreach (var group in materialGroups)
        {
            pieSeries.Add(new PieSeries<double>
            {
                Values = new[] { group.TotalKg },
                Name = $"{group.Material} ({group.TotalKg:F2} kg)",
                DataLabelsPaint = new SolidColorPaint(SKColors.White),
                DataLabelsSize = 12,
                DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                DataLabelsFormatter = point => $"{point.Coordinate.PrimaryValue:F1} kg",
                Fill = new SolidColorPaint(colors[colorIndex % colors.Length])
            });
            colorIndex++;
        }

        FilamentTypePieChart = new ObservableCollection<ISeries>(pieSeries);
    }

    private void CalculateColorPivotData(List<Spool> spools)
    {
        // Get spools with color information
        var coloredSpools = spools
            .Where(s => s.Filament != null && 
                       !string.IsNullOrEmpty(s.Filament.ColorHex) && 
                       s.RemainingWeight.HasValue)
            .ToList();

        if (coloredSpools.Count == 0)
        {
            ColorPivotData = new ObservableCollection<PivotGridRow>();
            return;
        }

        // Group by color and material, calculate weights
        var colorMaterialGroups = coloredSpools
            .GroupBy(s => new { 
                Color = s.Filament!.ColorHex!, 
                Material = NormalizeMaterialType(s.Filament.Material)
            })
            .Select(g => new {
                g.Key.Color,
                g.Key.Material,
                WeightKg = g.Sum(s => s.RemainingWeight!.Value) / 1000.0
            })
            .ToList();

        // Cluster colors and map every original color to the nearest cluster key
        var colorWeights = colorMaterialGroups
            .GroupBy(x => x.Color)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.WeightKg));

        var clusteredColors = _colorService.ClusterColors(colorWeights, threshold: 25.0);
        var clusterKeys = clusteredColors.Keys.ToList();

        var colorToCluster = new Dictionary<string, string>();
        foreach (var originalColor in colorWeights.Keys)
        {
            // Find nearest cluster representative by RGB distance
            var nearest = clusterKeys
                .Select(k => new { Key = k, Distance = CalculateColorDistance(k, originalColor) })
                .OrderBy(x => x.Distance)
                .FirstOrDefault();

            var mapped = (nearest != null && nearest.Distance <= 35.0) ? nearest.Key : originalColor;
            colorToCluster[originalColor] = mapped;

            if (!clusterKeys.Contains(mapped))
                clusterKeys.Add(mapped);
        }

        var clusteredData = colorMaterialGroups
            .Select(x => new
            {
                Cluster = colorToCluster[x.Color],
                x.Material,
                x.WeightKg
            })
            .GroupBy(x => new { x.Cluster, x.Material })
            .Select(g => new
            {
                g.Key.Cluster,
                g.Key.Material,
                WeightKg = g.Sum(x => x.WeightKg)
            })
            .ToList();

        // Create pivot grid data
        var materials = coloredSpools
            .Select(s => NormalizeMaterialType(s.Filament!.Material))
            .Distinct()
            .OrderBy(m => m)
            .ToList();

        var pivotRows = new List<PivotGridRow>();

        foreach (var clusterColor in clusteredData.Select(x => x.Cluster).Distinct().OrderBy(c => c))
        {
            var row = new PivotGridRow
            {
                ColorHex = clusterColor,
                ColorName = _colorService.GetColorName(clusterColor)
            };

            foreach (var material in materials)
            {
                var totalKg = clusteredData
                    .Where(x => x.Cluster == clusterColor && x.Material == material)
                    .Sum(x => x.WeightKg);
                
                if (totalKg > 0)
                {
                    switch (material)
                    {
                        case "PLA": row.PLA = totalKg; break;
                        case "ABS": row.ABS = totalKg; break;
                        case "PETG": row.PETG = totalKg; break;
                        case "TPU": row.TPU = totalKg; break;
                        case "Nylon": row.Nylon = totalKg; break;
                        case "ASA": row.ASA = totalKg; break;
                        case "PC": row.PC = totalKg; break;
                        default: row.Other += totalKg; break;
                    }
                }
            }

            row.TotalKg = row.PLA + row.ABS + row.PETG + row.TPU + row.Nylon + row.ASA + row.PC + row.Other;
            
            if (row.TotalKg > 0)
                pivotRows.Add(row);
        }

        ColorPivotData = new ObservableCollection<PivotGridRow>(
            pivotRows.OrderByDescending(r => r.TotalKg));
        
        Console.WriteLine($"ColorPivotData created with {ColorPivotData.Count} rows");
        foreach (var row in ColorPivotData.Take(3))
        {
            Console.WriteLine($"  Row: {row.ColorName} ({row.ColorHex}) - Total: {row.TotalKg:F2} kg, PLA: {row.PLA:F2}, ABS: {row.ABS:F2}");
        }
    }

    private void CalculateColorStatistics(List<Spool> spools)
    {
        // Get spools with color information
        var coloredSpools = spools
            .Where(s => s.Filament != null && 
                       !string.IsNullOrEmpty(s.Filament.ColorHex) && 
                       s.RemainingWeight.HasValue)
            .ToList();

        if (coloredSpools.Count == 0)
        {
            ColorPieChart = new ObservableCollection<ISeries>();
            return;
        }

        // Group by color and calculate total weight
        var colorWeights = coloredSpools
            .GroupBy(s => s.Filament!.ColorHex!)
            .ToDictionary(g => g.Key, g => g.Sum(s => s.RemainingWeight!.Value) / 1000.0);

        // Cluster similar colors
        var clusteredColors = _colorService.ClusterColors(colorWeights, threshold: 40.0);

        // Create pie chart series
        var pieSeries = new List<ISeries>();

        foreach (var colorGroup in clusteredColors.OrderByDescending(c => c.Value).Take(10))
        {
            var hexColor = colorGroup.Key;
            var totalKg = colorGroup.Value;
            
            try
            {
                // Parse hex color
                var r = Convert.ToByte(hexColor.Substring(0, 2), 16);
                var g = Convert.ToByte(hexColor.Substring(2, 2), 16);
                var b = Convert.ToByte(hexColor.Substring(4, 2), 16);

                pieSeries.Add(new PieSeries<double>
                {
                    Values = new[] { totalKg },
                    Name = $"{_colorService.GetColorName(hexColor)} ({totalKg:F1} kg)",
                    DataLabelsPaint = new SolidColorPaint(SKColors.White),
                    DataLabelsSize = 12,
                    DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                    DataLabelsFormatter = point => $"{totalKg:F1} kg",
                    Fill = new SolidColorPaint(new SKColor(r, g, b))
                });
            }
            catch
            {
                // Skip invalid colors
            }
        }

        ColorPieChart = new ObservableCollection<ISeries>(pieSeries);
    }

    // Simple RGB Euclidean distance to map colors into clusters for the pivot
    private double CalculateColorDistance(string hex1, string hex2)
    {
        try
        {
            var c1 = System.Drawing.ColorTranslator.FromHtml("#" + hex1);
            var c2 = System.Drawing.ColorTranslator.FromHtml("#" + hex2);

            var dr = c1.R - c2.R;
            var dg = c1.G - c2.G;
            var db = c1.B - c2.B;

            return Math.Sqrt(dr * dr + dg * dg + db * db);
        }
        catch
        {
            return double.MaxValue;
        }
    }
}

public class PivotGridRow
{
    public string ColorHex { get; set; } = string.Empty;
    public string ColorName { get; set; } = string.Empty;
    public double PLA { get; set; }
    public double ABS { get; set; }
    public double PETG { get; set; }
    public double TPU { get; set; }
    public double Nylon { get; set; }
    public double ASA { get; set; }
    public double PC { get; set; }
    public double Other { get; set; }
    public double TotalKg { get; set; }
}
