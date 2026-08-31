using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Logging;
using System.IO;

namespace DesktopAssistant.Actions;

/// <summary>
/// Validates file system operations for security.
/// Blocks access to sensitive system paths and prevents dangerous operations.
/// </summary>
public sealed class SecurityValidator : ISecurityValidator
{
    private readonly ILogger<SecurityValidator> _logger;

    private static readonly HashSet<string> DestructiveActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "DeleteFile", "CleanDesktopByType", "DetectDuplicates"
    };

    public SecurityValidator(ILogger<SecurityValidator> logger)
    {
        _logger = logger;
    }

    public (bool IsSafe, string Reason) ValidatePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return (false, "La ruta está vacía.");

        return PathHelper.ValidatePathSafety(path);
    }

    public (bool IsSafe, string Reason) ValidateDeleteOperation(string path)
    {
        var (isSafe, reason) = ValidatePath(path);
        if (!isSafe) return (false, reason);

        var fullPath = PathHelper.NormalizePath(path);

        if (!File.Exists(fullPath) && !Directory.Exists(fullPath))
            return (false, $"El elemento no existe: {fullPath}");

        // Extra safety: check if path is at root of drive
        var root = Path.GetPathRoot(fullPath);
        if (string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase))
            return (false, "No se puede eliminar la raíz de una unidad.");

        // Check if it's a user profile root directory
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.Equals(fullPath, userProfile, StringComparison.OrdinalIgnoreCase))
            return (false, "No se puede eliminar el directorio de perfil del usuario.");

        _logger.LogDebug("Validación de seguridad para borrado aprobada: {Path}", fullPath);
        return (true, string.Empty);
    }

    public (bool IsSafe, string Reason) ValidateMoveOperation(string sourcePath, string destinationPath)
    {
        var sourceCheck = ValidatePath(sourcePath);
        if (!sourceCheck.IsSafe) return sourceCheck;

        var destCheck = ValidatePath(destinationPath);
        if (!destCheck.IsSafe) return (false, $"Destino inseguro: {destCheck.Reason}");

        var normalizedSource = PathHelper.NormalizePath(sourcePath);
        var normalizedDest = PathHelper.NormalizePath(destinationPath);

        if (!File.Exists(normalizedSource) && !Directory.Exists(normalizedSource))
            return (false, $"El origen no existe: {normalizedSource}");

        if (PathHelper.ArePathsEqual(normalizedSource, normalizedDest))
            return (false, "El origen y el destino son el mismo.");

        // Prevent moving a folder into itself
        if (normalizedDest.StartsWith(normalizedSource + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return (false, "No se puede mover una carpeta dentro de sí misma.");

        return (true, string.Empty);
    }

    public bool IsDestructiveAction(string actionType)
    {
        return DestructiveActions.Contains(actionType);
    }
}
