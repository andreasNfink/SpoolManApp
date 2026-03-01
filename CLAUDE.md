# CLAUDE.md — SpoolManApp Codebase Guide for AI Assistants

This file provides a comprehensive reference for AI assistants (Claude, Copilot, etc.) working on this codebase. It covers architecture, conventions, patterns, and gotchas.

---

## Project Overview

**SpoolManApp** is a cross-platform desktop application built with Avalonia UI and .NET 9 for managing 3D printer filament spools via the [Spoolman](https://github.com/Donkie/Spoolman) REST API.

- **Language:** C# 12 with nullable reference types enabled
- **Framework:** .NET 9.0
- **UI:** Avalonia UI 11.3.10 (XAML-based, cross-platform)
- **Pattern:** MVVM using CommunityToolkit.Mvvm
- **Backend:** Spoolman REST API (no local database)
- **License:** MIT

---

## Tech Stack

| Component | Library | Version |
|---|---|---|
| UI Framework | Avalonia | 11.3.10 |
| DataGrid | Avalonia.Controls.DataGrid | 11.3.10 |
| Theme | Avalonia.Themes.Fluent | 11.3.10 |
| MVVM Toolkit | CommunityToolkit.Mvvm | 8.4.0 |
| Charts | LiveChartsCore.SkiaSharpView.Avalonia | 2.0.0-rc6.1 |
| USB HID (scale) | HidSharp | 2.6.2 |
| JSON serialization | Newtonsoft.Json | 13.0.4 |
| HTTP+JSON | System.Net.Http.Json | 10.0.1 |

> `Avalonia.Diagnostics` is included only in Debug builds.

---

## Project Structure

```
SpoolManApp/
├── Models/                 # Plain C# domain models + API DTOs
│   ├── Spool.cs
│   ├── Filament.cs
│   ├── Vendor.cs
│   └── ApiDtos.cs          # VendorUpsertDto, FilamentUpsertDto, SpoolUpsertDto
├── ViewModels/             # CommunityToolkit.Mvvm ViewModels
│   ├── ViewModelBase.cs
│   ├── MainWindowViewModel.cs
│   ├── OverviewViewModel.cs
│   ├── SpoolsViewModel.cs
│   ├── FilamentsViewModel.cs
│   └── ManufacturersViewModel.cs
├── Views/                  # Avalonia XAML views + code-behind
│   ├── MainWindow.axaml / .axaml.cs
│   ├── OverviewView.axaml / .axaml.cs
│   ├── SpoolsView.axaml / .axaml.cs
│   ├── FilamentsView.axaml / .axaml.cs
│   ├── ManufacturersView.axaml / .axaml.cs
│   └── SpoolVisualization.axaml / .axaml.cs   # Custom Canvas control
├── Services/               # Business logic and integrations
│   ├── SpoolmanApiService.cs   # REST client for Spoolman API
│   ├── ColorClusteringService.cs
│   ├── ConfigurationService.cs
│   ├── DymoScaleService.cs     # USB HID scale integration
│   └── NumberParsing.cs
├── Converters/             # Avalonia IValueConverter implementations
│   ├── HexToColorConverter.cs
│   ├── ColorHexToNameConverter.cs
│   ├── BoolToColorConverter.cs
│   ├── NullableDoubleToColorConverter.cs
│   ├── RemainingWeightToColorConverter.cs
│   ├── SpoolFillLevelToIconConverter.cs
│   └── ManufacturerNameToLogoConverter.cs
├── Assets/
│   ├── manufacturerlogos/  # Vendor PNG/JPG logos
│   └── (spool fill icons, app icons)
├── App.axaml / App.axaml.cs
├── Program.cs
├── ViewLocator.cs
├── appsettings.json        # API base URL configuration
└── SpoolManApp.csproj
```

---

## Development Setup & Build Commands

```bash
# Restore NuGet packages
dotnet restore

# Build (Debug)
dotnet build

# Run
dotnet run

# Publish self-contained binaries
dotnet publish -c Release -r win-x64 --self-contained    # Windows
dotnet publish -c Release -r linux-x64 --self-contained  # Linux
dotnet publish -c Release -r osx-x64 --self-contained    # macOS
```

**No test projects exist.** All testing is currently manual.

### Configuration

`appsettings.json` is copied to output directory. Edit `BaseUrl` to point to your Spoolman instance:

```json
{
  "SpoolmanApi": {
    "BaseUrl": "http://homeassistant.local:7912/api/v1/"
  }
}
```

`ConfigurationService` uses `Lazy<T>` singleton and falls back to the default URL above. Always keep a trailing slash on `BaseUrl`; API endpoints must **not** have a leading slash.

---

## Architecture

### MVVM Pattern

The app follows strict MVVM using **CommunityToolkit.Mvvm** source generators — not ReactiveUI.

- **`[ObservableProperty]`** — generates backing field + `INotifyPropertyChanged` for a property
- **`[RelayCommand]`** — generates `IRelayCommand` for a method
- **`[NotifyPropertyChangedFor]`** — notifies dependent properties when source changes
- Use `AsyncRelayCommand` for async operations, `RelayCommand` for sync
- Conditional commands: `new RelayCommand(Method, () => condition)`

### Navigation

`MainWindowViewModel` manages navigation via a `CurrentPage` property. Content-based navigation in `MainWindow.axaml` switches between UserControl views using a `ContentControl`.

### Service Layer

Services are instantiated directly (no DI container). Key services:

| Service | Responsibility |
|---|---|
| `SpoolmanApiService` | All Spoolman REST API calls |
| `ColorClusteringService` | Assigns hex colors to named clusters |
| `ConfigurationService` | Reads `appsettings.json` |
| `DymoScaleService` | Reads weight from Dymo M10 USB scale |
| `NumberParsing` | Locale-safe double/int parsing and formatting |

---

## Domain Models

All models use `[JsonPropertyName]` attributes for snake_case API serialization (Newtonsoft.Json).

### Spool
Key fields: `id`, `filament` (nested `Filament`), `remaining_weight`, `initial_weight`, `spool_weight`, `used_weight`, `remaining_length`, `used_length`, `location`, `lot_nr`, `comment`, `archived`, `extra`

Computed: `ColorName` — derived from `Filament.ColorHex` via `ColorClusteringService`

### Filament
Key fields: `id`, `name`, `vendor` (nested `Vendor`), `material`, `density`, `diameter`, `weight`, `color_hex`, `multi_color_hexes`, `settings_extruder_temp`, `settings_bed_temp`

### Vendor
Key fields: `id`, `name`, `comment`, `empty_spool_weight`

### API DTOs (`ApiDtos.cs`)
Used for POST/PATCH requests: `VendorUpsertDto`, `FilamentUpsertDto`, `SpoolUpsertDto`

---

## API Reference

Base URL (from `appsettings.json`): `http://homeassistant.local:7912/api/v1/`

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `health` | Health check |
| GET | `spool?allow_archived={bool}` | List all spools |
| GET | `spool/{id}` | Get spool by ID |
| PATCH | `spool/{id}` | Update spool |
| POST | `spool` | Create spool |
| DELETE | `spool/{id}` | Delete spool |
| GET | `filament` | List all filaments |
| GET | `filament/{id}` | Get filament by ID |
| PATCH | `filament/{id}` | Update filament |
| POST | `filament` | Create filament |
| DELETE | `filament/{id}` | Delete filament |
| GET | `vendor` | List all vendors |
| GET | `vendor/{id}` | Get vendor by ID |
| PATCH | `vendor/{id}` | Update vendor |
| POST | `vendor` | Create vendor |
| DELETE | `vendor/{id}` | Delete vendor |
| GET | `material` | List material types |
| GET | `location` | List storage locations |

HTTP client timeout: 30 seconds. Errors are caught and logged to `Console.WriteLine`; callers receive empty collections on failure.

---

## Key Conventions & Patterns

### Number Handling

Always use `NumberParsing` utilities — **never** `double.Parse()` or `double.TryParse()` directly. The app must handle locales that use commas as decimal separators.

```csharp
double? value = NumberParsing.ParseNullableDouble(inputString);
string formatted = NumberParsing.FormatNullableDouble(value);
```

### Material Normalization

Materials are normalized using CONTAINS logic, not exact match:

| Variant | Normalized To |
|---|---|
| PLA+, PLA Basic, PLA-CF | PLA |
| PETG, PETG-CF | PETG |
| TPU variants | TPU |
| ABS variants | ABS |
| ASA variants | ASA |
| PC variants | PC |
| Nylon/PA variants | Nylon |

### Color Clustering

The app uses a **fixed 10-cluster** system (not dynamic k-means). Color clusters:

| Cluster Name | Representative Hex |
|---|---|
| Black | #000000 |
| Light Blue | #40A0FF |
| Blue | #0000FF |
| Red | #FF0000 |
| Yellow | #FFFF00 |
| Orange | #FFA500 |
| Light Green | #A0FFA0 |
| Dark Green | #006400 |
| White | #F0F0F0 |
| Grey | #A0A0A0 |

Distance is computed using **CIEDE2000** in LAB color space. `ColorClusteringService` provides:
- `GetColorName(hexString)` → cluster name for any hex
- `ClusterColorsByName(spools)` → aggregated weight by cluster

Grey (#A0A0A0) is intentionally tuned to capture silver and transparent filaments. White (#F0F0F0) captures bone/natural.

### Wrapper Classes

Use `VendorWithStock` and `FilamentWithStock` wrappers (not the raw models) when you need computed properties like `StockKg` in ViewModels:

```csharp
public class FilamentWithStock
{
    public Filament Filament { get; }
    public double StockKg { get; }  // Sum of remaining_weight grouped by filament
}
```

### Async & Threading

- All API calls must be `async`/`await`
- Use `IsLoading` boolean flag in ViewModels to disable UI during loads
- Keep UI thread free — no blocking calls

---

## UI Patterns

### Theme / Visual Style
- Background: `#1E1E1E` (dark)
- Panel background: `#2D2D30`
- Fluent theme (`Avalonia.Themes.Fluent`)
- Font: Inter

### Popups and Overlays

Overlay pattern — place popup **outside** `ScrollViewer` in a `Grid` wrapper:

```xml
<Grid>
  <!-- Main content -->
  <ScrollViewer>...</ScrollViewer>

  <!-- Overlay (always on top) -->
  <Border ZIndex="1000" Background="#CC000000" IsVisible="{Binding IsPopupVisible}">
    <!-- Popup content -->
  </Border>
</Grid>
```

### Focus Management

Set focus on popup open by subscribing to `PropertyChanged` in code-behind:

```csharp
ViewModel.PropertyChanged += (_, e) =>
{
    if (e.PropertyName == nameof(ViewModel.IsPopupVisible) && ViewModel.IsPopupVisible)
        this.FindControl<TextBox>("MyInput")?.Focus();
};
```

### Color Indicators (Fill Level)

Use `NullableDoubleToColorConverter` with `MultiBinding` for fill-level color coding:

- > 70% remaining → Green
- 30–70% → Yellow
- 10–30% → Orange
- < 10% → Red

### Input Fields

- Primary inputs: `FontSize="18" FontWeight="Bold"`
- Auto-focus inputs when popups open
- Binding safety: always add `FallbackValue=''` and `TargetNullValue=''` to prevent `InvalidCastException` on nullable values

### Binding (Compiled Bindings)

`AvaloniaUseCompiledBindingsByDefault` is **enabled** in the `.csproj`. This means:
- Bindings are type-checked at compile time
- `DataType` must be declared on the root element or `DataTemplate`
- Reflection-based bindings require explicit `ReflectionBinding`

### Event Handling in Views

- **Pie charts**: Use `DataPointerDown` event — **not** `ChartPointPointerDown`
- **Enter key**: Add `KeyBindings` to both `TextBox` and `Button`
- After clustering, maintain `_allSpools` list separately for popup filtering

### Charts

LiveChartsCore pie charts with `DataPointerDown` events trigger popups showing filtered spool lists. The `OverviewViewModel` manages the pivot table (color × material) and chart data series.

---

## Custom Controls

### SpoolVisualization

A `Canvas`-based custom control (`Views/SpoolVisualization.axaml.cs`) that renders a spool with realistic fill-level visualization.

**Dependency properties:**
- `FilamentColorHex` — hex string for the filament color
- `FillPercentage` — `double` from 0.0 to 1.0

**Fill physics:** Uses `Math.Sqrt` area interpolation for realistic fill:
```
radius² = innerRadius² + fill × (maxRadius² - innerRadius²)
```

**Visual layers:** Gradient fill, grey rim/spokes, +40 RGB outer edge for contrast, 0.08 brightness reduction between gradient layers.

> **Known issue:** `SpoolVisualization.axaml.cs:209` has a non-critical nullable warning on the `Segments` property.

---

## Converters Reference

| Converter | Input → Output |
|---|---|
| `HexToColorConverter` | `string` hex → `Color` |
| `ColorHexToNameConverter` | `string` hex → cluster name `string` |
| `BoolToColorConverter` | `bool` → `Color` |
| `NullableDoubleToColorConverter` | `double?` → `Color` (fill-level colors) |
| `RemainingWeightToColorConverter` | `double` → `Color` |
| `SpoolFillLevelToIconConverter` | `double` fill % → icon `Bitmap` (25/50/75/100%) |
| `ManufacturerNameToLogoConverter` | vendor name `string` → logo `Bitmap` |

---

## Hardware Integration — Dymo Scale

`DymoScaleService` connects to a **Dymo M10** digital scale via USB HID:
- Vendor ID: `0x0922`, Product ID: `0x8009`
- Polls every 250ms
- Auto-detects grams vs. ounces and converts to grams
- Used in the **Measure popup** on the Spools page to weigh a spool and auto-save remaining weight

---

## Assets

| Path | Contents |
|---|---|
| `Assets/manufacturerlogos/` | PNG/JPG logos for AmazonBasics, Bambu Lab, eSUN, Geeetech, Kexcelled, Overture |
| `Assets/` (root) | Spool fill icons (25%, 50%, 75%, 100%), app icons (.ico, .icns) |

`ManufacturerNameToLogoConverter` maps vendor name strings to logo bitmaps at runtime.

---

## Git Workflow

- **Main branch:** `main` (protected)
- **Development branch naming:** `claude/<description>-<ID>` for AI-assisted work
- Commit messages should be descriptive (avoid `xxx`, `aaa` style messages)
- No CI/CD pipelines are currently configured

---

## What Does Not Exist (Intentionally)

- **No local database** — all state is in the Spoolman API
- **No DI container** — services are directly instantiated
- **No unit tests** — manual testing only
- **No Docker** — distributed as self-contained native executables
- **No authentication** — assumes Spoolman is on a trusted local network or behind proxy auth
