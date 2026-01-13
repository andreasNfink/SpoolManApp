# SpoolManApp - Avalonia .NET 9 Filament Management

## Project Overview
Avalonia 11.x desktop app (targeting .NET 9) for managing filament spools via the Spoolman REST API.

## Architecture
- **Pattern**: MVVM using CommunityToolkit.Mvvm (not ReactiveUI)
- **API**: Spoolman REST API at http://homeassistant.local:7912/api/v1/
- **UI**: Avalonia XAML, dark theme (#1E1E1E background, #2D2D30 panels)
- **Charting**: LiveChartsCore.SkiaSharpView (pie charts with DataPointerDown events)
- **Color Clustering**: Fixed 10-cluster system using CIEDE2000 perceptual distance
- **Custom Controls**: SpoolVisualization (Canvas-based spool rendering with fill level)

## Project Structure
- `/Models` – Spoolman entities (Vendor, Filament, Spool) + API DTOs
- `/Services` – SpoolmanApiService, ColorClusteringService, NumberParsing utilities
- `/ViewModels` – CommunityToolkit MVVM ViewModels (Overview, Spools, Filaments, Manufacturers)
- `/Views` – Avalonia UserControls + code-behind for focus/event handling
- `/Converters` – HexToColor, SpoolFillLevelToIcon, RemainingWeightToColor, ManufacturerNameToLogo, ColorHexToName, BoolToColor, NullableDoubleToColor
- `/Assets/SpoolIcons` – 25%, 50%, 75%, 100% fill level icons

## Current Features
- **Overview Page**: Total filament stats, pie charts (by material, by color cluster), pivot table (color × material), interactive pie chart popups showing filtered spools
- **Spools Page**: DataGrid with search/filter, material class filter, color visualization, fill level icons, manufacturer logos, spool detail editor, **Measure popup** for weighing spools with auto-save
- **Filaments Page**: List with stock weight calculations, color swatches, vendor logos
- **Manufacturers Page**: List with stock weight calculations, vendor logos
- **Material Normalization**: PLA+/PLA Basic → PLA; PETG/ABS/TPU/ASA/PC/Nylon variants grouped
- **Color Clustering**: 10 fixed clusters (Black #000000, Light Blue #40A0FF, Blue #0000FF, Red #FF0000, Yellow #FFFF00, Orange #FFA500, Light Green #A0FFA0, Dark Green #006400, White #F0F0F0, Grey #A0A0A0)
- **Spool Visualization**: Dynamic Canvas-based spool rendering showing fill percentage with realistic area-based physics, gradient layers, color-coded fill levels

## Development Guidelines

### MVVM & Commands
- Use async/await for all API calls; keep UI responsive
- Follow MVVM strictly; use CommunityToolkit.Mvvm attributes ([ObservableProperty], [RelayCommand])
- Use AsyncRelayCommand for async operations, RelayCommand for sync
- Use NotifyPropertyChangedFor for computed properties
- For commands with conditions, use constructor overload: `new RelayCommand(Method, () => condition)`

### API Integration
- Keep API base URL with trailing slash; endpoints without leading slash
- Use NumberParsing.ParseNullableDouble/FormatNullableDouble for locale-safe number handling
- Wrapper classes (VendorWithStock, FilamentWithStock) for computed properties like StockKg

### Color System
- Fixed 10 clusters using CIEDE2000 nearest-neighbor assignment (NOT dynamic clustering)
- ColorClusteringService.GetColorName() returns consistent cluster name for any hex
- ColorClusteringService.ClusterColorsByName() aggregates weights by cluster
- All color grouping/filtering uses cluster names, not hex codes
- Cluster hex codes tuned for real filament colors (grey #A0A0A0 catches silver/transparent, white #F0F0F0 catches bone/natural)

### UI Patterns
- **Popups/Overlays**: Use Grid wrapper with popup at ZIndex="1000", semi-transparent overlay (#CC000000)
- **Focus Management**: Subscribe to ViewModel PropertyChanged in code-behind, use FindControl<T>() to set focus
- **Color Indicators**: Use MultiBinding with NullableDoubleToColorConverter for fill-level colors (green >70%, yellow 30-70%, orange 10-30%, red <10%)
- **Input Fields**: FontSize="18" FontWeight="Bold" for primary inputs, auto-focus on popup open
- **Binding Safety**: Use FallbackValue='' and TargetNullValue='' to prevent InvalidCastException on nullable values

### Custom Controls
- SpoolVisualization: FilamentColorHex and FillPercentage dependency properties
- DrawSpool() uses Math.Sqrt area interpolation for realistic fill (radius² = innerRadius² + fill × (maxRadius² - innerRadius²))
- Gradient layers with 0.08 brightness reduction, grey rim/spokes, +40 RGB outer edge for contrast

### Event Handling
- Pie charts: Use DataPointerDown (NOT ChartPointPointerDown)
- KeyBindings: Add to both TextBox and Button for Enter key handling
- Maintain _allSpools list for popup filtering after clustering

### Common Patterns
- Stock weight: Sum RemainingWeight grouped by FilamentId/VendorId
- Material normalization: CONTAINS checks (e.g., "PLA+" contains "PLA")
- Search filters: ToLowerInvariant() for case-insensitive matching
- Grid layouts: Use ColumnDefinitions/RowDefinitions for responsive spacing

### Known Issues
- SpoolVisualization.axaml.cs:209 - Nullable warning on Segments property (non-critical)

### Recent Changes (Dec 2025)
- Refactored color clustering from dynamic to fixed 10 clusters for consistency
- Added Measure popup to Spools view with auto-save after measurement
- Created NullableDoubleToColorConverter for multi-value color binding
- Moved popup overlays outside ScrollViewer for proper Z-ordering
- Added PropertyChanged subscriptions for focus management in popups
