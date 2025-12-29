using Avalonia.Controls;
using SpoolManApp.ViewModels;

namespace SpoolManApp.Views;

public partial class SpoolsView : UserControl
{
    public SpoolsView()
    {
        InitializeComponent();

        this.Loaded += (sender, args) =>
        {
            if (DataContext is SpoolsViewModel vm)
            {
                _ = vm.RefreshAsync();
            }
        };
    }
}
