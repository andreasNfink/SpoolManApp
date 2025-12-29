using Avalonia.Controls;
using SpoolManApp.ViewModels;

namespace SpoolManApp.Views;

public partial class FilamentsView : UserControl
{
    public FilamentsView()
    {
        InitializeComponent();

        this.Loaded += (sender, args) =>
        {
            if (DataContext is FilamentsViewModel vm)
            {
                _ = vm.RefreshAsync();
            }
        };
    }
}
