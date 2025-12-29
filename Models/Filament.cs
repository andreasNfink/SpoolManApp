using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SpoolManApp.Models;

public class Filament
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("registered")]
    public string? Registered { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("vendor")]
    public Vendor? Vendor { get; set; }

    [JsonPropertyName("material")]
    public string? Material { get; set; }

    [JsonPropertyName("price")]
    public double? Price { get; set; }

    [JsonPropertyName("density")]
    public double Density { get; set; }

    [JsonPropertyName("diameter")]
    public double Diameter { get; set; }

    [JsonPropertyName("weight")]
    public double? Weight { get; set; }

    [JsonPropertyName("spool_weight")]
    public double? SpoolWeight { get; set; }

    [JsonPropertyName("article_number")]
    public string? ArticleNumber { get; set; }

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }

    [JsonPropertyName("settings_extruder_temp")]
    public int? SettingsExtruderTemp { get; set; }

    [JsonPropertyName("settings_bed_temp")]
    public int? SettingsBedTemp { get; set; }

    [JsonPropertyName("color_hex")]
    public string? ColorHex { get; set; }

    [JsonPropertyName("multi_color_hexes")]
    public string? MultiColorHexes { get; set; }

    [JsonPropertyName("multi_color_direction")]
    public string? MultiColorDirection { get; set; }

    [JsonPropertyName("external_id")]
    public string? ExternalId { get; set; }

    [JsonPropertyName("extra")]
    public Dictionary<string, object>? Extra { get; set; }
}
