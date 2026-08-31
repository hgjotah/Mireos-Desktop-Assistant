using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace DesktopAssistant.Actions.Handlers;

public sealed class EmptyBinHandler : IActionHandler
{
    private readonly ILogger<EmptyBinHandler> _logger;

    public IntentType HandledIntent => IntentType.EmptyRecycleBin;
    public string DisplayName => "Vaciar Papelera";

    [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint SHEmptyRecycleBin(IntPtr hwnd, string? pszRootPath, uint dwFlags);

    private const uint SHERB_NOCONFIRMATION = 0x00000001;
    private const uint SHERB_NOPROGRESSUI = 0x00000002;
    private const uint SHERB_NOSOUND = 0x00000004;

    public EmptyBinHandler(ILogger<EmptyBinHandler> logger)
    {
        _logger = logger;
    }

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(ActionValidationResult.Valid(
            "Se vaciará la papelera de reciclaje por completo.",
            requiresConfirmation: true,
            confirmMessage: "¿Estás seguro de que quieres vaciar la papelera de reciclaje?"));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        try
        {
            uint result = SHEmptyRecycleBin(IntPtr.Zero, null, SHERB_NOCONFIRMATION | SHERB_NOSOUND);
            
            if (result == 0)
            {
                return Task.FromResult(ActionExecutionResult.Succeeded("Papelera de reciclaje vaciada correctamente.", IntentType.EmptyRecycleBin));
            }
            return Task.FromResult(ActionExecutionResult.Failed($"Error al vaciar la papelera. Código: {result}", IntentType.EmptyRecycleBin));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error vaciando la papelera");
            return Task.FromResult(ActionExecutionResult.Failed(ex.Message, IntentType.EmptyRecycleBin, ex));
        }
    }

    public string GeneratePreview(AiResponse response) => "Vaciando papelera de reciclaje...";
}
