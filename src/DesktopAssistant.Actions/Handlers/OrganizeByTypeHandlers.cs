using System.IO;
using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.Actions.Handlers;

public sealed class OrganizeDownloadsHandler : OrganizeByTypeHandlerBase
{
    public OrganizeDownloadsHandler(
        ISecurityValidator security,
        ISystemPathService paths,
        ILogger<OrganizeDownloadsHandler> logger)
        : base(security, paths, logger)
    {
    }

    public override IntentType HandledIntent => IntentType.OrganizeDownloads;
    public override string DisplayName => "Organizar Descargas por tipo";
    protected override string DefaultPath => Paths.GetDownloadsPath();
}

public sealed class CleanDesktopByTypeHandler : OrganizeByTypeHandlerBase
{
    public CleanDesktopByTypeHandler(
        ISecurityValidator security,
        ISystemPathService paths,
        ILogger<CleanDesktopByTypeHandler> logger)
        : base(security, paths, logger)
    {
    }

    public override IntentType HandledIntent => IntentType.CleanDesktopByType;
    public override string DisplayName => "Organizar Escritorio por tipo";
    protected override string DefaultPath => Paths.GetDesktopPath();
}

public abstract class OrganizeByTypeHandlerBase : IActionHandler
{
    private readonly ISecurityValidator _security;
    private readonly ILogger _logger;

    protected OrganizeByTypeHandlerBase(
        ISecurityValidator security,
        ISystemPathService paths,
        ILogger logger)
    {
        _security = security;
        Paths = paths;
        _logger = logger;
    }

    protected ISystemPathService Paths { get; }
    protected abstract string DefaultPath { get; }
    public abstract IntentType HandledIntent { get; }
    public abstract string DisplayName { get; }

    public Task<ActionValidationResult> ValidateAsync(
        AiResponse response,
        CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(response);
        var (isSafe, reason) = _security.ValidatePath(path);
        if (!isSafe)
            return Task.FromResult(ActionValidationResult.Invalid(reason));

        if (!Directory.Exists(path))
            return Task.FromResult(ActionValidationResult.Invalid($"La carpeta no existe: {path}"));

        var files = GetOrganizableFiles(path).ToList();
        if (files.Count == 0)
            return Task.FromResult(ActionValidationResult.Invalid("No hay archivos sueltos que organizar en esa carpeta."));

        return Task.FromResult(ActionValidationResult.Valid(
            $"Se organizarán {files.Count} archivos de '{path}' en carpetas por tipo.",
            requiresConfirmation: true,
            confirmMessage: $"Se moverán {files.Count} archivos de '{Path.GetFileName(path)}' a carpetas por tipo. ¿Confirmas?"));
    }

    public Task<ActionExecutionResult> ExecuteAsync(
        AiResponse response,
        CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(response);
        var moved = 0;
        var errors = 0;
        var destinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in GetOrganizableFiles(path).ToList())
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var category = FileExtensions.GetCategoryFolderName(file);
                var destinationDirectory = Path.Combine(path, category);
                Directory.CreateDirectory(destinationDirectory);
                destinations.Add(destinationDirectory);

                var destination = PathHelper.GetUniqueFileName(
                    Path.Combine(destinationDirectory, Path.GetFileName(file)));
                File.Move(file, destination);
                moved++;
            }
            catch (Exception ex)
            {
                errors++;
                _logger.LogWarning(ex, "No se pudo organizar {Path}", file);
            }
        }

        if (moved == 0 && errors > 0)
            return Task.FromResult(ActionExecutionResult.Failed(
                "No se pudo mover ningún archivo.", HandledIntent));

        var message = $"Organización completada: {moved} archivos movidos a {destinations.Count} carpetas.";
        if (errors > 0)
            message += $" {errors} archivos no pudieron moverse.";

        return Task.FromResult(new ActionExecutionResult
        {
            Success = true,
            Message = message,
            DetailedSummary = message,
            ActionType = HandledIntent,
            AffectedItemCount = moved,
            SuggestedAvatarReaction = AvatarState.Happy
        });
    }

    public string GeneratePreview(AiResponse response) =>
        $"Organizar por tipo los archivos de '{ResolvePath(response)}'";

    private string ResolvePath(AiResponse response)
    {
        var supplied = response.TargetEntities
            .FirstOrDefault(entity => !string.IsNullOrWhiteSpace(entity.Path))?.Path;

        if (string.IsNullOrWhiteSpace(supplied))
            return DefaultPath;

        var alias = supplied.Trim().Trim('"');
        if (alias.Equals("descargas", StringComparison.OrdinalIgnoreCase) ||
            alias.Equals("downloads", StringComparison.OrdinalIgnoreCase) ||
            alias.Equals("escritorio", StringComparison.OrdinalIgnoreCase) ||
            alias.Equals("desktop", StringComparison.OrdinalIgnoreCase))
            return DefaultPath;

        return PathHelper.NormalizePath(alias);
    }

    private static IEnumerable<string> GetOrganizableFiles(string path)
    {
        return Directory.EnumerateFiles(path, "*", SearchOption.TopDirectoryOnly)
            .Where(file =>
            {
                var attributes = File.GetAttributes(file);
                return !attributes.HasFlag(FileAttributes.Hidden) &&
                       !attributes.HasFlag(FileAttributes.System) &&
                       !Path.GetFileName(file).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase);
            });
    }
}
