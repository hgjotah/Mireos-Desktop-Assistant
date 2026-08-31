namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Provides access to well-known system paths.
/// </summary>
public interface ISystemPathService
{
    string GetDesktopPath();
    string GetDownloadsPath();
    string GetPicturesPath();
    string GetDocumentsPath();
    string GetAppDataPath();
    string GetMireosDataPath();
    IReadOnlyList<string> GetObservedPaths();
}
