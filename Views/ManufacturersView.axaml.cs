using Avalonia.Controls;
using SpoolManApp.ViewModels;

namespace SpoolManApp.Views;

public partial class ManufacturersView : UserControl
{
    public ManufacturersView()
    {
        InitializeComponent();

        this.Loaded += (sender, args) =>
        {
            if (DataContext is ManufacturersViewModel vm)
            {
                _ = vm.RefreshAsync();
            }
        };
    }
}
