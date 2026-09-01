namespace DesktopAssistant.Core.Models;

/// <summary>
/// Represents a message in the chat conversation.
/// </summary>
public sealed class ChatMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Content { get; set; } = string.Empty;
    public MessageSender Sender { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public MessageType Type { get; set; } = MessageType.Normal;
    public bool IsConfirmationRequest { get; set; }
    public string? PendingActionId { get; set; }

    public static ChatMessage FromUser(string content) => new()
    {
        Content = content,
        Sender = MessageSender.User,
        Type = MessageType.Normal
    };

    public static ChatMessage FromAssistant(string content) => new()
    {
        Content = content,
        Sender = MessageSender.Assistant,
        Type = MessageType.Normal
    };

    public static ChatMessage FromSystem(string content) => new()
    {
        Content = content,
        Sender = MessageSender.System,
        Type = MessageType.SystemInfo
    };

    public static ChatMessage ConfirmationRequest(string content, string actionId) => new()
    {
        Content = content,
        Sender = MessageSender.Assistant,
        Type = MessageType.Confirmation,
        IsConfirmationRequest = true,
        PendingActionId = actionId
    };
}

public enum MessageSender
{
    User,
    Assistant,
    System
}

public enum MessageType
{
    Normal,
    Confirmation,
    ActionResult,
    ProactiveSuggestion,
    SystemInfo,
    Error
}
