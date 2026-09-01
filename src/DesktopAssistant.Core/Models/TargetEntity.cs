using System.Text.Json.Serialization;
using DesktopAssistant.Core.Enums;

namespace DesktopAssistant.Core.Models;

/// <summary>
/// Represents a target file, folder, or collection that an action operates on.
/// </summary>
public sealed class TargetEntity
{
    [JsonPropertyName("type")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EntityType Type { get; set; } = EntityType.Unknown;

    [JsonPropertyName("path")]
    public string? Path { get; set; }

    [JsonPropertyName("display_name")]
    public string? DisplayName { get; set; }

    [JsonPropertyName("resolution_status")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ResolutionStatus ResolutionStatus { get; set; } = ResolutionStatus.Missing;
}
