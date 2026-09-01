using System.Text.Json.Serialization;
using DesktopAssistant.Core.Enums;

namespace DesktopAssistant.Core.Models;

/// <summary>
/// Represents the structured response from the AI.
/// This is the core contract between the AI layer and the action/orchestration layer.
/// </summary>
public sealed class AiResponse
{
    [JsonPropertyName("mode")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ResponseMode Mode { get; set; } = ResponseMode.Chat;

    [JsonPropertyName("intent")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public IntentType Intent { get; set; } = IntentType.GeneralChat;

    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }

    [JsonPropertyName("requires_confirmation")]
    public bool RequiresConfirmation { get; set; }

    [JsonPropertyName("target_entities")]
    public List<TargetEntity> TargetEntities { get; set; } = new();

    [JsonPropertyName("parameters")]
    public ActionParameters Parameters { get; set; } = new();

    [JsonPropertyName("clarification_question")]
    public string? ClarificationQuestion { get; set; }

    [JsonPropertyName("assistant_message")]
    public string AssistantMessage { get; set; } = string.Empty;

    [JsonPropertyName("avatar_reaction")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AvatarState AvatarReaction { get; set; } = AvatarState.Idle;

    [JsonPropertyName("proposed_follow_up")]
    public string? ProposedFollowUp { get; set; }

    /// <summary>
    /// Returns true if this response represents an actionable operation on the system.
    /// </summary>
    public bool IsOperational => Mode == ResponseMode.Action &&
                                  Intent != IntentType.GeneralChat &&
                                  Intent != IntentType.Unknown;

    /// <summary>
    /// Returns true if there are unresolved target entities.
    /// </summary>
    public bool HasUnresolvedEntities =>
        IntentRequiresTargetPath(Intent) &&
        (TargetEntities.Count == 0 || TargetEntities.Any(e =>
            string.IsNullOrWhiteSpace(e.Path) || e.ResolutionStatus == ResolutionStatus.Ambiguous));

    private static bool IntentRequiresTargetPath(IntentType intent) => intent switch
    {
        IntentType.DeleteFile => true,
        IntentType.MoveFile => true,
        IntentType.CreateFolder => true,
        IntentType.OrganizePhotosByDate => true,
        IntentType.DetectDuplicates => true,
        IntentType.OpenPath => true,
        _ => false
    };
}
