using System.Text.Json.Serialization;

namespace SpoolManApp.Models;

public sealed class VendorUpsertDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }

    [JsonPropertyName("empty_spool_weight")]
    public double? EmptySpoolWeight { get; set; }

    [JsonPropertyName("external_id")]
    public string? ExternalId { get; set; }
}

public sealed class FilamentUpsertDto
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("vendor_id")]
    public int? VendorId { get; set; }

    [JsonPropertyName("material")]
    public string? Material { get; set; }

    [JsonPropertyName("price")]
    public double? Price { get; set; }

    [JsonPropertyName("density")]
    public double? Density { get; set; }

    [JsonPropertyName("diameter")]
    public double? Diameter { get; set; }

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
}

public sealed class SpoolUpsertDto
{
    [JsonPropertyName("filament_id")]
    public int? FilamentId { get; set; }

    [JsonPropertyName("price")]
    public double? Price { get; set; }

    [JsonPropertyName("remaining_weight")]
    public double? RemainingWeight { get; set; }

    [JsonPropertyName("initial_weight")]
    public double? InitialWeight { get; set; }

    [JsonPropertyName("spool_weight")]
    public double? SpoolWeight { get; set; }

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
}
