using System.Diagnostics;
using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.Actions.Handlers;

public class OpenAppHandler : IActionHandler
{
    private readonly IAvatarController _avatarController;
    private readonly ILogger<OpenAppHandler> _logger;

    public OpenAppHandler(IAvatarController avatarController, ILogger<OpenAppHandler> logger)
    {
        _avatarController = avatarController;
        _logger = logger;
    }

    public IntentType HandledIntent => IntentType.OpenApp;
    public string DisplayName => "Abrir Aplicación";

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var appName = response.Parameters?.AppName;
        if (string.IsNullOrWhiteSpace(appName))
        {
            return Task.FromResult(ActionValidationResult.Invalid("No se especificó la aplicación a abrir."));
        }

        return Task.FromResult(ActionValidationResult.Valid(
            $"Se abrirá la aplicación: {appName}",
            requiresConfirmation: false));
    }

    public async Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var appName = response.Parameters?.AppName?.ToLowerInvariant();
        if (string.IsNullOrEmpty(appName))
        {
            return ActionExecutionResult.Failed("No se especificó la aplicación a abrir.", IntentType.OpenApp);
        }

        try
        {
            string executablePath = "";
            
            if (appName.Contains("google") || appName.Contains("chrome"))
                executablePath = "chrome.exe";
            else if (appName.Contains("edge"))
                executablePath = "msedge.exe";
            else if (appName.Contains("notepad") || appName.Contains("bloc"))
                executablePath = "notepad.exe";
            else if (appName.Contains("calc"))
                executablePath = "calc.exe";
            else if (appName.Contains("word"))
                executablePath = "winword.exe";
            else if (appName.Contains("excel"))
                executablePath = "excel.exe";
            else if (appName.Contains("drive"))
                executablePath = "explorer.exe";
            else
                executablePath = appName;

            // Animate avatar to "click" open
            _avatarController.MoveToScreenPosition(0.5, 0.98); // Move to bottom center (near start menu)
            await Task.Delay(500, cancellationToken); // Wait a bit for movement to start
            _avatarController.PlayReaction(AvatarState.Interacting, 1500);
            await Task.Delay(400, cancellationToken);

            Process.Start(new ProcessStartInfo
            {
                FileName = executablePath,
                UseShellExecute = true
            });

            return ActionExecutionResult.Succeeded($"Aplicación {appName} abierta con éxito.", IntentType.OpenApp);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al abrir app {AppName}", appName);
            return ActionExecutionResult.Failed($"No pude abrir '{appName}'. Error: {ex.Message}", IntentType.OpenApp, ex);
        }
    }

    public string GeneratePreview(AiResponse response)
    {
        return $"Abriendo aplicación: {response.Parameters?.AppName ?? "?"}";
    }
}
