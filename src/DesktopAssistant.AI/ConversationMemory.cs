namespace DesktopAssistant.AI;

/// <summary>
/// Maintains a sliding window of recent conversation messages
/// for context in AI requests.
/// </summary>
public sealed class ConversationMemory
{
    private readonly List<OpenRouterMessage> _messages = new();
    private readonly int _maxMessages;

    public ConversationMemory(int maxMessages = 20)
    {
        _maxMessages = maxMessages;
    }

    public IReadOnlyList<OpenRouterMessage> Messages => _messages.AsReadOnly();

    public void AddUserMessage(string content)
    {
        _messages.Add(OpenRouterMessage.User(content));
        TrimIfNeeded();
    }

    public void AddAssistantMessage(string content)
    {
        _messages.Add(OpenRouterMessage.Assistant(content));
        TrimIfNeeded();
    }

    public void AddSystemMessage(string content)
    {
        _messages.Add(OpenRouterMessage.System(content));
        TrimIfNeeded();
    }

    public void Clear()
    {
        _messages.Clear();
    }

    private void TrimIfNeeded()
    {
        while (_messages.Count > _maxMessages)
        {
            _messages.RemoveAt(0);
        }
    }

    /// <summary>
    /// Builds the full message list for an API request:
    /// system prompt + conversation history + current user message.
    /// </summary>
    public List<OpenRouterMessage> BuildRequestMessages(string systemPrompt, string userMessage)
    {
        var messages = new List<OpenRouterMessage>
        {
            OpenRouterMessage.System(systemPrompt)
        };

        messages.AddRange(_messages);
        messages.Add(OpenRouterMessage.User(userMessage));

        return messages;
    }

    /// <summary>
    /// Builds messages for a proactive suggestion (no user message).
    /// </summary>
    public List<OpenRouterMessage> BuildProactiveMessages(string systemPrompt, string proactivePrompt)
    {
        var messages = new List<OpenRouterMessage>
        {
            OpenRouterMessage.System(systemPrompt),
            OpenRouterMessage.User(proactivePrompt)
        };

        return messages;
    }
}
