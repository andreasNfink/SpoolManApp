using Avalonia.Controls;
using SpoolManApp.ViewModels;
using System.ComponentModel;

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
                
                // Subscribe to popup state changes to set focus
                vm.PropertyChanged += OnViewModelPropertyChanged;
            }
        };
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SpoolsViewModel.IsMeasurePopupOpen) && 
            DataContext is SpoolsViewModel vm && 
            vm.IsMeasurePopupOpen)
        {
            // Set focus to measured weight textbox when popup opens
            var measuredWeightTextBox = this.FindControl<TextBox>("MeasuredWeightTextBox");
            measuredWeightTextBox?.Focus();
        }
    }
}
