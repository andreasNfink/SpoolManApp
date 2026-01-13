using System.Collections.Generic;
using System.Text.Json.Serialization;
using SpoolManApp.Services;

namespace SpoolManApp.Models;

public class Spool
{
    private static readonly ColorClusteringService _colorService = new();

    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("registered")]
    public string? Registered { get; set; }

    [JsonPropertyName("first_used")]
    public string? FirstUsed { get; set; }

    [JsonPropertyName("last_used")]
    public string? LastUsed { get; set; }

    [JsonPropertyName("filament")]
    public Filament? Filament { get; set; }

    [JsonPropertyName("price")]
    public double? Price { get; set; }

    [JsonPropertyName("remaining_weight")]
    public double? RemainingWeight { get; set; }

    [JsonPropertyName("initial_weight")]
    public double? InitialWeight { get; set; }

    [JsonPropertyName("spool_weight")]
    public double? SpoolWeight { get; set; }

    [JsonPropertyName("used_weight")]
    public double? UsedWeight { get; set; }

    [JsonPropertyName("remaining_length")]
    public double? RemainingLength { get; set; }

    [JsonPropertyName("used_length")]
    public double? UsedLength { get; set; }

    [JsonPropertyName("location")]
    public string? Location { get; set; }

    [JsonPropertyName("lot_nr")]
    public string? LotNr { get; set; }

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }

    [JsonPropertyName("archived")]
    public bool Archived { get; set; }

    [JsonPropertyName("extra")]
    public Dictionary<string, object>? Extra { get; set; }

    // Computed property for color name (for sorting)
    [JsonIgnore]
    public string ColorName => Filament?.ColorHex != null 
        ? _colorService.GetColorName(Filament.ColorHex) 
        : "Unknown";
}
