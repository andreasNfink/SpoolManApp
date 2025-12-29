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

public partial class SpoolsViewModel : ViewModelBase
{
    private readonly SpoolmanApiService _apiService = new();
    private Spool[] _allSpools = Array.Empty<Spool>();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Spool> _spools = new();

    [ObservableProperty]
    private ObservableCollection<Filament> _filaments = new();

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private Spool? _selectedSpool;

    [ObservableProperty]
    private SpoolEditModel _editSpool = new();

    [ObservableProperty]
    private bool _isNew;

    [ObservableProperty]
    private bool _isDeleteConfirmVisible;

    [ObservableProperty]
    private bool _showArchived;

    public SpoolsViewModel()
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

    partial void OnShowArchivedChanged(bool value)
    {
        // Keep UX snappy: refresh list when toggling archived
        _ = RefreshAsync();
    }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand AddNewCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IRelayCommand DeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IRelayCommand CancelEditCommand { get; }

    partial void OnSelectedSpoolChanged(Spool? value)
    {
        IsDeleteConfirmVisible = false;

        if (value is null)
            return;

        IsNew = false;
        EditSpool = SpoolEditModel.FromSpool(value, Filaments);
        StatusMessage = $"Selected spool #{value.Id}";
    }

    public async Task RefreshAsync()
    {
        var selectedId = SelectedSpool?.Id;

        IsLoading = true;
        StatusMessage = "Loading spools...";

        try
        {
            var filaments = await _apiService.GetFilamentsAsync();
            Filaments = new ObservableCollection<Filament>(filaments.OrderBy(f => f.Name));

            var spools = await _apiService.GetSpoolsAsync(allowArchived: ShowArchived);
            _allSpools = spools.OrderByDescending(s => s.Id).ToArray();
            ApplyFilter();

            StatusMessage = $"Loaded {Spools.Count} spools";

            if (selectedId.HasValue)
                SelectedSpool = Spools.FirstOrDefault(s => s.Id == selectedId.Value);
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
        var selectedId = SelectedSpool?.Id;

        var query = (SearchText ?? string.Empty).Trim();
        var filtered = _allSpools.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = filtered.Where(s =>
                s.Id.ToString().Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (s.Filament != null && !string.IsNullOrWhiteSpace(s.Filament.Name) && s.Filament.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (s.Filament != null && !string.IsNullOrWhiteSpace(s.Filament.Material) && s.Filament.Material.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(s.Location) && s.Location.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(s.LotNr) && s.LotNr.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(s.Comment) && s.Comment.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }

        Spools = new ObservableCollection<Spool>(filtered.OrderByDescending(s => s.Id));

        if (selectedId.HasValue)
        {
            SelectedSpool = Spools.FirstOrDefault(s => s.Id == selectedId.Value);
        }
    }

    private void AddNew()
    {
        IsDeleteConfirmVisible = false;
        SelectedSpool = null;
        IsNew = true;
        EditSpool = new SpoolEditModel { SelectedFilament = Filaments.FirstOrDefault() };
        StatusMessage = "Creating new spool";
    }

    private async Task SaveAsync()
    {
        IsDeleteConfirmVisible = false;

        IsLoading = true;
        StatusMessage = IsNew ? "Creating spool..." : "Saving changes...";

        try
        {
            var dto = new SpoolUpsertDto
            {
                FilamentId = EditSpool.SelectedFilament?.Id,
                Price = NumberParsing.ParseNullableDouble(EditSpool.Price),
                RemainingWeight = NumberParsing.ParseNullableDouble(EditSpool.RemainingWeight),
                InitialWeight = NumberParsing.ParseNullableDouble(EditSpool.InitialWeight),
                SpoolWeight = NumberParsing.ParseNullableDouble(EditSpool.SpoolWeight),
                RemainingLength = NumberParsing.ParseNullableDouble(EditSpool.RemainingLength),
                UsedLength = NumberParsing.ParseNullableDouble(EditSpool.UsedLength),
                Location = string.IsNullOrWhiteSpace(EditSpool.Location) ? null : EditSpool.Location.Trim(),
                LotNr = string.IsNullOrWhiteSpace(EditSpool.LotNr) ? null : EditSpool.LotNr.Trim(),
                Comment = string.IsNullOrWhiteSpace(EditSpool.Comment) ? null : EditSpool.Comment,
                Archived = EditSpool.Archived
            };

            if (IsNew || EditSpool.Id is null)
            {
                var created = await _apiService.CreateSpoolAsync(dto);
                StatusMessage = created != null ? $"Created spool #{created.Id}" : "Created spool";
            }
            else
            {
                var updated = await _apiService.UpdateSpoolAsync(EditSpool.Id.Value, dto);
                StatusMessage = updated != null ? $"Updated spool #{updated.Id}" : "Updated spool";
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
        if (SelectedSpool is null)
        {
            StatusMessage = "Select a spool to delete";
            return;
        }

        IsDeleteConfirmVisible = true;
        StatusMessage = $"Confirm delete spool #{SelectedSpool.Id}?";
    }

    private void CancelDelete()
    {
        IsDeleteConfirmVisible = false;
        StatusMessage = string.Empty;
    }

    private async Task ConfirmDeleteAsync()
    {
        if (SelectedSpool is null)
            return;

        IsLoading = true;
        IsDeleteConfirmVisible = false;
        StatusMessage = $"Deleting spool #{SelectedSpool.Id}...";

        try
        {
            await _apiService.DeleteSpoolAsync(SelectedSpool.Id);
            SelectedSpool = null;
            EditSpool = new SpoolEditModel();
            IsNew = false;

            await RefreshAsync();
            StatusMessage = "Deleted spool";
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

        if (SelectedSpool is null)
        {
            IsNew = false;
            EditSpool = new SpoolEditModel();
            StatusMessage = "";
            return;
        }

        IsNew = false;
        EditSpool = SpoolEditModel.FromSpool(SelectedSpool, Filaments);
        StatusMessage = "Reverted changes";
    }
}

public partial class SpoolEditModel : ObservableObject
{
    [ObservableProperty]
    private int? _id;

    [ObservableProperty]
    private Filament? _selectedFilament;

    [ObservableProperty]
    private string? _price;

    [ObservableProperty]
    private string? _remainingWeight;

    [ObservableProperty]
    private string? _initialWeight;

    [ObservableProperty]
    private string? _spoolWeight;

    [ObservableProperty]
    private string? _remainingLength;

    [ObservableProperty]
    private string? _usedLength;

    [ObservableProperty]
    private string? _location;

    [ObservableProperty]
    private string? _lotNr;

    [ObservableProperty]
    private string? _comment;

    [ObservableProperty]
    private bool _archived;

    public static SpoolEditModel FromSpool(Spool spool, ObservableCollection<Filament> filaments)
    {
        var selectedFilament = spool.Filament != null
            ? filaments.FirstOrDefault(f => f.Id == spool.Filament.Id) ?? spool.Filament
            : null;

        return new SpoolEditModel
        {
            Id = spool.Id,
            SelectedFilament = selectedFilament,
            Price = NumberParsing.FormatNullableDouble(spool.Price),
            RemainingWeight = NumberParsing.FormatNullableDouble(spool.RemainingWeight),
            InitialWeight = NumberParsing.FormatNullableDouble(spool.InitialWeight),
            SpoolWeight = NumberParsing.FormatNullableDouble(spool.SpoolWeight),
            RemainingLength = NumberParsing.FormatNullableDouble(spool.RemainingLength),
            UsedLength = NumberParsing.FormatNullableDouble(spool.UsedLength),
            Location = spool.Location,
            LotNr = spool.LotNr,
            Comment = spool.Comment,
            Archived = spool.Archived
        };
    }
}
