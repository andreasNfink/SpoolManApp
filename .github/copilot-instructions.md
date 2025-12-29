# SpoolManApp - Avalonia .NET 9 Filament Management

## Project Overview
Avalonia 11.x desktop app (targeting .NET 9) for managing filament spools via the Spoolman REST API.

## Architecture
- **Pattern**: MVVM using CommunityToolkit.Mvvm (not ReactiveUI)
- **API**: Spoolman REST API at http://homeassistant.local:7912/api/v1/
- **UI**: Avalonia XAML, dark theme
- **Charting**: LiveChartsCore.SkiaSharpView (pie charts)
- **Color Clustering**: Custom CIEDE2000/RGB distance utilities

## Project Structure
- `/Models` – Spoolman entities (Vendor, Filament, Spool)
- `/Services` – API client + color clustering helpers
- `/ViewModels` – Toolkit MVVM ViewModels (Analysis, MainWindow)
- `/Views` – Avalonia views and code-behind
- `/Converters` – Hex-to-Color converter

## Current Features
- Analysis page: total filament, pie by material, pie by color (top 10 clustered), pivot table by color cluster x material (ItemsControl-based)
- Material normalization (PLA+/PLA Basic → PLA; PETG/ABS/TPU/ASA/PC/Nylon variants grouped)
- Dark theme throughout

## Development Guidelines
- Use async/await for all API calls; keep UI responsive
- Follow MVVM strictly; use CommunityToolkit attributes and commands
- Keep API base URL with trailing slash; endpoints without leading slash
- Use CIEDE2000/RGB distance for clustering; prefer top-N color display for clarity
