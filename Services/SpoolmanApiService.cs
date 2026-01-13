using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using SpoolManApp.Models;

namespace SpoolManApp.Services;

public class SpoolmanApiService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;

    public SpoolmanApiService()
    {
        _baseUrl = ConfigurationService.Instance.GetSpoolmanApiBaseUrl();
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(_baseUrl),
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    public SpoolmanApiService(HttpClient httpClient)
    {
        _baseUrl = ConfigurationService.Instance.GetSpoolmanApiBaseUrl();
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(_baseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    // Health check
    public async Task<bool> CheckHealthAsync()
    {
        try
        {
            var response = await _httpClient.GetFromJsonAsync<Dictionary<string, string>>("health");
            return response != null && response.ContainsKey("status") && response["status"] == "healthy";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Health check failed: {ex.Message}");
            return false;
        }
    }

    // Get all spools
    public async Task<List<Spool>> GetSpoolsAsync(bool allowArchived = false)
    {
        try
        {
            var url = $"spool?allow_archived={allowArchived.ToString().ToLower()}";
            var spools = await _httpClient.GetFromJsonAsync<List<Spool>>(url);
            return spools ?? new List<Spool>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching spools: {ex.Message}");
            throw;
        }
    }

    // Get spool by ID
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

    // Get all filaments
    public async Task<List<Filament>> GetFilamentsAsync()
    {
        try
        {
            var filaments = await _httpClient.GetFromJsonAsync<List<Filament>>("filament");
            return filaments ?? new List<Filament>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching filaments: {ex.Message}");
            return new List<Filament>();
        }
    }

    // Get filament by ID
    public async Task<Filament?> GetFilamentByIdAsync(int id)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<Filament>($"filament/{id}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching filament {id}: {ex.Message}");
            return null;
        }
    }

    // Get all vendors
    public async Task<List<Vendor>> GetVendorsAsync()
    {
        try
        {
            var vendors = await _httpClient.GetFromJsonAsync<List<Vendor>>("vendor");
            return vendors ?? new List<Vendor>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching vendors: {ex.Message}");
            return new List<Vendor>();
        }
    }

    // Get vendor by ID
    public async Task<Vendor?> GetVendorByIdAsync(int id)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<Vendor>($"vendor/{id}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching vendor {id}: {ex.Message}");
            return null;
        }
    }

    // Get all materials
    public async Task<List<string>> GetMaterialsAsync()
    {
        try
        {
            var materials = await _httpClient.GetFromJsonAsync<List<string>>("material");
            return materials ?? new List<string>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching materials: {ex.Message}");
            return new List<string>();
        }
    }

    // Get all locations
    public async Task<List<string>> GetLocationsAsync()
    {
        try
        {
            var locations = await _httpClient.GetFromJsonAsync<List<string>>("location");
            return locations ?? new List<string>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching locations: {ex.Message}");
            return new List<string>();
        }
    }

    // --- CRUD: Vendors ---
    public async Task<Vendor?> CreateVendorAsync(VendorUpsertDto vendor)
    {
        var response = await _httpClient.PostAsJsonAsync("vendor", vendor);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Vendor>();
    }

    public async Task<Vendor?> UpdateVendorAsync(int id, VendorUpsertDto vendor)
    {
        var response = await _httpClient.PatchAsJsonAsync($"vendor/{id}", vendor);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Vendor>();
    }

    public async Task DeleteVendorAsync(int id)
    {
        var response = await _httpClient.DeleteAsync($"vendor/{id}");
        response.EnsureSuccessStatusCode();
    }

    // --- CRUD: Filaments ---
    public async Task<Filament?> CreateFilamentAsync(FilamentUpsertDto filament)
    {
        var response = await _httpClient.PostAsJsonAsync("filament", filament);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Filament>();
    }

    public async Task<Filament?> UpdateFilamentAsync(int id, FilamentUpsertDto filament)
    {
        var response = await _httpClient.PatchAsJsonAsync($"filament/{id}", filament);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Filament>();
    }

    public async Task DeleteFilamentAsync(int id)
    {
        var response = await _httpClient.DeleteAsync($"filament/{id}");
        response.EnsureSuccessStatusCode();
    }

    // --- CRUD: Spools ---
    public async Task<Spool?> CreateSpoolAsync(SpoolUpsertDto spool)
    {
        var response = await _httpClient.PostAsJsonAsync("spool", spool);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Spool>();
    }

    public async Task<Spool?> UpdateSpoolAsync(int id, SpoolUpsertDto spool)
    {
        var response = await _httpClient.PatchAsJsonAsync($"spool/{id}", spool);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Spool>();
    }

    public async Task DeleteSpoolAsync(int id)
    {
        var response = await _httpClient.DeleteAsync($"spool/{id}");
        response.EnsureSuccessStatusCode();
    }
}
