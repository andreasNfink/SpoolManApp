using Avalonia.Controls;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.Kernel;
using LiveChartsCore.Kernel.Events;
using LiveChartsCore.SkiaSharpView.Drawing;
using SpoolManApp.ViewModels;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SpoolManApp.Views;

public partial class OverviewView : UserControl
{
    public OverviewView()
    {
        InitializeComponent();

        this.Loaded += (sender, args) =>
        {
            if (DataContext is OverviewViewModel vm)
            {
                _ = vm.LoadDataAsync();
            }
        };
    }

    private async void PieChart_DataPointerDown(IChartView chart, IEnumerable<ChartPoint> points)
    {
        var point = points.FirstOrDefault();
        if (point?.Context?.Series is not null && DataContext is OverviewViewModel vm)
        {
            var seriesName = point.Context.Series.Name ?? "";
            if (!string.IsNullOrEmpty(seriesName))
            {
                await vm.ShowSpoolsByColorAsync(seriesName);
            }
        }
    }

    private void MaterialTypePieChart_DataPointerDown(IChartView chart, IEnumerable<ChartPoint> points)
    {
        var point = points.FirstOrDefault();
        if (point?.Context?.Series is not null && DataContext is OverviewViewModel vm)
        {
            var seriesName = point.Context.Series.Name ?? "";
            if (!string.IsNullOrEmpty(seriesName))
            {
                vm.OnMaterialTypeChartClicked(seriesName);
            }
        }
    }
}
