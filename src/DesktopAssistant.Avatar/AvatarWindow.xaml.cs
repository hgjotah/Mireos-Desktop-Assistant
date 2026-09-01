using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.IO;
using Microsoft.VisualBasic.FileIO;
using DesktopAssistant.Core.Enums;

namespace DesktopAssistant.Avatar;

public partial class AvatarWindow : Window
{
    private readonly AvatarAnimationEngine _animationEngine;
    private readonly AvatarMovementEngine _movementEngine;
    private readonly AvatarStateMachine _stateMachine;
    private readonly AvatarBehaviorEngine _behaviorEngine;
    private readonly DispatcherTimer _thoughtTimer;
    private bool _isDragging;

    public AvatarWindow(
        AvatarAnimationEngine animationEngine,
        AvatarMovementEngine movementEngine,
        AvatarStateMachine stateMachine,
        AvatarBehaviorEngine behaviorEngine)
    {
        InitializeComponent();

        _animationEngine = animationEngine;
        _movementEngine = movementEngine;
        _stateMachine = stateMachine;
        _behaviorEngine = behaviorEngine;

        _animationEngine.FrameChanged += OnFrameChanged;
        _movementEngine.PositionChanged += OnPositionChanged;

        _thoughtTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _thoughtTimer.Tick += (_, _) =>
        {
            ThoughtBubble.Visibility = Visibility.Collapsed;
            _thoughtTimer.Stop();
        };

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Position at bottom-right of primary screen
        var screen = SystemParameters.WorkArea;
        Left = screen.Right - Width - 100;
        Top = screen.Bottom - Height - 10;

        _movementEngine.SetPosition(Left, Top);
        _movementEngine.SetBounds(screen.Left, screen.Top, screen.Right - Width, screen.Bottom - Height);
        _animationEngine.Start();
        _behaviorEngine.Start();
    }

    private void OnFrameChanged(object? sender, BitmapSource frame)
    {
        AvatarImage.Source = frame;
    }

    private void OnPositionChanged(object? sender, (double X, double Y) pos)
    {
        if (!_isDragging)
        {
            Left = pos.X;
            Top = pos.Y;
        }
        AvatarScaleTransform.ScaleX = _movementEngine.FacingRight ? 1 : -1;
    }

    public void ShowThought(string text)
    {
        Dispatcher.Invoke(() =>
        {
            ThoughtText.Text = text;
            ThoughtBubble.Visibility = Visibility.Visible;
            _thoughtTimer.Stop();
            _thoughtTimer.Start();
        });
    }

    public void HideThought()
    {
        Dispatcher.Invoke(() =>
        {
            ThoughtBubble.Visibility = Visibility.Collapsed;
            _thoughtTimer.Stop();
        });
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDragging = true;
        _movementEngine.Stop();
        DragMove();
        _isDragging = false;
        _movementEngine.SetPosition(Left, Top);
    }

    private void OnMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Could show context menu in the future
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0)
            {
                // Trigger Eating animation
                _stateMachine.ForceState(AvatarState.Eating);

                foreach (var path in files)
                {
                    try
                    {
                        if (Directory.Exists(path))
                        {
                            FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                        }
                        else if (File.Exists(path))
                        {
                            FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                        }
                    }
                    catch (Exception ex)
                    {
                        ShowThought($"Oops: {ex.Message}");
                    }
                }

                // Stop Eating animation
                await Task.Delay(2000);
                _stateMachine.ForceState(AvatarState.Happy);
                await Task.Delay(1500);
                _stateMachine.ForceState(AvatarState.Idle);
            }
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _behaviorEngine.Stop();
        _animationEngine.Stop();
        _movementEngine.Stop();
        _animationEngine.FrameChanged -= OnFrameChanged;
        _movementEngine.PositionChanged -= OnPositionChanged;
        base.OnClosed(e);
    }
}
