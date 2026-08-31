using DesktopAssistant.Core.Enums;

namespace DesktopAssistant.Avatar;

/// <summary>
/// State machine for the avatar with valid transitions and timed auto-return to Idle.
/// </summary>
public sealed class AvatarStateMachine
{
    private AvatarState _currentState = AvatarState.Idle;
    private readonly object _lock = new();

    public AvatarState CurrentState
    {
        get { lock (_lock) return _currentState; }
    }

    public event EventHandler<AvatarState>? StateChanged;

    /// <summary>
    /// Valid transitions from each state.
    /// </summary>
    private static readonly Dictionary<AvatarState, HashSet<AvatarState>> ValidTransitions = new()
    {
        [AvatarState.Idle] = new() { AvatarState.Thinking, AvatarState.Walking, AvatarState.Jumping, AvatarState.Interacting, AvatarState.Eating, AvatarState.Happy, AvatarState.Alert },
        [AvatarState.Thinking] = new() { AvatarState.Idle, AvatarState.Walking, AvatarState.Happy, AvatarState.Alert, AvatarState.Interacting },
        [AvatarState.Walking] = new() { AvatarState.Idle, AvatarState.Jumping, AvatarState.Interacting, AvatarState.Eating, AvatarState.Alert },
        [AvatarState.Jumping] = new() { AvatarState.Idle, AvatarState.Walking, AvatarState.Happy },
        [AvatarState.Interacting] = new() { AvatarState.Idle, AvatarState.Happy, AvatarState.Walking, AvatarState.Eating },
        [AvatarState.Eating] = new() { AvatarState.Idle, AvatarState.Happy },
        [AvatarState.Happy] = new() { AvatarState.Idle, AvatarState.Walking, AvatarState.Thinking },
        [AvatarState.Alert] = new() { AvatarState.Idle, AvatarState.Thinking, AvatarState.Walking, AvatarState.Interacting },
    };

    public bool CanTransitionTo(AvatarState newState)
    {
        lock (_lock)
        {
            if (_currentState == newState) return false;
            return ValidTransitions.TryGetValue(_currentState, out var valid) && valid.Contains(newState);
        }
    }

    public bool TransitionTo(AvatarState newState)
    {
        lock (_lock)
        {
            // Always allow transition to Idle (reset)
            if (newState == AvatarState.Idle || CanTransitionTo(newState))
            {
                var oldState = _currentState;
                _currentState = newState;
                StateChanged?.Invoke(this, newState);
                return true;
            }
            return false;
        }
    }

    public void ForceState(AvatarState state)
    {
        lock (_lock)
        {
            _currentState = state;
            StateChanged?.Invoke(this, state);
        }
    }
}
