namespace DesktopAssistant.Shared.Helpers;

/// <summary>
/// File type detection by extension.
/// </summary>
public static class FileExtensions
{
    public static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tiff", ".tif",
        ".webp", ".heic", ".heif", ".raw", ".cr2", ".nef", ".arw",
        ".dng", ".svg", ".ico"
    };

    public static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm",
        ".m4v", ".mpg", ".mpeg", ".3gp"
    };

    public static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".txt", ".rtf", ".odt", ".ods", ".odp", ".csv"
    };

    public static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".wav", ".flac", ".aac", ".ogg", ".m4a", ".wma"
    };

    public static readonly HashSet<string> ArchiveExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".zip", ".rar", ".7z", ".tar", ".gz", ".bz2"
    };

    public static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".msi", ".msix", ".bat", ".cmd"
    };

    public static readonly HashSet<string> ScreenshotPatterns = new(StringComparer.OrdinalIgnoreCase)
    {
        "screenshot", "captura", "screen", "snip", "capture"
    };

    public static bool IsImage(string path) =>
        ImageExtensions.Contains(Path.GetExtension(path));

    public static bool IsVideo(string path) =>
        VideoExtensions.Contains(Path.GetExtension(path));

    public static bool IsDocument(string path) =>
        DocumentExtensions.Contains(Path.GetExtension(path));

    public static string GetCategoryFolderName(string path)
    {
        var extension = Path.GetExtension(path);
        if (ImageExtensions.Contains(extension)) return "Imágenes";
        if (VideoExtensions.Contains(extension)) return "Vídeos";
        if (DocumentExtensions.Contains(extension)) return "Documentos";
        if (AudioExtensions.Contains(extension)) return "Audio";
        if (ArchiveExtensions.Contains(extension)) return "Comprimidos";
        if (ExecutableExtensions.Contains(extension)) return "Instaladores";
        return "Otros";
    }

    public static bool IsLikelyScreenshot(string path)
    {
        var fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
        return IsImage(path) && ScreenshotPatterns.Any(p => fileName.Contains(p));
    }
}
