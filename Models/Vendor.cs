using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SpoolManApp.Models;

public class Vendor
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("registered")]
    public string? Registered { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("comment")]
    public string? Comment { get; set; }

    [JsonPropertyName("empty_spool_weight")]
    public double? EmptySpoolWeight { get; set; }

    [JsonPropertyName("external_id")]
    public string? ExternalId { get; set; }

    [JsonPropertyName("extra")]
    public Dictionary<string, object>? Extra { get; set; }
}
