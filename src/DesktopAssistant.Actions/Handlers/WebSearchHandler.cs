using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Net;

namespace DesktopAssistant.Actions.Handlers;

public sealed class WebSearchHandler : IActionHandler
{
    private readonly ILogger<WebSearchHandler> _logger;

    public IntentType HandledIntent => IntentType.WebSearch;
    public string DisplayName => "Búsqueda Web";

    public WebSearchHandler(ILogger<WebSearchHandler> logger)
    {
        _logger = logger;
    }

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var query = response.Parameters?.Query;
        if (string.IsNullOrWhiteSpace(query))
        {
            return Task.FromResult(ActionValidationResult.Invalid("No se especificó qué buscar."));
        }

        return Task.FromResult(ActionValidationResult.Valid($"Buscando en Google: {query}", requiresConfirmation: false));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var query = response.Parameters?.Query;
        if (string.IsNullOrWhiteSpace(query))
        {
            return Task.FromResult(ActionExecutionResult.Failed("Búsqueda vacía.", IntentType.WebSearch));
        }

        try
        {
            string url = $"https://www.google.com/search?q={WebUtility.UrlEncode(query)}";
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });

            return Task.FromResult(ActionExecutionResult.Succeeded($"Navegador abierto con la búsqueda: {query}", IntentType.WebSearch));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en búsqueda web");
            return Task.FromResult(ActionExecutionResult.Failed(ex.Message, IntentType.WebSearch, ex));
        }
    }

    public string GeneratePreview(AiResponse response) => $"Buscando '{response.Parameters?.Query}'...";
}
