using System.IO;
using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.SystemIntegration;

/// <summary>
/// Provides access to well-known Windows folders.
/// </summary>
public sealed class SystemPathService : ISystemPathService
{
    private readonly ProactiveSettings _proactiveSettings;
    private readonly ILogger<SystemPathService> _logger;

    public SystemPathService(IOptions<ProactiveSettings> proactiveSettings, ILogger<SystemPathService> logger)
    {
        _proactiveSettings = proactiveSettings.Value;
        _logger = logger;
    }

    public string GetDesktopPath() =>
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    public string GetDownloadsPath()
    {
        // Windows doesn't have a SpecialFolder for Downloads, use KnownFolder
        var downloads = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");
        return Directory.Exists(downloads)
            ? downloads
            : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    }

    public string GetPicturesPath() =>
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

    public string GetDocumentsPath() =>
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    public string GetAppDataPath() =>
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    public string GetMireosDataPath()
    {
        var path = Path.Combine(GetAppDataPath(), "Mireos");
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }
        return path;
    }

    public IReadOnlyList<string> GetObservedPaths()
    {
        var paths = new List<string>
        {
            GetDesktopPath(),
            GetDownloadsPath(),
            GetPicturesPath()
        };

        foreach (var extra in _proactiveSettings.AdditionalObservedPaths)
        {
            if (Directory.Exists(extra))
                paths.Add(extra);
        }

        return paths.AsReadOnly();
    }
}
