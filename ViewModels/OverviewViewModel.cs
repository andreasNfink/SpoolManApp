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

public partial class OverviewViewModel : ViewModelBase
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

    [ObservableProperty]
    private double _filteredFilamentKg;

    [ObservableProperty]
    private bool _isColorSpoolsDialogVisible;

    [ObservableProperty]
    private ObservableCollection<string> _materialTypes = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilteredMaterialName))]
    private string _selectedMaterialType = "All Materials";

    public string FilteredMaterialName => SelectedMaterialType == "All Materials" ? "" : SelectedMaterialType;

    [ObservableProperty]
    private string _selectedColorName = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Spool> _colorSpools = new();

    private List<Spool> _allSpools = new();

    public OverviewViewModel()
    {
        _apiService = new SpoolmanApiService();
        _colorService = new ColorClusteringService();

        LoadDataCommand = new AsyncRelayCommand(LoadDataAsync);
        CloseColorSpoolsDialogCommand = new RelayCommand(CloseColorSpoolsDialog);
    }

    partial void OnSelectedMaterialTypeChanged(string value)
    {
        if (_allSpools.Count > 0)
        {
            RefreshFilteredData();
        }
    }

    public ICommand LoadDataCommand { get; }
    public ICommand CloseColorSpoolsDialogCommand { get; }

    private string NormalizeMaterialType(string? material)
    {
        if (string.IsNullOrWhiteSpace(material))
            return "Unknown";

        var normalized = material.Trim().ToUpperInvariant();

        if (normalized.Contains("PLA"))
            return "PLA";

        if (normalized.Contains("ABS"))
            return "ABS";

        if (normalized.Contains("PETG"))
            return "PETG";

        if (normalized.Contains("TPU") || normalized.Contains("FLEX"))
            return "TPU";

        if (normalized.Contains("NYLON") || normalized.Contains("PA"))
            return "Nylon";

        if (normalized.Contains("ASA"))
            return "ASA";

        if (normalized.Contains("POLYCARBONATE") || normalized.StartsWith("PC"))
            return "PC";

        return material;
    }

    public async Task LoadDataAsync()
    {
        IsLoading = true;
        StatusMessage = "Connecting to Spoolman API...";

        try
        {
            StatusMessage = "Checking API connection...";
            var isHealthy = await _apiService.CheckHealthAsync();
            if (!isHealthy)
            {
                StatusMessage = "Error: Cannot connect to Spoolman API at http://homeassistant.local:7912/api/v1/\nPlease verify the server is running and accessible.";
                return;
            }

            StatusMessage = "Loading spools from Spoolman API...";

            var spools = await _apiService.GetSpoolsAsync(allowArchived: false);
            if (spools.Count == 0)
            {
                StatusMessage = "Connected successfully but no spools found in the database";
                return;
            }

            StatusMessage = $"Processing {spools.Count} spools...";

            _allSpools = spools;

            // Populate material types dropdown
            var materials = spools
                .Where(s => s.Filament != null)
                .Select(s => NormalizeMaterialType(s.Filament!.Material))
                .Distinct()
                .OrderBy(m => m)
                .ToList();
            materials.Insert(0, "All Materials");
            MaterialTypes = new ObservableCollection<string>(materials);
            SelectedMaterialType = "All Materials";

            CalculateFilamentTypeStatistics(spools);
            RefreshFilteredData();

            StatusMessage = $"✓ Overview complete - {spools.Count} spools, {TotalFilamentKg:F2} kg total";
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

    private void RefreshFilteredData()
    {
        var filteredSpools = SelectedMaterialType == "All Materials"
            ? _allSpools
            : _allSpools.Where(s => s.Filament != null && NormalizeMaterialType(s.Filament.Material) == SelectedMaterialType).ToList();

        // Calculate filtered total
        FilteredFilamentKg = filteredSpools
            .Where(s => s.RemainingWeight.HasValue)
            .Sum(s => s.RemainingWeight!.Value) / 1000.0;

        CalculateColorStatistics(filteredSpools);
        CalculateColorPivotData(filteredSpools);
    }

    private void CalculateFilamentTypeStatistics(List<Spool> spools)
    {
        var materialGroups = spools
            .Where(s => s.Filament != null && s.RemainingWeight.HasValue)
            .GroupBy(s => NormalizeMaterialType(s.Filament!.Material))
            .Select(g => new
            {
                Material = g.Key,
                TotalKg = g.Sum(s => s.RemainingWeight!.Value) / 1000.0
            })
            .OrderByDescending(x => x.TotalKg)
            .ToList();

        TotalFilamentKg = materialGroups.Sum(m => m.TotalKg);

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

        var colorMaterialGroups = coloredSpools
            .GroupBy(s => new
            {
                ClusterName = _colorService.GetColorName(s.Filament!.ColorHex!),
                ClusterHex = _colorService.GetClusterHex(_colorService.GetColorName(s.Filament!.ColorHex!)),
                Material = NormalizeMaterialType(s.Filament.Material)
            })
            .Select(g => new
            {
                g.Key.ClusterName,
                g.Key.ClusterHex,
                g.Key.Material,
                WeightKg = g.Sum(s => s.RemainingWeight!.Value) / 1000.0
            })
            .ToList();

        var pivotRows = new List<PivotGridRow>();

        foreach (var clusterGroup in colorMaterialGroups.GroupBy(x => new { x.ClusterName, x.ClusterHex }))
        {
            var row = new PivotGridRow
            {
                ColorHex = clusterGroup.Key.ClusterHex,
                ColorName = clusterGroup.Key.ClusterName
            };

            foreach (var materialGroup in clusterGroup)
            {
                switch (materialGroup.Material)
                {
                    case "PLA": row.PLA += materialGroup.WeightKg; break;
                    case "ABS": row.ABS += materialGroup.WeightKg; break;
                    case "PETG": row.PETG += materialGroup.WeightKg; break;
                    case "TPU": row.TPU += materialGroup.WeightKg; break;
                    case "Nylon": row.Nylon += materialGroup.WeightKg; break;
                    case "ASA": row.ASA += materialGroup.WeightKg; break;
                    case "PC": row.PC += materialGroup.WeightKg; break;
                    default: row.Other += materialGroup.WeightKg; break;
                }
            }

            row.TotalKg = row.PLA + row.ABS + row.PETG + row.TPU + row.Nylon + row.ASA + row.PC + row.Other;

            if (row.TotalKg > 0)
                pivotRows.Add(row);
        }

        ColorPivotData = new ObservableCollection<PivotGridRow>(
            pivotRows.OrderBy(r => r.ColorName));
    }

    private void CalculateColorStatistics(List<Spool> spools)
    {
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

        var colorWeights = coloredSpools
            .GroupBy(s => s.Filament!.ColorHex!)
            .ToDictionary(g => g.Key, g => g.Sum(s => s.RemainingWeight!.Value) / 1000.0);

        var clusteredColors = _colorService.ClusterColorsByName(colorWeights);

        var pieSeries = new List<ISeries>();

        foreach (var colorGroup in clusteredColors.OrderByDescending(c => c.Value))
        {
            var clusterName = colorGroup.Key;
            var totalKg = colorGroup.Value;
            var hexColor = _colorService.GetClusterHex(clusterName);

            try
            {
                var r = Convert.ToByte(hexColor.Substring(0, 2), 16);
                var g = Convert.ToByte(hexColor.Substring(2, 2), 16);
                var b = Convert.ToByte(hexColor.Substring(4, 2), 16);

                pieSeries.Add(new PieSeries<double>
                {
                    Values = new[] { totalKg },
                    Name = $"{clusterName} ({totalKg:F1} kg)",
                    DataLabelsPaint = new SolidColorPaint(SKColors.White),
                    DataLabelsSize = 12,
                    DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                    DataLabelsFormatter = _ => $"{totalKg:F1} kg",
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

    public async Task ShowSpoolsByColorAsync(string seriesName)
    {
        // Extract color name from series name (format: "Color Name (X.XX kg)")
        var colorName = seriesName;
        var parenIndex = seriesName.IndexOf('(');
        if (parenIndex > 0)
        {
            colorName = seriesName.Substring(0, parenIndex).Trim();
        }

        SelectedColorName = colorName;

        // Filter by both color cluster and selected material type
        var filteredSpools = _allSpools
            .Where(s => s.Filament != null &&
                       !string.IsNullOrEmpty(s.Filament.ColorHex) &&
                       s.RemainingWeight.HasValue &&
                       _colorService.GetColorName(s.Filament.ColorHex!) == colorName)
            .ToList();

        // Apply material filter if not "All Materials"
        if (SelectedMaterialType != "All Materials")
        {
            filteredSpools = filteredSpools
                .Where(s => NormalizeMaterialType(s.Filament!.Material) == SelectedMaterialType)
                .ToList();
        }

        ColorSpools = new ObservableCollection<Spool>(filteredSpools.OrderByDescending(s => s.RemainingWeight ?? 0));
        IsColorSpoolsDialogVisible = true;

        await Task.CompletedTask;
    }

    private void CloseColorSpoolsDialog()
    {
        IsColorSpoolsDialogVisible = false;
    }

    public void OnMaterialTypeChartClicked(string seriesName)
    {
        // Extract material name from series name (format: "Material (X.XX kg)")
        var materialName = seriesName;
        var parenIndex = seriesName.IndexOf('(');
        if (parenIndex > 0)
        {
            materialName = seriesName.Substring(0, parenIndex).Trim();
        }

        // Set the filter dropdown to this material
        SelectedMaterialType = materialName;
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
