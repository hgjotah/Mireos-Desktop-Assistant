namespace DesktopAssistant.Proactive;

/// <summary>
/// Tracks recent suggestions to prevent spamming the user.
/// </summary>
public sealed class SuggestionMemory
{
    private readonly Dictionary<string, DateTime> _recentSuggestions = new();
    private readonly TimeSpan _cooldown;

    public SuggestionMemory(TimeSpan cooldown)
    {
        _cooldown = cooldown;
    }

    public bool CanSuggest(string ruleId)
    {
        if (_recentSuggestions.TryGetValue(ruleId, out var lastTime))
        {
            return DateTime.Now - lastTime > _cooldown;
        }
        return true;
    }

    public void RecordSuggestion(string ruleId)
    {
        _recentSuggestions[ruleId] = DateTime.Now;
    }

    public void Clear()
    {
        _recentSuggestions.Clear();
    }
}
