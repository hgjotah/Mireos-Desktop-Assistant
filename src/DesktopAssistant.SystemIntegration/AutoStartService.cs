using DesktopAssistant.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace DesktopAssistant.SystemIntegration;

/// <summary>
/// Manages auto-start with Windows via the HKCU Run registry key.
/// </summary>
public sealed class AutoStartService : IAutoStartService
{
    private const string RegistryKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "Mireos";
    private readonly ILogger<AutoStartService> _logger;

    public AutoStartService(ILogger<AutoStartService> logger)
    {
        _logger = logger;
    }

    public bool IsAutoStartEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryKeyPath, false);
            var value = key?.GetValue(AppName);
            return value is not null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al comprobar estado de auto-start");
            return false;
        }
    }

    public void EnableAutoStart()
    {
        try
        {
            var exePath = Environment.ProcessPath ?? System.Reflection.Assembly.GetEntryAssembly()?.Location;
            if (string.IsNullOrEmpty(exePath))
            {
                _logger.LogError("No se pudo determinar la ruta del ejecutable");
                return;
            }

            using var key = Registry.CurrentUser.OpenSubKey(RegistryKeyPath, true);
            key?.SetValue(AppName, $"\"{exePath}\"");
            _logger.LogInformation("Auto-start habilitado: {Path}", exePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al habilitar auto-start");
        }
    }

    public void DisableAutoStart()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryKeyPath, true);
            if (key?.GetValue(AppName) is not null)
            {
                key.DeleteValue(AppName, false);
                _logger.LogInformation("Auto-start deshabilitado");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al deshabilitar auto-start");
        }
    }
}
