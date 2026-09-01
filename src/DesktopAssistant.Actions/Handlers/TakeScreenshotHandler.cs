using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;

namespace DesktopAssistant.Actions.Handlers;

public sealed class TakeScreenshotHandler : IActionHandler
{
    private readonly ILogger<TakeScreenshotHandler> _logger;
    private readonly ISystemPathService _pathService;

    public IntentType HandledIntent => IntentType.TakeScreenshot;
    public string DisplayName => "Captura de Pantalla";

    public TakeScreenshotHandler(ILogger<TakeScreenshotHandler> logger, ISystemPathService pathService)
    {
        _logger = logger;
        _pathService = pathService;
    }

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(ActionValidationResult.Valid("Se tomará una captura de toda la pantalla.", false));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        try
        {
            var screenX = (int)SystemParameters.VirtualScreenLeft;
            var screenY = (int)SystemParameters.VirtualScreenTop;
            var screenWidth = (int)SystemParameters.VirtualScreenWidth;
            var screenHeight = (int)SystemParameters.VirtualScreenHeight;

            using var bitmap = new Bitmap(screenWidth, screenHeight);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.CopyFromScreen(screenX, screenY, 0, 0, bitmap.Size);
            }

            var picturesDir = _pathService.GetPicturesPath();
            Directory.CreateDirectory(picturesDir);
            var fileName = $"Mireos_Screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            var filePath = Path.Combine(picturesDir, fileName);

            bitmap.Save(filePath, ImageFormat.Png);

            return Task.FromResult(ActionExecutionResult.Succeeded($"Captura guardada en: {filePath}", IntentType.TakeScreenshot));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error tomando captura");
            return Task.FromResult(ActionExecutionResult.Failed(ex.Message, IntentType.TakeScreenshot, ex));
        }
    }

    public string GeneratePreview(AiResponse response) => "Tomando captura de pantalla...";
}
