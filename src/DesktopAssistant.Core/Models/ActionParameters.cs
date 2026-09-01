using System.Text.Json.Serialization;
using DesktopAssistant.Core.Enums;

namespace DesktopAssistant.Core.Models;

/// <summary>
/// Parameters for an operational action.
/// </summary>
public sealed class ActionParameters
{
    [JsonPropertyName("destination_path")]
    public string? DestinationPath { get; set; }

    [JsonPropertyName("criteria")]
    public string? Criteria { get; set; }

    [JsonPropertyName("scope")]
    public string? Scope { get; set; }

    [JsonPropertyName("organize_strategy")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public OrganizeStrategy OrganizeStrategy { get; set; } = OrganizeStrategy.YearMonth;

    [JsonPropertyName("app_name")]
    public string? AppName { get; set; }

    [JsonPropertyName("query")]
    public string? Query { get; set; }

    [JsonPropertyName("volume_level")]
    public int? VolumeLevel { get; set; }

    [JsonPropertyName("media_action")]
    public string? MediaAction { get; set; } // play, pause, next, prev

    [JsonPropertyName("power_action")]
    public string? PowerAction { get; set; } // shutdown, restart, sleep
}
