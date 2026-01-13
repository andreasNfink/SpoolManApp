using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SpoolManApp.Services;

public class ConfigurationService
{
    private const string DefaultBaseUrl = "http://homeassistant.local:7912/api/v1/";
    private static readonly Lazy<ConfigurationService> _instance = new(() => new ConfigurationService());
    
    private readonly JObject? _config;

    public static ConfigurationService Instance => _instance.Value;

    private ConfigurationService()
    {
        try
        {
            var appSettingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (File.Exists(appSettingsPath))
            {
                var json = File.ReadAllText(appSettingsPath);
                _config = JObject.Parse(json);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Could not load appsettings.json: {ex.Message}");
        }
    }

    public string GetSpoolmanApiBaseUrl()
    {
        try
        {
            var baseUrl = _config?["SpoolmanApi"]?["BaseUrl"]?.ToString();
            return string.IsNullOrWhiteSpace(baseUrl) ? DefaultBaseUrl : baseUrl;
        }
        catch
        {
            return DefaultBaseUrl;
        }
    }
}
