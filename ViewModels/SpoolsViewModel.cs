using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SpoolManApp.Models;
using SpoolManApp.Services;

namespace SpoolManApp.ViewModels;

public partial class SpoolsViewModel : ViewModelBase
{
    private readonly SpoolmanApiService _apiService = new();
    private readonly DymoScaleService _scaleService = new();
    private List<Spool> _allSpools = new();
    private CancellationTokenSource? _scalePollingCts;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Spool> _spools = new();

    [ObservableProperty]
    private ObservableCollection<Filament> _filaments = new();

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

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string? _selectedMaterialClass;

    [ObservableProperty]
    private ObservableCollection<string> _materialClasses = new();

    [ObservableProperty]
    private bool _isMeasurePopupOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CalculatedRemainingWeight), nameof(IsRemainingWeightNegative), nameof(MeasureFillPercentage))]
    private string _measureEmptyWeight = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CalculatedRemainingWeight), nameof(IsRemainingWeightNegative), nameof(MeasureFillPercentage))]
    private string _measuredWeight = string.Empty;

    [ObservableProperty]
    private bool _isScaleConnected;

    [ObservableProperty]
    private string _scaleStatusMessage = string.Empty;

    public double? CalculatedRemainingWeight
    {
        get
        {
            var measured = NumberParsing.ParseNullableDouble(MeasuredWeight);
            var empty = NumberParsing.ParseNullableDouble(MeasureEmptyWeight);
            
            if (measured.HasValue && empty.HasValue)
                return measured.Value - empty.Value;
            
            return null;
        }
    }

    public bool IsRemainingWeightNegative => CalculatedRemainingWeight.HasValue && CalculatedRemainingWeight.Value < 0;

    public double MeasureFillPercentage
    {
        get
        {
            var remaining = CalculatedRemainingWeight;
            var initial = NumberParsing.ParseNullableDouble(EditSpool.InitialWeight);

            if (remaining.HasValue && initial.HasValue && initial.Value > 0)
            {
                return Math.Max(0, Math.Min(1, remaining.Value / initial.Value));
            }

            return 0.5;
        }
    }

    public SpoolsViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        ConfirmDeleteCommand = new AsyncRelayCommand(ConfirmDeleteAsync);

        AddNewCommand = new RelayCommand(AddNew);
        DeleteCommand = new RelayCommand(RequestDelete);
        CancelDeleteCommand = new RelayCommand(CancelDelete);
        CancelEditCommand = new RelayCommand(CancelEdit);
        MeasureCommand = new RelayCommand(OpenMeasurePopup);
        MeasureOkCommand = new AsyncRelayCommand(ConfirmMeasureAsync, () => !IsRemainingWeightNegative);
        MeasureCancelCommand = new RelayCommand(CancelMeasure);
    }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand AddNewCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IRelayCommand DeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IRelayCommand CancelEditCommand { get; }
    public IRelayCommand MeasureCommand { get; }
    public IAsyncRelayCommand MeasureOkCommand { get; }
    public IRelayCommand MeasureCancelCommand { get; }

    partial void OnSelectedSpoolChanged(Spool? value)
    {
        IsDeleteConfirmVisible = false;

        if (value is null)
            return;

        IsNew = false;
        EditSpool = SpoolEditModel.FromSpool(value, Filaments);
        StatusMessage = $"Selected spool #{value.Id}";
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilters();
    }

    partial void OnSelectedMaterialClassChanged(string? value)
    {
        ApplyFilters();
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
            _allSpools = spools.OrderByDescending(s => s.Id).ToList();

            // Populate material classes
            var materials = _allSpools
                .Where(s => s.Filament != null)
                .Select(s => NormalizeMaterialType(s.Filament!.Material))
                .Distinct()
                .OrderBy(m => m)
                .ToList();
            materials.Insert(0, "All Materials");
            MaterialClasses = new ObservableCollection<string>(materials);
            SelectedMaterialClass = "All Materials";

            ApplyFilters();

            StatusMessage = $"Loaded {_allSpools.Count} spools";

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

    private string NormalizeMaterialType(string? material)
    {
        if (string.IsNullOrWhiteSpace(material))
            return "Unknown";

        var normalized = material.Trim().ToUpperInvariant();

        if (normalized.Contains("PLA"))
            return "PLA";

        if (normalized.Contains("ABS"))
            return "ABS";

        if (normalized.Contains("PETG"))
            return "PETG";

        if (normalized.Contains("TPU") || normalized.Contains("FLEX"))
            return "TPU";

        if (normalized.Contains("NYLON") || normalized.Contains("PA"))
            return "Nylon";

        if (normalized.Contains("ASA"))
            return "ASA";

        if (normalized.Contains("POLYCARBONATE") || normalized.StartsWith("PC"))
            return "PC";

        return material;
    }

    private void ApplyFilters()
    {
        var filtered = _allSpools.AsEnumerable();

        // Apply search filter
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var searchLower = SearchText.ToLowerInvariant();
            filtered = filtered.Where(s =>
                (s.Filament?.Name?.ToLowerInvariant().Contains(searchLower) ?? false) ||
                (s.Filament?.Vendor?.Name?.ToLowerInvariant().Contains(searchLower) ?? false) ||
                (s.Location?.ToLowerInvariant().Contains(searchLower) ?? false) ||
                s.Id.ToString().Contains(searchLower)
            );
        }

        // Apply material class filter
        if (!string.IsNullOrWhiteSpace(SelectedMaterialClass) && SelectedMaterialClass != "All Materials")
        {
            filtered = filtered.Where(s =>
                s.Filament != null &&
                NormalizeMaterialType(s.Filament.Material) == SelectedMaterialClass
            );
        }

        Spools = new ObservableCollection<Spool>(filtered);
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

    private void OpenMeasurePopup()
    {
        if (EditSpool.SelectedFilament is null)
        {
            StatusMessage = "Select a filament first";
            return;
        }

        MeasureEmptyWeight = EditSpool.SpoolWeight ?? string.Empty;
        MeasuredWeight = string.Empty;
        IsMeasurePopupOpen = true;
        StartScalePolling();
    }

    private void ConfirmMeasure()
    {
        if (IsRemainingWeightNegative)
            return;

        var remaining = CalculatedRemainingWeight;
        if (remaining.HasValue)
        {
            EditSpool.RemainingWeight = NumberParsing.FormatNullableDouble(remaining.Value);
            StatusMessage = $"Updated remaining weight to {remaining.Value:F1}g";
        }

        IsMeasurePopupOpen = false;
    }

    private async Task ConfirmMeasureAsync()
    {
        if (IsRemainingWeightNegative)
            return;

        var remaining = CalculatedRemainingWeight;
        if (remaining.HasValue)
        {
            EditSpool.RemainingWeight = NumberParsing.FormatNullableDouble(remaining.Value);
        }

        StopScalePolling();
        IsMeasurePopupOpen = false;

        // Save immediately after measurement
        await SaveAsync();
    }

    private void CancelMeasure()
    {
        StopScalePolling();
        IsMeasurePopupOpen = false;
        StatusMessage = string.Empty;
        ScaleStatusMessage = string.Empty;
    }

    private void StartScalePolling()
    {
        StopScalePolling();
        _scalePollingCts = new CancellationTokenSource();
        _ = PollScaleAsync(_scalePollingCts.Token);
    }

    private void StopScalePolling()
    {
        _scalePollingCts?.Cancel();
        _scalePollingCts?.Dispose();
        _scalePollingCts = null;
        IsScaleConnected = false;
    }

    private async Task PollScaleAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var weight = await _scaleService.ReadWeightAsync(cancellationToken);

                if (weight.HasValue)
                {
                    IsScaleConnected = true;
                    MeasuredWeight = NumberParsing.FormatNullableDouble(weight.Value);
                    ScaleStatusMessage = $"Scale: {weight.Value:F0}g";
                }
                else
                {
                    IsScaleConnected = false;
                    ScaleStatusMessage = "Scale not connected";
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                IsScaleConnected = false;
                ScaleStatusMessage = "Scale not connected";
            }

            try
            {
                await Task.Delay(250, cancellationToken); // Poll every 250ms
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    partial void OnMeasuredWeightChanged(string value)
    {
        MeasureOkCommand.NotifyCanExecuteChanged();
    }

    partial void OnMeasureEmptyWeightChanged(string value)
    {
        MeasureOkCommand.NotifyCanExecuteChanged();
    }
}

public partial class SpoolEditModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FillPercentage))]
    private int? _id;

    [ObservableProperty]
    private Filament? _selectedFilament;

    [ObservableProperty]
    private string? _price;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FillPercentage))]
    private string? _remainingWeight;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FillPercentage))]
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

    public double FillPercentage
    {
        get
        {
            var remaining = NumberParsing.ParseNullableDouble(RemainingWeight);
            var initial = NumberParsing.ParseNullableDouble(InitialWeight);

            if (remaining.HasValue && initial.HasValue && initial.Value > 0)
            {
                return Math.Max(0, Math.Min(1, remaining.Value / initial.Value));
            }

            return 0.5; // Default to 50% if values are missing
        }
    }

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
