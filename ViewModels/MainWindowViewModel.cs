using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SpoolManApp.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly OverviewViewModel _overviewViewModel = new();
    private readonly SpoolsViewModel _spoolsViewModel = new();
    private readonly FilamentsViewModel _filamentsViewModel = new();
    private readonly ManufacturersViewModel _manufacturersViewModel = new();

    [ObservableProperty]
    private ViewModelBase _currentViewModel;

    [ObservableProperty]
    private string _windowTitle = "SpoolManApp - Overview";

    public MainWindowViewModel()
    {
        _currentViewModel = _overviewViewModel;
    }

    [RelayCommand]
    private void NavigateOverview()
    {
        CurrentViewModel = _overviewViewModel;
        WindowTitle = "SpoolManApp - Overview";
    }

    [RelayCommand]
    private void NavigateSpools()
    {
        CurrentViewModel = _spoolsViewModel;
        WindowTitle = "SpoolManApp - Spools";
    }

    [RelayCommand]
    private void NavigateFilaments()
    {
        CurrentViewModel = _filamentsViewModel;
        WindowTitle = "SpoolManApp - Filaments";
    }

    [RelayCommand]
    private void NavigateManufacturers()
    {
        CurrentViewModel = _manufacturersViewModel;
        WindowTitle = "SpoolManApp - Manufacturers";
    }
}
