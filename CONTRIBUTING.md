# Contributing to SpoolManApp

Thank you for your interest in contributing to SpoolManApp! This document provides guidelines and best practices for contributing to the project.

## Getting Started

1. **Fork the repository** on GitHub
2. **Clone your fork** locally
3. **Create a feature branch** from `main`
4. **Make your changes** following the guidelines below
5. **Test your changes** thoroughly
6. **Submit a pull request** with a clear description

## Development Setup

### Prerequisites
- .NET 9 SDK or later
- Visual Studio 2022, Rider, or VS Code with C# extension
- Spoolman server instance for testing (local or remote)

### Building
```bash
dotnet restore
dotnet build
```

### Running
```bash
dotnet run
```

## Code Guidelines

### Architecture
SpoolManApp follows **MVVM** architecture using CommunityToolkit.Mvvm:

- **Models**: Plain C# classes (POCOs) matching Spoolman API entities
- **ViewModels**: Use `[ObservableProperty]` and `[RelayCommand]` attributes
- **Views**: Avalonia XAML with code-behind for UI-specific logic only

### Coding Standards

#### C# Style
- Use **C# 12** features where appropriate
- Follow [Microsoft C# Coding Conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- Use `var` when the type is obvious from the right side
- Use explicit types when clarity is needed
- Enable nullable reference types (`<Nullable>enable</Nullable>`)

#### Naming Conventions
- **PascalCase**: Classes, methods, properties, public fields
- **camelCase**: Local variables, parameters
- **_camelCase**: Private fields
- **PascalCase with I prefix**: Interfaces (`IMyInterface`)

#### MVVM Patterns
```csharp
// ObservableProperty with auto-generated property
[ObservableProperty]
private string _statusMessage = string.Empty;

// NotifyPropertyChangedFor for computed properties
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(FullName))]
private string _firstName = string.Empty;

public string FullName => $"{FirstName} {LastName}";

// Commands
[RelayCommand]
private void DoSomething()
{
    // Sync operation
}

[RelayCommand]
private async Task DoSomethingAsync()
{
    // Async operation
}

// Commands with conditions
public MyViewModel()
{
    SaveCommand = new RelayCommand(Save, () => IsValid);
}
```

#### Async/Await
- **Always** use async/await for I/O operations (API calls, file access)
- Use `Task` for async methods without return values
- Use `Task<T>` for async methods with return values
- Name async methods with `Async` suffix
- Use `ConfigureAwait(false)` for library code (not needed in UI code)

```csharp
public async Task<List<Spool>> LoadSpoolsAsync()
{
    IsLoading = true;
    try
    {
        var spools = await _apiService.GetSpoolsAsync();
        return spools;
    }
    finally
    {
        IsLoading = false;
    }
}
```

#### Error Handling
- Use try-catch blocks for expected exceptions
- Display user-friendly error messages
- Log exceptions to console for debugging
- Never swallow exceptions silently

```csharp
try
{
    await _apiService.SaveSpoolAsync(spool);
    StatusMessage = "Saved successfully";
}
catch (HttpRequestException ex)
{
    StatusMessage = $"Network Error: {ex.Message}";
}
catch (Exception ex)
{
    StatusMessage = $"Error: {ex.GetType().Name}: {ex.Message}";
    Console.WriteLine($"Unexpected error: {ex}");
}
```

### Avalonia XAML Guidelines

#### Bindings
- Use **compiled bindings** by default (enabled project-wide)
- Use `FallbackValue` and `TargetNullValue` for nullable types
- Use `StringFormat` for simple formatting
- Use converters for complex transformations

```xml
<!-- Compiled binding (default) -->
<TextBlock Text="{Binding StatusMessage}" />

<!-- Nullable double binding -->
<TextBox Text="{Binding RemainingWeight, FallbackValue='', TargetNullValue=''}" />

<!-- String formatting -->
<TextBlock Text="{Binding TotalKg, StringFormat='{}{0:F2} kg'}" />

<!-- Multi-binding with converter -->
<TextBlock>
    <TextBlock.Foreground>
        <MultiBinding Converter="{StaticResource NullableDoubleToColorConverter}">
            <Binding Path="RemainingWeight" />
            <Binding Path="InitialWeight" />
        </MultiBinding>
    </TextBlock.Foreground>
</TextBlock>
```

#### Styling
- Use consistent spacing: `Margin="10"` or `Margin="10,5"`
- Use dark theme colors matching the application:
  - Background: `#1E1E1E`
  - Panels: `#2D2D30`
  - Borders: `#3F3F46`
  - Accent: `#007ACC`
- Font sizes: 14 (default), 16 (labels), 18 (inputs), 20 (headers)

### API Integration

#### Number Handling
**CRITICAL**: Always use `NumberParsing` helper methods for locale-safe number parsing:

```csharp
// Parsing (handles both comma and period decimals)
var weight = NumberParsing.ParseNullableDouble(textBoxValue);

// Formatting (uses current culture)
var formatted = NumberParsing.FormatNullableDouble(weight);

// DON'T do this (breaks in non-US locales):
var weight = double.Parse(textBoxValue); // ❌
```

#### API Service Pattern
```csharp
public async Task<Spool?> GetSpoolByIdAsync(int id)
{
    try
    {
        return await _httpClient.GetFromJsonAsync<Spool>($"spool/{id}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error fetching spool {id}: {ex.Message}");
        return null;
    }
}
```

### Testing

While the project doesn't currently have automated tests, please manually test:
1. **UI Responsiveness**: Ensure async operations don't block the UI
2. **Error Scenarios**: Test network failures, invalid input, missing data
3. **Cross-Platform**: If possible, test on Windows, Linux, and macOS
4. **Different Cultures**: Test number input with comma/period decimal separators

## Pull Request Process

### Before Submitting
- [ ] Code builds without errors or warnings
- [ ] Code follows the guidelines above
- [ ] All features tested manually
- [ ] No hardcoded values (use configuration where appropriate)
- [ ] No commented-out code (use git history instead)

### PR Description Template
```markdown
## Description
Brief description of changes

## Type of Change
- [ ] Bug fix
- [ ] New feature
- [ ] Breaking change
- [ ] Documentation update

## Testing
Describe how you tested these changes

## Screenshots (if applicable)
Add screenshots for UI changes
```

### Review Process
1. Maintainers will review your PR
2. Address any requested changes
3. Once approved, your PR will be merged

## Reporting Bugs

### Before Reporting
- Check existing issues to avoid duplicates
- Test with the latest version
- Verify it's not a Spoolman server issue

### Bug Report Template
```markdown
**Describe the bug**
A clear description of what the bug is

**To Reproduce**
Steps to reproduce the behavior:
1. Go to '...'
2. Click on '...'
3. See error

**Expected behavior**
What you expected to happen

**Screenshots**
If applicable

**Environment:**
 - OS: [e.g. Windows 11]
 - .NET Version: [e.g. 9.0]
 - App Version: [e.g. commit hash]
 - Spoolman Version: [e.g. 0.18.0]

**Additional context**
Any other context
```

## Feature Requests

Feature requests are welcome! Please:
1. Check existing issues first
2. Provide a clear use case
3. Explain why it would be useful
4. Consider if it aligns with the project scope (Spoolman desktop client)

## Code of Conduct

### Our Standards
- Be respectful and inclusive
- Accept constructive criticism gracefully
- Focus on what's best for the community
- Show empathy towards other contributors

### Unacceptable Behavior
- Harassment or discriminatory language
- Trolling or inflammatory comments
- Publishing others' private information
- Other conduct inappropriate in a professional setting

## Questions?

Feel free to:
- Open an issue for questions
- Start a discussion in GitHub Discussions (if enabled)
- Check the project documentation

Thank you for contributing to SpoolManApp! 🎉
