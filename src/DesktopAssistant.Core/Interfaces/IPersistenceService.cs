namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Persists and loads application state between sessions.
/// </summary>
public interface IPersistenceService
{
    Task SaveStateAsync<T>(string key, T data) where T : class;
    Task<T?> LoadStateAsync<T>(string key) where T : class;
    Task<bool> ExistsAsync(string key);
}
