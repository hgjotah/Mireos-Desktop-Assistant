using System.Text.RegularExpressions;

namespace DesktopAssistant.Shared.Helpers;

/// <summary>
/// Utilities for safe path validation and normalization.
/// Detects dangerous or sensitive system paths.
/// </summary>
public static class PathHelper
{
    private static readonly HashSet<string> SensitiveDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        Environment.GetFolderPath(Environment.SpecialFolder.System),
        Environment.GetFolderPath(Environment.SpecialFolder.SystemX86),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86),
        @"C:\Windows",
        @"C:\Windows\System32",
        @"C:\Program Files",
        @"C:\Program Files (x86)",
        @"C:\ProgramData",
    };

    private static readonly HashSet<string> SensitiveFilePatterns = new(StringComparer.OrdinalIgnoreCase)
    {
        "ntoskrnl.exe", "hal.dll", "ntdll.dll", "kernel32.dll",
        "boot.ini", "bootmgr", "pagefile.sys", "hiberfil.sys",
        "swapfile.sys", "desktop.ini"
    };

    /// <summary>
    /// Validates that a path is safe to operate on.
    /// </summary>
    public static (bool IsSafe, string Reason) ValidatePathSafety(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return (false, "La ruta está vacía.");

        try
        {
            var fullPath = Path.GetFullPath(path);

            // Check for path traversal
            if (path.Contains(".."))
            {
                var normalized = Path.GetFullPath(path);
                if (!normalized.Equals(fullPath, StringComparison.OrdinalIgnoreCase))
                    return (false, "Ruta con traversal sospechoso detectado.");
            }

            // Check sensitive directories
            foreach (var sensitiveDir in SensitiveDirectories)
            {
                if (string.IsNullOrEmpty(sensitiveDir)) continue;
                if (fullPath.StartsWith(sensitiveDir, StringComparison.OrdinalIgnoreCase) &&
                    (fullPath.Length == sensitiveDir.Length || fullPath[sensitiveDir.Length] == Path.DirectorySeparatorChar))
                {
                    return (false, $"Operación bloqueada: la ruta pertenece a una ubicación del sistema protegida ({sensitiveDir}).");
                }
            }

            // Check sensitive file names
            var fileName = Path.GetFileName(fullPath);
            if (SensitiveFilePatterns.Contains(fileName))
                return (false, $"Operación bloqueada: '{fileName}' es un archivo crítico del sistema.");

            // Check for invalid characters
            if (fullPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                return (false, "La ruta contiene caracteres inválidos.");

            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            return (false, $"Error al validar la ruta: {ex.Message}");
        }
    }

    /// <summary>
    /// Normalizes a path to its full, absolute representation.
    /// </summary>
    public static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        try
        {
            return Path.GetFullPath(path.Trim().Trim('"'));
        }
        catch
        {
            return path.Trim();
        }
    }

    /// <summary>
    /// Generates a unique file name to avoid conflicts at the target path.
    /// </summary>
    public static string GetUniqueFileName(string targetPath)
    {
        if (!File.Exists(targetPath))
            return targetPath;

        var directory = Path.GetDirectoryName(targetPath) ?? string.Empty;
        var nameWithoutExt = Path.GetFileNameWithoutExtension(targetPath);
        var extension = Path.GetExtension(targetPath);
        int counter = 1;

        string newPath;
        do
        {
            newPath = Path.Combine(directory, $"{nameWithoutExt} ({counter}){extension}");
            counter++;
        } while (File.Exists(newPath));

        return newPath;
    }

    public static string GetUniqueDirectoryName(string targetPath)
    {
        if (!Directory.Exists(targetPath) && !File.Exists(targetPath))
            return targetPath;

        var parent = Path.GetDirectoryName(targetPath) ?? string.Empty;
        var name = Path.GetFileName(targetPath);
        var counter = 1;
        string candidate;
        do
        {
            candidate = Path.Combine(parent, $"{name} ({counter++})");
        } while (Directory.Exists(candidate) || File.Exists(candidate));

        return candidate;
    }

    /// <summary>
    /// Checks whether two paths refer to the same location.
    /// </summary>
    public static bool ArePathsEqual(string path1, string path2)
    {
        try
        {
            return string.Equals(
                Path.GetFullPath(path1),
                Path.GetFullPath(path2),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}
