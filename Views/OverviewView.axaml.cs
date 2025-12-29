using Avalonia.Controls;
using SpoolManApp.ViewModels;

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
}
