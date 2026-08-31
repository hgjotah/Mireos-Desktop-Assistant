using DesktopAssistant.Core.Enums;

namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Registry of all available action handlers.
/// </summary>
public interface IActionRegistry
{
    void Register(IActionHandler handler);
    IActionHandler? GetHandler(IntentType intent);
    bool HasHandler(IntentType intent);
    IReadOnlyList<IActionHandler> GetAllHandlers();
}
