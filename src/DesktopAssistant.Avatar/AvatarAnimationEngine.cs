using System.IO;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.Avatar;

/// <summary>
/// Drives sprite frame animation via DispatcherTimer.
/// Loads sprite sheets per state and cycles through frames.
/// </summary>
public sealed class AvatarAnimationEngine
{
    private readonly Dictionary<AvatarState, SpriteSheet> _sprites = new();
    private readonly AvatarStateMachine _stateMachine;
    private readonly ILogger<AvatarAnimationEngine> _logger;
    private readonly DispatcherTimer _timer;
    private readonly int _frameWidth;
    private readonly int _frameHeight;
    private int _currentFrame;
    private int _tickDivider;
    private AvatarState _currentAnimState = AvatarState.Idle;

    public event EventHandler<BitmapSource>? FrameChanged;

    public AvatarAnimationEngine(
        AvatarStateMachine stateMachine,
        IOptions<AvatarSettings> settings,
        ILogger<AvatarAnimationEngine> logger)
    {
        _stateMachine = stateMachine;
        _logger = logger;
        _frameWidth = settings.Value.FrameWidth;
        _frameHeight = settings.Value.FrameHeight;

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1000.0 / settings.Value.AnimationFps)
        };
        _timer.Tick += OnTick;

        _stateMachine.StateChanged += OnStateChanged;

        LoadSprites(settings.Value.SpritesDirectory);
    }

    private void LoadSprites(string spritesDir)
    {
        var stateFiles = new Dictionary<AvatarState, string>
        {
            [AvatarState.Idle] = "idle.png",
            [AvatarState.Thinking] = "thinking.png",
            [AvatarState.Walking] = "walking.png",
            [AvatarState.Jumping] = "jumping.png",
            [AvatarState.Interacting] = "interacting.png",
            [AvatarState.Eating] = "eating.png",
            [AvatarState.Happy] = "happy.png",
            [AvatarState.Alert] = "alert.png",
        };

        foreach (var (state, fileName) in stateFiles)
        {
            var filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, spritesDir, fileName);
            if (File.Exists(filePath))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();

                    var sheet = new SpriteSheet(bitmap, _frameWidth, _frameHeight);
                    _sprites[state] = sheet;
                    _logger.LogDebug("Sprite cargado: {State} ({File})", state, fileName);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error cargando sprite: {File}", filePath);
                }
            }
            else
            {
                _logger.LogWarning("Sprite no encontrado: {File}", filePath);
            }
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var state = _stateMachine.CurrentState;

        if (state != _currentAnimState)
        {
            _currentAnimState = state;
            _currentFrame = 0;
            _tickDivider = 0;
        }

        bool updateFrame = true;
        if (_currentAnimState == AvatarState.Eating)
        {
            _tickDivider++;
            if (_tickDivider < 4) // slows down by 4x
            {
                updateFrame = false;
            }
            else
            {
                _tickDivider = 0;
            }
        }

        if (_sprites.TryGetValue(_currentAnimState, out var sheet))
        {
            var frame = sheet.GetFrame(_currentFrame);
            FrameChanged?.Invoke(this, frame);
            
            if (updateFrame)
            {
                // Play Eating once and hold on the last frame
                if (_currentAnimState == AvatarState.Eating && _currentFrame == sheet.FrameCount - 1)
                {
                    // Do nothing, hold the last frame
                }
                else
                {
                    _currentFrame = (_currentFrame + 1) % sheet.FrameCount;
                }
            }
        }
    }

    private void OnStateChanged(object? sender, AvatarState newState)
    {
        _currentFrame = 0;
        _currentAnimState = newState;
    }

    public void Start()
    {
        _timer.Start();
        _logger.LogInformation("Motor de animación del avatar iniciado");
    }

    public void Stop()
    {
        _timer.Stop();
        _logger.LogInformation("Motor de animación del avatar detenido");
    }
}
