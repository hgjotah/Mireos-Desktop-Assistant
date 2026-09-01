using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DesktopAssistant.Application.Services;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.UI.Commands;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.UI.ViewModels;

/// <summary>
/// ViewModel for the chat window. Manages messages, input, and thinking state.
/// </summary>
public sealed class ChatViewModel : INotifyPropertyChanged
{
    private readonly ConversationOrchestrator _orchestrator;
    private readonly ILogger<ChatViewModel> _logger;
    private readonly IAiService _aiService;
    private readonly IConversationManager _conversationManager;
    private string _inputText = string.Empty;
    private bool _isThinking;
    private CancellationTokenSource? _currentCts;

    public ObservableCollection<ChatMessage> Messages { get; } = new();

    public string InputText
    {
        get => _inputText;
        set { _inputText = value; OnPropertyChanged(); SendCommand.RaiseCanExecuteChanged(); }
    }

    public bool IsThinking
    {
        get => _isThinking;
        set { _isThinking = value; OnPropertyChanged(); SendCommand.RaiseCanExecuteChanged(); }
    }

    public RelayCommand SendCommand { get; }
    public RelayCommand ClearCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? ScrollToBottomRequested;

    public ChatViewModel(
        ConversationOrchestrator orchestrator,
        IAiService aiService,
        IConversationManager conversationManager,
        ILogger<ChatViewModel> logger)
    {
        _orchestrator = orchestrator;
        _aiService = aiService;
        _conversationManager = conversationManager;
        _logger = logger;

        SendCommand = new RelayCommand(
            async () => await SendMessageAsync(),
            () => !string.IsNullOrWhiteSpace(InputText) && !IsThinking);

        ClearCommand = new RelayCommand(() =>
        {
            _currentCts?.Cancel();
            _aiService.ClearMemory();
            _conversationManager.ClearPendingState();
            Messages.Clear();
            AddSystemMessage("Conversación limpiada. ¡Hola de nuevo! 👋");
        });

        // Welcome message
        AddSystemMessage("¡Hola! Soy Mireos, tu asistente de escritorio. Puedo ayudarte a organizar tus archivos, " +
            "gestionar carpetas, ordenar fotos y mucho más. ¿En qué te puedo ayudar? 🚀");
    }

    private async Task SendMessageAsync()
    {
        var text = InputText.Trim();
        if (string.IsNullOrEmpty(text)) return;

        // Add user message
        var userMsg = ChatMessage.FromUser(text);
        Messages.Add(userMsg);
        InputText = string.Empty;
        IsThinking = true;
        ScrollToBottomRequested?.Invoke(this, EventArgs.Empty);

        _currentCts?.Cancel();
        _currentCts = new CancellationTokenSource();

        try
        {
            var response = await _orchestrator.ProcessUserMessageAsync(text, _currentCts.Token);

            // Add to messages on UI thread
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                Messages.Add(response);
                ScrollToBottomRequested?.Invoke(this, EventArgs.Empty);
            });
        }
        catch (OperationCanceledException)
        {
            // Silently handle cancellation
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error procesando mensaje");
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                Messages.Add(ChatMessage.FromAssistant(
                    "Lo siento, ha ocurrido un error. Inténtalo de nuevo."));
                ScrollToBottomRequested?.Invoke(this, EventArgs.Empty);
            });
        }
        finally
        {
            IsThinking = false;
        }
    }

    /// <summary>
    /// Inserts a proactive message from the system.
    /// </summary>
    public void InsertProactiveMessage(ChatMessage message)
    {
        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
        {
            Messages.Add(message);
            ScrollToBottomRequested?.Invoke(this, EventArgs.Empty);
        });
    }

    public async Task ProcessVoiceMessageAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
        {
            Messages.Add(ChatMessage.FromUser(text));
            IsThinking = true;
            ScrollToBottomRequested?.Invoke(this, EventArgs.Empty);
        });

        _currentCts?.Cancel();
        _currentCts = new CancellationTokenSource();

        try
        {
            var response = await _orchestrator.ProcessUserMessageAsync(text, _currentCts.Token);

            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                Messages.Add(response);
                ScrollToBottomRequested?.Invoke(this, EventArgs.Empty);
            });
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error procesando comando de voz");
        }
        finally
        {
            IsThinking = false;
        }
    }

    public void NotifyVoiceInputFailure(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;

        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
        {
            Messages.Add(ChatMessage.FromAssistant(message));
            ScrollToBottomRequested?.Invoke(this, EventArgs.Empty);
        });
    }

    private void AddSystemMessage(string content)
    {
        Messages.Add(ChatMessage.FromAssistant(content));
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
