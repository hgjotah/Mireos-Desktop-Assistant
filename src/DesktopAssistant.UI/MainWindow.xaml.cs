using System.ComponentModel;
using System.Windows;
using DesktopAssistant.UI.ViewModels;

namespace DesktopAssistant.UI;

public partial class MainWindow : Window
{
    private readonly ChatViewModel _viewModel;
    private bool _forceClose;

    public MainWindow(ChatViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        _viewModel.ScrollToBottomRequested += (_, _) =>
        {
            Dispatcher.InvokeAsync(() =>
            {
                MessagesScroll.ScrollToEnd();
            }, System.Windows.Threading.DispatcherPriority.Background);
        };

        Loaded += (_, _) => InputBox.Focus();
    }

    /// <summary>
    /// Allows actual closure from the tray exit menu.
    /// </summary>
    public void ForceClose()
    {
        _forceClose = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_forceClose)
        {
            // Minimize to tray instead of closing
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);
    }
}
