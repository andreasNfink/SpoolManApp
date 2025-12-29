using Avalonia.Controls;
using SpoolManApp.ViewModels;

namespace SpoolManApp.Views;

public partial class AnalysisView : UserControl
{
    public AnalysisView()
    {
        InitializeComponent();
        
        // Auto-load data when view is loaded
        this.Loaded += (sender, args) =>
        {
            if (DataContext is AnalysisViewModel vm)
            {
                _ = vm.LoadDataAsync();
            }
        };
    }
}
