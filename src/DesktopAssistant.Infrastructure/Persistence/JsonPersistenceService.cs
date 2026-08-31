using System.Text.Json;
using DesktopAssistant.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.Infrastructure.Persistence;

/// <summary>
/// JSON file-based persistence for application state.
/// Stores data in %LOCALAPPDATA%/Mireos/
/// </summary>
public sealed class JsonPersistenceService : IPersistenceService
{
    private readonly string _basePath;
    private readonly ILogger<JsonPersistenceService> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public JsonPersistenceService(ILogger<JsonPersistenceService> logger)
    {
        _logger = logger;
        _basePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Mireos");

        if (!Directory.Exists(_basePath))
        {
            Directory.CreateDirectory(_basePath);
        }
    }

    public async Task SaveStateAsync<T>(string key, T data) where T : class
    {
        var filePath = GetFilePath(key);
        await _lock.WaitAsync();
        try
        {
            var json = JsonSerializer.Serialize(data, Options);
            await File.WriteAllTextAsync(filePath, json);
            _logger.LogDebug("Estado guardado: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error guardando estado: {Key}", key);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<T?> LoadStateAsync<T>(string key) where T : class
    {
        var filePath = GetFilePath(key);
        if (!File.Exists(filePath))
            return null;

        await _lock.WaitAsync();
        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<T>(json, Options);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cargando estado: {Key}", key);
            return null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public Task<bool> ExistsAsync(string key)
    {
        return Task.FromResult(File.Exists(GetFilePath(key)));
    }

    private string GetFilePath(string key)
    {
        // Sanitize key for filename
        var safeName = string.Join("_", key.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(_basePath, $"{safeName}.json");
    }
}
