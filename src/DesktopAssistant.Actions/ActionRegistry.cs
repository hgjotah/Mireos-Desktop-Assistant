using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;

namespace DesktopAssistant.Actions;

/// <summary>
/// Registry of all available action handlers indexed by IntentType.
/// </summary>
public sealed class ActionRegistry : IActionRegistry
{
    private readonly Dictionary<IntentType, IActionHandler> _handlers = new();

    public void Register(IActionHandler handler)
    {
        _handlers[handler.HandledIntent] = handler;
    }

    public IActionHandler? GetHandler(IntentType intent)
    {
        return _handlers.GetValueOrDefault(intent);
    }

    public bool HasHandler(IntentType intent)
    {
        return _handlers.ContainsKey(intent);
    }

    public IReadOnlyList<IActionHandler> GetAllHandlers()
    {
        return _handlers.Values.ToList().AsReadOnly();
    }
}
