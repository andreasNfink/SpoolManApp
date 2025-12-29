# SpoolManApp

A modern desktop application for managing and analyzing 3D printer filament spools using the Spoolman API.

## Features

### Analysis Dashboard
- **Filament Statistics**: View total filament amounts in kilograms
- **Pie Charts**: Interactive pie charts showing filament distribution by type/material
- **Color Clustering**: Intelligent color grouping using CIEDE2000 color distance algorithm
- **Pivot Grid**: Analyze filament amounts by clustered colors and material types

### Technology Stack
- **Framework**: Avalonia 11.x with .NET 9
- **Architecture**: MVVM pattern with CommunityToolkit.Mvvm
- **Charting**: LiveCharts2 for interactive visualizations
- **API**: Connects to Spoolman REST API (http://homeassistant.local:7912/api/v1/)

## Getting Started

### Prerequisites
- .NET 9 SDK
- Spoolman server running (tested with http://homeassistant.local:7912/)

### Installation

1. Clone the repository:
```bash
git clone <repository-url>
cd SpoolManApp
```

2. Restore dependencies:
```bash
dotnet restore
```

3. Build the application:
```bash
dotnet build
```

4. Run the application:
```bash
dotnet run
```

## Project Structure

```
SpoolManApp/
├── Models/              # Data models matching Spoolman API entities
│   ├── Vendor.cs
│   ├── Filament.cs
│   └── Spool.cs
├── Services/            # Business logic and API communication
│   ├── SpoolmanApiService.cs
│   └── ColorClusteringService.cs
├── ViewModels/          # MVVM ViewModels
│   ├── ViewModelBase.cs
│   ├── MainWindowViewModel.cs
│   └── AnalysisViewModel.cs
├── Views/               # Avalonia XAML views
│   ├── MainWindow.axaml
│   └── AnalysisView.axaml
├── Converters/          # Value converters
│   └── HexToColorConverter.cs
└── Assets/              # Application resources
```

## Color Clustering Algorithm

The application uses the CIEDE2000 color distance algorithm to group similar colors together. This provides:
- More accurate color similarity than simple RGB distance
- Human-perception-based color grouping
- Configurable similarity threshold (default: 20.0)

Instead of seeing "Fire Red", "Dark Red", "Luminous Red" separately, they are grouped under a single "Red" cluster, making analysis more meaningful.

## API Configuration

The application connects to the Spoolman API at `http://homeassistant.local:7912/api/v1/` by default. To change this:

1. Open `Services/SpoolmanApiService.cs`
2. Modify the `BaseUrl` constant

## Future Enhancements

The architecture is designed to eventually support all Spoolman web UI features:
- Spool management (add, edit, delete)
- Filament type management
- Vendor management
- Weight tracking and usage statistics
- Import/Export functionality
- Settings management

## License

[Your License Here]

## Contributing

Contributions are welcome! Please feel free to submit pull requests.
