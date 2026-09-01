using DesktopAssistant.Core.Models;

namespace DesktopAssistant.Infrastructure.Persistence;

/// <summary>
/// Serializable application state container for persistence between sessions.
/// </summary>
public sealed class AppState
{
    public List<ChatMessage> RecentMessages { get; set; } = new();
    public List<string> FavoritePaths { get; set; } = new();
    public Dictionary<string, DateTime> LastSuggestions { get; set; } = new();
    public DateTime LastStartup { get; set; }
}
