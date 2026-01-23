# SpoolManApp

A modern cross-platform desktop application for managing and analyzing 3D printer filament spools using the [Spoolman](https://github.com/Donkie/Spoolman) API.

![License](https://img.shields.io/badge/license-MIT-blue.svg)
![.NET](https://img.shields.io/badge/.NET-9.0-purple.svg)
![Avalonia](https://img.shields.io/badge/Avalonia-11.3-red.svg)

## Why SpoolManApp?

[Spoolman](https://github.com/Donkie/Spoolman) is an excellent filament management system, but its web interface has some limitations that SpoolManApp addresses:

**📊 Advanced Statistics & Analytics**  
While Spoolman excels at tracking individual spools, it lacks comprehensive statistical views. SpoolManApp provides interactive charts and pivot tables to answer questions like "How much red filament do I have in total?" — regardless of whether it's Sunlu Red, Bambu Fire Red, or eSun Bright Red. The intelligent color clustering system groups similar colors together, giving you meaningful insights at a glance.

**🎨 Modern, Visual Interface**  
SpoolManApp offers a sleek, dark-themed desktop experience with visual spool representations, real-time fill level indicators, and interactive charts. The custom spool visualization control shows you exactly how full each spool is with realistic 3D rendering.

**⚖️ Hardware Integration**  
Direct USB scale integration (Dymo M10 support) lets you weigh spools and update remaining amounts with a single click — no manual data entry required. The scale reads automatically and calculates remaining filament weight for you.

**🔍 Smart Filtering & Search**  
Filter your inventory by material type, search across multiple fields, and use the color clustering system to find all spools of a particular color family, even when they're from different manufacturers.

SpoolManApp is a **companion application** to Spoolman — it uses the same database and API, so you can use both the web UI and desktop app interchangeably. All your data stays in Spoolman, accessible from anywhere.

## Features

### 📊 Overview Dashboard
- **Real-time Statistics**: Total filament inventory displayed in kilograms
- **Interactive Pie Charts**: 
  - Material type distribution (PLA, PETG, ABS, TPU, etc.)
  - Color cluster distribution with intelligent grouping
  - Click-through filtering to view specific spools
- **Pivot Grid Analysis**: Cross-tabulate filament amounts by color and material type
- **Material Filtering**: Filter charts by specific material types

### 🎨 Intelligent Color Clustering
- **Fixed 10-Cluster System**: Consistent color grouping across all views
  - Black, Blue, Light Blue, Red, Yellow, Orange, Green, Light Green, Dark Green, White, Grey
- **CIEDE2000 Algorithm**: Perceptual color distance matching for accurate clustering
- **Automatic Assignment**: Colors are automatically assigned to the nearest cluster
- **Visual Indicators**: Color swatches throughout the interface

### 📦 Spool Management
- **Full CRUD Operations**: Create, read, update, and delete spools
- **Visual Spool Rendering**: Custom Canvas-based spool visualization showing:
  - Realistic fill levels with area-based physics
  - Gradient layering for 3D effect
  - Color-coded indicators (green/yellow/orange/red based on remaining weight)
- **Smart Search & Filtering**: Search by filament name, vendor, location, or ID
- **Material Class Filtering**: Filter spools by material type
- **Live Weight Measurement**: 
  - Dymo M10 digital scale integration via USB HID
  - Real-time weight polling at 250ms intervals
  - Automatic weight calculation (measured - empty spool weight)
  - One-click save after measurement
- **Detailed Editor**: Edit all spool properties including:
  - Price, weights (remaining, initial, empty), lengths
  - Location, lot number, comments
  - Archive status

### 🧵 Filament Management
- **Stock Tracking**: Automatic calculation of total stock weight per filament type
- **Vendor Association**: View filament manufacturer information
- **Color Visualization**: Hex color display with cluster name conversion

### 🏢 Manufacturer Management
- **Vendor Overview**: List all manufacturers with total stock weights
- **Logo Support**: Display manufacturer logos from Assets folder
- **Stock Aggregation**: Automatic calculation of total inventory per vendor

### 🎨 Custom Controls
- **SpoolVisualization**: Reusable Avalonia UserControl for rendering spools
  - Area-based fill calculation: `radius² = innerRadius² + fill × (maxRadius² - innerRadius²)`
  - 4-spoke structural design with filament layers in gaps
  - Dynamic color rendering from hex values
  - Automatic gradient generation for depth perception

## Technology Stack

- **Framework**: [Avalonia UI 11.3](https://avaloniaui.net/) - Cross-platform XAML-based UI framework
- **.NET**: 9.0 (latest LTS)
- **Architecture**: MVVM with [CommunityToolkit.Mvvm](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/) 8.4
- **Charting**: [LiveChartsCore 2.0](https://livecharts.dev/) with SkiaSharp rendering
- **Hardware Integration**: [HidSharp 2.6](https://www.zer7.com/software/hidsharp) for USB scale communication
- **JSON**: Newtonsoft.Json for API serialization and configuration
- **HTTP**: System.Net.Http.Json for REST API communication

## Getting Started

### Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Spoolman server](https://github.com/Donkie/Spoolman) running and accessible
- (Optional) Dymo M10 digital scale for weight measurement

### Installation

1. **Clone the repository**:
   ```bash
   git clone https://github.com/yourusername/SpoolManApp.git
   cd SpoolManApp
   ```

2. **Configure API endpoint** (optional):
   
   Edit `appsettings.json` to point to your Spoolman instance:
   ```json
   {
     "SpoolmanApi": {
       "BaseUrl": "http://your-server:7912/api/v1/"
     }
   }
   ```

3. **Restore dependencies**:
   ```bash
   dotnet restore
   ```

4. **Build the application**:
   ```bash
   dotnet build
   ```

5. **Run the application**:
   ```bash
   dotnet run
   ```

### Building for Distribution

```bash
# Windows
dotnet publish -c Release -r win-x64 --self-contained

# Linux
dotnet publish -c Release -r linux-x64 --self-contained

# macOS
dotnet publish -c Release -r osx-x64 --self-contained
```

## Project Structure

```
SpoolManApp/
├── Models/                    # Data models & DTOs
│   ├── Vendor.cs             # Manufacturer entity
│   ├── Filament.cs           # Filament type entity
│   ├── Spool.cs              # Spool entity
│   └── ApiDtos.cs            # API request/response DTOs
├── Services/                  # Business logic & integrations
│   ├── SpoolmanApiService.cs # REST API client
│   ├── ColorClusteringService.cs # CIEDE2000 color clustering
│   ├── DymoScaleService.cs   # USB scale integration
│   ├── ConfigurationService.cs # appsettings.json reader
│   └── NumberParsing.cs      # Locale-safe number conversion
├── ViewModels/                # MVVM ViewModels
│   ├── ViewModelBase.cs      # Base ViewModel class
│   ├── MainWindowViewModel.cs # Main window navigation
│   ├── OverviewViewModel.cs  # Dashboard statistics
│   ├── SpoolsViewModel.cs    # Spool management
│   ├── FilamentsViewModel.cs # Filament overview
│   └── ManufacturersViewModel.cs # Vendor overview
├── Views/                     # Avalonia XAML views
│   ├── MainWindow.axaml      # Main application window
│   ├── OverviewView.axaml    # Dashboard view
│   ├── SpoolsView.axaml      # Spool management view
│   ├── FilamentsView.axaml   # Filament list view
│   ├── ManufacturersView.axaml # Vendor list view
│   └── SpoolVisualization.axaml # Custom spool renderer
├── Converters/                # XAML value converters
│   ├── HexToColorConverter.cs
│   ├── ColorHexToNameConverter.cs
│   ├── SpoolFillLevelToIconConverter.cs
│   ├── RemainingWeightToColorConverter.cs
│   ├── ManufacturerNameToLogoConverter.cs
│   ├── BoolToColorConverter.cs
│   └── NullableDoubleToColorConverter.cs
├── Assets/                    # Application resources
│   ├── SpoolIcons/           # Fill level indicator icons
│   └── manufacturerlogos/    # Vendor logo images
└── appsettings.json          # Configuration file
```

## Configuration

### API Endpoint
The application reads the Spoolman API base URL from `appsettings.json`. If not present, it defaults to `http://homeassistant.local:7912/api/v1/`.

### Material Normalization
Materials are automatically normalized for consistent grouping:
- PLA+ / PLA Basic / PLA Silk → **PLA**
- PETG variants → **PETG**
- ABS variants → **ABS**
- TPU / Flexible → **TPU**
- Nylon / PA → **Nylon**
- PC / Polycarbonate → **PC**

### Color Clustering
The application uses a fixed 10-cluster system for consistent color grouping:
- **Black** (#000000)
- **Light Blue** (#40A0FF) - Brighter to differentiate from grey
- **Blue** (#0000FF)
- **Red** (#FF0000)
- **Yellow** (#FFFF00)
- **Orange** (#FFA500)
- **Light Green** (#A0FFA0) - Brighter to differentiate from white
- **Dark Green** (#006400)
- **White** (#F0F0F0) - Off-white to catch bone/natural colors
- **Grey** (#A0A0A0) - Catches silver/transparent filaments

Colors are assigned using CIEDE2000 perceptual distance to the nearest cluster.

## Hardware Integration

### Dymo M10 Digital Scale
The application supports automatic weight reading from Dymo M10 USB scales:
- **VID**: 0x0922 (Dymo Corporation)
- **PID**: 0x8009 (M10 Digital Scale)
- **Protocol**: USB HID
- **Polling Rate**: 250ms
- **Units**: Grams (automatic conversion from ounces)

The scale is detected automatically when the Measure popup is opened and disconnects when closed.

## Development

### MVVM Pattern
The application strictly follows MVVM architecture:
- **Models**: Plain C# classes matching Spoolman API entities
- **ViewModels**: CommunityToolkit.Mvvm with `[ObservableProperty]` and `[RelayCommand]` attributes
- **Views**: Avalonia XAML with compiled bindings enabled by default

### Async/Await
All API calls and long-running operations use async/await to maintain UI responsiveness. The `IsLoading` property triggers loading indicators during operations.

### Number Handling
All number input/output uses `NumberParsing.ParseNullableDouble()` and `FormatNullableDouble()` for locale-safe parsing (handles both comma and period decimal separators).

### Event Handling
- **Pie Charts**: Use `DataPointerDown` event (not `ChartPointPointerDown`)
- **Focus Management**: Subscribe to ViewModel `PropertyChanged` in code-behind
- **Popups**: Use Grid with `ZIndex="1000"` and semi-transparent overlay

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Acknowledgments

- [Spoolman](https://github.com/Donkie/Spoolman) - The excellent filament management system this app integrates with
- [Avalonia UI](https://avaloniaui.net/) - Cross-platform XAML framework
- [LiveCharts](https://livecharts.dev/) - Beautiful charting library
- CIEDE2000 algorithm for perceptual color distance calculation
