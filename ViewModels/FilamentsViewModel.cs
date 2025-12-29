using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SpoolManApp.Models;
using SpoolManApp.Services;

namespace SpoolManApp.ViewModels;

public partial class FilamentsViewModel : ViewModelBase
{
    private readonly SpoolmanApiService _apiService = new();
    private Filament[] _allFilaments = Array.Empty<Filament>();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Filament> _filaments = new();

    [ObservableProperty]
    private ObservableCollection<Vendor> _vendors = new();

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private Filament? _selectedFilament;

    [ObservableProperty]
    private FilamentEditModel _editFilament = new();

    [ObservableProperty]
    private bool _isNew;

    [ObservableProperty]
    private bool _isDeleteConfirmVisible;

    public FilamentsViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync);

        AddNewCommand = new RelayCommand(AddNew);
        DeleteCommand = new RelayCommand(RequestDelete);
        CancelDeleteCommand = new RelayCommand(CancelDelete);
        CancelEditCommand = new RelayCommand(CancelEdit);
    }

    partial void OnSearchTextChanged(string? value)
    {
        ApplyFilter();
    }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand AddNewCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IRelayCommand DeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IRelayCommand CancelEditCommand { get; }

    partial void OnSelectedFilamentChanged(Filament? value)
    {
        IsDeleteConfirmVisible = false;

        if (value is null)
            return;

        IsNew = false;
        EditFilament = FilamentEditModel.FromFilament(value, Vendors);
        StatusMessage = $"Selected filament #{value.Id}";
    }

    public async Task RefreshAsync()
    {
        var selectedId = SelectedFilament?.Id;

        IsLoading = true;
        StatusMessage = "Loading filaments...";

        try
        {
            var vendors = await _apiService.GetVendorsAsync();
            Vendors = new ObservableCollection<Vendor>(vendors.OrderBy(v => v.Name));

            var filaments = await _apiService.GetFilamentsAsync();
            _allFilaments = filaments.OrderBy(f => f.Name).ToArray();
            ApplyFilter();

            StatusMessage = $"Loaded {Filaments.Count} filaments";

            if (selectedId.HasValue)
                SelectedFilament = Filaments.FirstOrDefault(f => f.Id == selectedId.Value);
        }
        catch (HttpRequestException ex)
        {
            StatusMessage = $"Network Error: {ex.Message}";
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

    private void ApplyFilter()
    {
        var selectedId = SelectedFilament?.Id;

        var query = (SearchText ?? string.Empty).Trim();
        var filtered = _allFilaments.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = filtered.Where(f =>
                (!string.IsNullOrWhiteSpace(f.Name) && f.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(f.Material) && f.Material.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (f.Vendor != null && !string.IsNullOrWhiteSpace(f.Vendor.Name) && f.Vendor.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(f.ColorHex) && f.ColorHex.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }

        Filaments = new ObservableCollection<Filament>(filtered.OrderBy(f => f.Name));

        if (selectedId.HasValue)
        {
            SelectedFilament = Filaments.FirstOrDefault(f => f.Id == selectedId.Value);
        }
    }

    private void AddNew()
    {
        IsDeleteConfirmVisible = false;
        SelectedFilament = null;
        IsNew = true;
        EditFilament = new FilamentEditModel { SelectedVendor = Vendors.FirstOrDefault() };
        StatusMessage = "Creating new filament";
    }

    private async Task SaveAsync()
    {
        IsDeleteConfirmVisible = false;

        IsLoading = true;
        StatusMessage = IsNew ? "Creating filament..." : "Saving changes...";

        try
        {
            var dto = new FilamentUpsertDto
            {
                Name = string.IsNullOrWhiteSpace(EditFilament.Name) ? null : EditFilament.Name.Trim(),
                VendorId = EditFilament.SelectedVendor?.Id,
                Material = string.IsNullOrWhiteSpace(EditFilament.Material) ? null : EditFilament.Material.Trim(),
                Price = NumberParsing.ParseNullableDouble(EditFilament.Price),
                Density = NumberParsing.ParseNullableDouble(EditFilament.Density),
                Diameter = NumberParsing.ParseNullableDouble(EditFilament.Diameter),
                Weight = NumberParsing.ParseNullableDouble(EditFilament.Weight),
                SpoolWeight = NumberParsing.ParseNullableDouble(EditFilament.SpoolWeight),
                ArticleNumber = string.IsNullOrWhiteSpace(EditFilament.ArticleNumber) ? null : EditFilament.ArticleNumber.Trim(),
                Comment = string.IsNullOrWhiteSpace(EditFilament.Comment) ? null : EditFilament.Comment,
                SettingsExtruderTemp = NumberParsing.ParseNullableInt(EditFilament.SettingsExtruderTemp),
                SettingsBedTemp = NumberParsing.ParseNullableInt(EditFilament.SettingsBedTemp),
                ColorHex = string.IsNullOrWhiteSpace(EditFilament.ColorHex) ? null : EditFilament.ColorHex.Trim().TrimStart('#'),
                MultiColorHexes = string.IsNullOrWhiteSpace(EditFilament.MultiColorHexes) ? null : EditFilament.MultiColorHexes,
                MultiColorDirection = string.IsNullOrWhiteSpace(EditFilament.MultiColorDirection) ? null : EditFilament.MultiColorDirection,
                ExternalId = string.IsNullOrWhiteSpace(EditFilament.ExternalId) ? null : EditFilament.ExternalId
            };

            if (IsNew || EditFilament.Id is null)
            {
                var created = await _apiService.CreateFilamentAsync(dto);
                StatusMessage = created != null ? $"Created filament #{created.Id}" : "Created filament";
            }
            else
            {
                var updated = await _apiService.UpdateFilamentAsync(EditFilament.Id.Value, dto);
                StatusMessage = updated != null ? $"Updated filament #{updated.Id}" : "Updated filament";
            }

            await RefreshAsync();
        }
        catch (HttpRequestException ex)
        {
            StatusMessage = $"Network Error: {ex.Message}";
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

    private void RequestDelete()
    {
        if (SelectedFilament is null)
        {
            StatusMessage = "Select a filament to delete";
            return;
        }

        IsDeleteConfirmVisible = true;
        StatusMessage = $"Confirm delete filament #{SelectedFilament.Id}?";
    }

    private void CancelDelete()
    {
        IsDeleteConfirmVisible = false;
        StatusMessage = string.Empty;
    }

    private async Task ConfirmDeleteAsync()
    {
        if (SelectedFilament is null)
            return;

        IsLoading = true;
        IsDeleteConfirmVisible = false;
        StatusMessage = $"Deleting filament #{SelectedFilament.Id}...";

        try
        {
            await _apiService.DeleteFilamentAsync(SelectedFilament.Id);
            SelectedFilament = null;
            EditFilament = new FilamentEditModel();
            IsNew = false;

            await RefreshAsync();
            StatusMessage = "Deleted filament";
        }
        catch (HttpRequestException ex)
        {
            StatusMessage = $"Network Error: {ex.Message}";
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

    private void CancelEdit()
    {
        IsDeleteConfirmVisible = false;

        if (SelectedFilament is null)
        {
            IsNew = false;
            EditFilament = new FilamentEditModel();
            StatusMessage = "";
            return;
        }

        IsNew = false;
        EditFilament = FilamentEditModel.FromFilament(SelectedFilament, Vendors);
        StatusMessage = "Reverted changes";
    }
}

public partial class FilamentEditModel : ObservableObject
{
    [ObservableProperty]
    private int? _id;

    [ObservableProperty]
    private string? _name;

    [ObservableProperty]
    private Vendor? _selectedVendor;

    [ObservableProperty]
    private string? _material;

    [ObservableProperty]
    private string? _colorHex;

    [ObservableProperty]
    private string? _price;

    [ObservableProperty]
    private string? _density;

    [ObservableProperty]
    private string? _diameter;

    [ObservableProperty]
    private string? _weight;

    [ObservableProperty]
    private string? _spoolWeight;

    [ObservableProperty]
    private string? _articleNumber;

    [ObservableProperty]
    private string? _settingsExtruderTemp;

    [ObservableProperty]
    private string? _settingsBedTemp;

    [ObservableProperty]
    private string? _multiColorHexes;

    [ObservableProperty]
    private string? _multiColorDirection;

    [ObservableProperty]
    private string? _externalId;

    [ObservableProperty]
    private string? _comment;

    public static FilamentEditModel FromFilament(Filament filament, ObservableCollection<Vendor> vendors)
    {
        var selectedVendor = filament.Vendor != null
            ? vendors.FirstOrDefault(v => v.Id == filament.Vendor.Id) ?? filament.Vendor
            : null;

        return new FilamentEditModel
        {
            Id = filament.Id,
            Name = filament.Name,
            SelectedVendor = selectedVendor,
            Material = filament.Material,
            ColorHex = filament.ColorHex,
            Price = NumberParsing.FormatNullableDouble(filament.Price),
            Density = NumberParsing.FormatNullableDouble(filament.Density == 0 ? null : filament.Density),
            Diameter = NumberParsing.FormatNullableDouble(filament.Diameter == 0 ? null : filament.Diameter),
            Weight = NumberParsing.FormatNullableDouble(filament.Weight),
            SpoolWeight = NumberParsing.FormatNullableDouble(filament.SpoolWeight),
            ArticleNumber = filament.ArticleNumber,
            SettingsExtruderTemp = NumberParsing.FormatNullableInt(filament.SettingsExtruderTemp),
            SettingsBedTemp = NumberParsing.FormatNullableInt(filament.SettingsBedTemp),
            MultiColorHexes = filament.MultiColorHexes,
            MultiColorDirection = filament.MultiColorDirection,
            ExternalId = filament.ExternalId,
            Comment = filament.Comment
        };
    }
}
