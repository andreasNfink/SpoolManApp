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

public partial class ManufacturersViewModel : ViewModelBase
{
    private readonly SpoolmanApiService _apiService = new();
    private Vendor[] _allVendors = Array.Empty<Vendor>();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Vendor> _vendors = new();

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private Vendor? _selectedVendor;

    [ObservableProperty]
    private VendorEditModel _editVendor = new();

    [ObservableProperty]
    private bool _isNew;

    [ObservableProperty]
    private bool _isDeleteConfirmVisible;

    public ManufacturersViewModel()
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

    partial void OnSelectedVendorChanged(Vendor? value)
    {
        IsDeleteConfirmVisible = false;

        if (value is null)
            return;

        IsNew = false;
        EditVendor = VendorEditModel.FromVendor(value);
        StatusMessage = $"Selected manufacturer #{value.Id}";
    }

    public async Task RefreshAsync()
    {
        IsLoading = true;
        StatusMessage = "Loading manufacturers...";

        try
        {
            var vendors = await _apiService.GetVendorsAsync();
            _allVendors = vendors.OrderBy(v => v.Name).ToArray();
            ApplyFilter();

            StatusMessage = $"Loaded {Vendors.Count} manufacturers";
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
        var selectedId = SelectedVendor?.Id;

        var query = (SearchText ?? string.Empty).Trim();
        var filtered = _allVendors.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = filtered.Where(v =>
                (!string.IsNullOrWhiteSpace(v.Name) && v.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(v.ExternalId) && v.ExternalId.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(v.Comment) && v.Comment.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }

        Vendors = new ObservableCollection<Vendor>(filtered.OrderBy(v => v.Name));

        if (selectedId.HasValue)
        {
            SelectedVendor = Vendors.FirstOrDefault(v => v.Id == selectedId.Value);
        }
    }

    private void AddNew()
    {
        IsDeleteConfirmVisible = false;
        SelectedVendor = null;
        IsNew = true;
        EditVendor = new VendorEditModel();
        StatusMessage = "Creating new manufacturer";
    }

    private async Task SaveAsync()
    {
        IsDeleteConfirmVisible = false;

        var name = (EditVendor.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            StatusMessage = "Name is required";
            return;
        }

        IsLoading = true;
        StatusMessage = IsNew ? "Creating manufacturer..." : "Saving changes...";

        try
        {
            var dto = new VendorUpsertDto
            {
                Name = name,
                Comment = string.IsNullOrWhiteSpace(EditVendor.Comment) ? null : EditVendor.Comment,
                ExternalId = string.IsNullOrWhiteSpace(EditVendor.ExternalId) ? null : EditVendor.ExternalId,
                EmptySpoolWeight = NumberParsing.ParseNullableDouble(EditVendor.EmptySpoolWeight)
            };

            Vendor? result;
            if (IsNew || EditVendor.Id is null)
            {
                result = await _apiService.CreateVendorAsync(dto);
                StatusMessage = result != null ? $"Created manufacturer #{result.Id}" : "Created manufacturer";
            }
            else
            {
                result = await _apiService.UpdateVendorAsync(EditVendor.Id.Value, dto);
                StatusMessage = result != null ? $"Updated manufacturer #{result.Id}" : "Updated manufacturer";
            }

            await RefreshAsync();

            if (result != null)
            {
                SelectedVendor = Vendors.FirstOrDefault(v => v.Id == result.Id);
            }
            else
            {
                SelectedVendor = null;
            }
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
        if (SelectedVendor is null)
        {
            StatusMessage = "Select a manufacturer to delete";
            return;
        }

        IsDeleteConfirmVisible = true;
        StatusMessage = $"Confirm delete manufacturer #{SelectedVendor.Id}?";
    }

    private void CancelDelete()
    {
        IsDeleteConfirmVisible = false;
        StatusMessage = string.Empty;
    }

    private async Task ConfirmDeleteAsync()
    {
        if (SelectedVendor is null)
            return;

        IsLoading = true;
        IsDeleteConfirmVisible = false;
        StatusMessage = $"Deleting manufacturer #{SelectedVendor.Id}...";

        try
        {
            await _apiService.DeleteVendorAsync(SelectedVendor.Id);
            SelectedVendor = null;
            EditVendor = new VendorEditModel();
            IsNew = false;

            await RefreshAsync();
            StatusMessage = "Deleted manufacturer";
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

        if (SelectedVendor is null)
        {
            IsNew = false;
            EditVendor = new VendorEditModel();
            StatusMessage = "";
            return;
        }

        IsNew = false;
        EditVendor = VendorEditModel.FromVendor(SelectedVendor);
        StatusMessage = "Reverted changes";
    }
}

public partial class VendorEditModel : ObservableObject
{
    [ObservableProperty]
    private int? _id;

    [ObservableProperty]
    private string? _name;

    [ObservableProperty]
    private string? _comment;

    [ObservableProperty]
    private string? _emptySpoolWeight;

    [ObservableProperty]
    private string? _externalId;

    public static VendorEditModel FromVendor(Vendor vendor)
    {
        return new VendorEditModel
        {
            Id = vendor.Id,
            Name = vendor.Name,
            Comment = vendor.Comment,
            ExternalId = vendor.ExternalId,
            EmptySpoolWeight = NumberParsing.FormatNullableDouble(vendor.EmptySpoolWeight)
        };
    }
}
