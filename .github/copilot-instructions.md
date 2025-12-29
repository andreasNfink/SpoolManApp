# SpoolManApp - Avalonia .NET 9 Filament Management

## Project Overview
SpoolManApp is an Avalonia-based desktop application for managing 3D printer filament spools via the Spoolman API.

## Architecture
- **Pattern**: MVVM with ReactiveUI
- **API**: Spoolman REST API at http://homeassistant.local:7912/api/v1/
- **UI Framework**: Avalonia 11.x with .NET 9
- **Charting**: LiveCharts2 or ScottPlot
- **Color Clustering**: Custom algorithm using color distance calculations

## Project Structure
- `/Models` - Data models matching Spoolman API entities
- `/Services` - API client and business logic services
- `/ViewModels` - MVVM ViewModels using ReactiveUI
- `/Views` - Avalonia XAML views
- `/Helpers` - Utility classes (color clustering, etc.)

## Current Features
- Analysis page with filament statistics
- Pie charts showing filament amounts by type
- Pivot grid with color clustering
- Color similarity grouping using color distance algorithms

## Development Guidelines
- Use async/await for all API calls
- Follow MVVM pattern strictly
- Use ReactiveUI for property binding and commands
- Keep UI responsive with proper async handling
- Group similar colors using CIEDE2000 or similar color distance algorithms
