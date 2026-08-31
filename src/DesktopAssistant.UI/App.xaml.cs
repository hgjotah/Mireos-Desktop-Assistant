using System.IO;
using System.Threading;
using System.Windows;
using DesktopAssistant.Actions;
using DesktopAssistant.Actions.Handlers;
using DesktopAssistant.AI;
using DesktopAssistant.Application.Services;
using DesktopAssistant.Avatar;
using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Infrastructure.Persistence;
using DesktopAssistant.Infrastructure.Services;
using DesktopAssistant.Proactive;
using DesktopAssistant.Proactive.Rules;
using DesktopAssistant.SystemIntegration;
using DesktopAssistant.UI.ViewModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.UI;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;
    private TrayIconService? _trayIcon;
    private AvatarController? _avatarController;
    private IProactiveEngine? _proactiveEngine;
    private IVoiceService? _voiceService;
    private GlobalKeyboardService? _keyboardService;
    private ChatViewModel? _chatViewModel;
    private MainWindow? _mainWindow;
    private CancellationTokenSource? _appCts;
    private static Mutex? _singleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var logPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Mireos",
                "startup.log");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            File.AppendAllText(logPath, $"\n\n--- Startup at {DateTime.Now} ---\n");

            _singleInstanceMutex = new Mutex(true, "MireosDesktopAssistant_SingleInstance", out bool isNew);
            if (!isNew)
            {
                Shutdown();
                return;
            }

            _appCts = new CancellationTokenSource();
            var services = ConfigureServices();
            _serviceProvider = services.BuildServiceProvider();

            var logger = _serviceProvider.GetRequiredService<ILogger<App>>();
            RegisterActions(_serviceProvider);
            SetupTrayIcon(_serviceProvider, logger);

            _mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            _chatViewModel = _serviceProvider.GetRequiredService<ChatViewModel>();
            SetupAvatar(_serviceProvider, logger);
            SetupVoiceControl(_serviceProvider, logger);
            _mainWindow.Show();

            _ = Task.Run(async () =>
            {
                await Task.Delay(2000);
                await SetupProactiveEngineAsync(_serviceProvider, logger);
            });
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.ToString(), "Error de Inicio");
            Shutdown();
        }
    }

    private static ServiceCollection ConfigureServices()
    {
        var services = new ServiceCollection();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        services.AddSingleton<IConfiguration>(configuration);
        services.Configure<AiSettings>(configuration.GetSection(AiSettings.SectionName));
        services.PostConfigure<AiSettings>(settings =>
        {
            var apiKey = Environment.GetEnvironmentVariable("MIREOS_OPENROUTER_API_KEY");
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                settings.ApiKey = apiKey.Trim();
            }
        });
        services.Configure<AvatarSettings>(configuration.GetSection(AvatarSettings.SectionName));
        services.Configure<ProactiveSettings>(configuration.GetSection(ProactiveSettings.SectionName));
        services.Configure<VoiceSettings>(configuration.GetSection(VoiceSettings.SectionName));
        services.Configure<AppSettings>(configuration.GetSection(AppSettings.SectionName));

        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Debug);
            builder.AddConsole();
            builder.AddDebug();
        });

        services.AddHttpClient<OpenRouterClient>();

        services.AddSingleton<ISecurityValidator, SecurityValidator>();
        services.AddSingleton<IActionRegistry, ActionRegistry>();
        services.AddSingleton<IActionDispatcher, ActionDispatcher>();
        services.AddSingleton<IConversationManager, ConversationManager>();
        services.AddSingleton<IPersistenceService, JsonPersistenceService>();
        services.AddSingleton<ISystemPathService, SystemPathService>();
        services.AddSingleton<IAutoStartService, AutoStartService>();
        services.AddSingleton<IVoiceService, VoiceService>();
        services.AddSingleton<GlobalKeyboardService>();

        services.AddSingleton<ResponseParser>();
        services.AddSingleton<IAiService, AiService>();

        services.AddSingleton<ActionConfirmationService>();
        services.AddSingleton<IActionHandler, DeleteFileHandler>();
        services.AddSingleton<IActionHandler, MoveFileHandler>();
        services.AddSingleton<IActionHandler, CreateFolderHandler>();
        services.AddSingleton<IActionHandler, OrganizePhotosByDateHandler>();
        services.AddSingleton<IActionHandler, OrganizeDownloadsHandler>();
        services.AddSingleton<IActionHandler, CleanDesktopByTypeHandler>();
        services.AddSingleton<IActionHandler, DetectDuplicatesHandler>();
        services.AddSingleton<IActionHandler, OpenPathHandler>();
        services.AddSingleton<IActionHandler, OpenAppHandler>();
        services.AddSingleton<IActionHandler, EmptyBinHandler>();
        services.AddSingleton<IActionHandler, LockWorkstationHandler>();
        services.AddSingleton<IActionHandler, SystemStatsHandler>();
        services.AddSingleton<IActionHandler, WebSearchHandler>();
        services.AddSingleton<IActionHandler, ChangeVolumeHandler>();
        services.AddSingleton<IActionHandler, TakeScreenshotHandler>();
        services.AddSingleton<IActionHandler, MediaControlHandler>();
        services.AddSingleton<IActionHandler, SystemPowerHandler>();

        services.AddSingleton<AvatarStateMachine>();
        services.AddSingleton<AvatarAnimationEngine>();
        services.AddSingleton<AvatarMovementEngine>();
        services.AddSingleton<AvatarController>();
        services.AddSingleton<AvatarBehaviorEngine>();
        services.AddSingleton<IAvatarController>(sp => sp.GetRequiredService<AvatarController>());

        services.AddSingleton<IProactiveRule, ClutteredDesktopRule>();
        services.AddSingleton<IProactiveRule, AccumulatedDownloadsRule>();
        services.AddSingleton<IProactiveRule, UnorganizedImagesRule>();
        services.AddSingleton<IProactiveEngine, ProactiveEngine>();

        services.AddSingleton<AvatarReactionService>();
        services.AddSingleton<ConversationOrchestrator>();

        services.AddSingleton<TrayIconService>();
        services.AddSingleton<IWindowTracker, WindowTracker>();
        services.AddSingleton<GlobalMouseService>();

        services.AddSingleton<ChatViewModel>();
        services.AddTransient<MainWindow>();

        return services;
    }

    private static void RegisterActions(ServiceProvider sp)
    {
        var registry = sp.GetRequiredService<IActionRegistry>();
        var handlers = sp.GetServices<IActionHandler>();
        foreach (var handler in handlers)
        {
            registry.Register(handler);
        }

        var logger = sp.GetRequiredService<ILogger<App>>();
        logger.LogInformation("Registradas {Count} acciones", registry.GetAllHandlers().Count);
    }

    private void SetupTrayIcon(ServiceProvider sp, ILogger logger)
    {
        _trayIcon = sp.GetRequiredService<TrayIconService>();

        _trayIcon.ShowChatRequested += (_, _) =>
        {
            Dispatcher.Invoke(() =>
            {
                _mainWindow?.Show();
                _mainWindow?.Activate();
            });
        };

        _trayIcon.ToggleAvatarRequested += (_, _) =>
        {
            Dispatcher.Invoke(() =>
            {
                if (_avatarController?.IsVisible == true)
                {
                    _avatarController.Hide();
                }
                else
                {
                    _avatarController?.Show();
                }
            });
        };

        _trayIcon.ToggleProactiveRequested += async (_, _) =>
        {
            if (_proactiveEngine?.IsRunning == true)
            {
                await _proactiveEngine.StopAsync();
                _trayIcon.ShowBalloon("Mireos", "Modo proactivo desactivado");
            }
            else if (_proactiveEngine is not null)
            {
                await _proactiveEngine.StartAsync(_appCts?.Token ?? CancellationToken.None);
                _trayIcon.ShowBalloon("Mireos", "Modo proactivo activado");
            }
        };

        _trayIcon.ExitRequested += (_, _) =>
        {
            Dispatcher.Invoke(async () => { await ShutdownGracefullyAsync(); });
        };

        _trayIcon.Show();
        logger.LogInformation("Icono de bandeja configurado");
    }

    private void SetupAvatar(ServiceProvider sp, ILogger logger)
    {
        _avatarController = sp.GetRequiredService<AvatarController>();
        var globalMouse = sp.GetRequiredService<GlobalMouseService>();

        globalMouse.QuadrupleClickDetected += (_, point) =>
        {
            _avatarController.MoveTo(point.X, point.Y);
        };

        var appSettings = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AppSettings>>();
        if (appSettings.Value.ShowAvatarOnStartup)
        {
            _avatarController.Show();
        }

        logger.LogInformation("Avatar configurado");
    }

    private async Task SetupProactiveEngineAsync(ServiceProvider sp, ILogger logger)
    {
        _proactiveEngine = sp.GetRequiredService<IProactiveEngine>();
        var chatVm = sp.GetRequiredService<ChatViewModel>();
        var orchestrator = sp.GetRequiredService<ConversationOrchestrator>();

        _proactiveEngine.SuggestionGenerated += async (_, suggestion) =>
        {
            try
            {
                var msg = await orchestrator.ProcessProactiveSuggestionAsync(
                    suggestion,
                    _appCts?.Token ?? CancellationToken.None);
                chatVm.InsertProactiveMessage(msg);
                _trayIcon?.ShowBalloon("Mireos", suggestion.Title);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error procesando sugerencia proactiva");
            }
        };

        await _proactiveEngine.StartAsync(_appCts?.Token ?? CancellationToken.None);
        logger.LogInformation("Motor proactivo configurado");
    }

    private void SetupVoiceControl(ServiceProvider sp, ILogger logger)
    {
        _voiceService = sp.GetRequiredService<IVoiceService>();
        _keyboardService = sp.GetRequiredService<GlobalKeyboardService>();

        _keyboardService.InsertKeyPressed += (_, _) =>
        {
            Task.Run(() =>
            {
                _voiceService.StartRecording();
                Dispatcher.Invoke(() => _avatarController?.ShowThought("Escuchando..."));
            });
        };

        _keyboardService.InsertKeyReleased += (_, _) =>
        {
            Task.Run(async () =>
            {
                Dispatcher.Invoke(() => _avatarController?.ShowThought("Procesando..."));
                var text = await _voiceService.StopRecordingAndTranscribeAsync();

                Dispatcher.Invoke(() =>
                {
                    _avatarController?.ShowThought(null!);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        _ = _chatViewModel?.ProcessVoiceMessageAsync(text);
                    }
                    else
                    {
                        _avatarController?.ShowThought("No te he entendido");
                        _chatViewModel?.NotifyVoiceInputFailure(
                            "No he podido transcribir tu voz. Mantén pulsada la tecla Insert mientras hablas y vuelve a intentarlo.");
                    }
                });
            });
        };

        logger.LogInformation("Control por voz (Tecla Insert) configurado");
    }

    private async Task ShutdownGracefullyAsync()
    {
        var logger = _serviceProvider?.GetService<ILogger<App>>();
        logger?.LogInformation("=== Mireos cerrandose ===");

        _appCts?.Cancel();

        if (_proactiveEngine?.IsRunning == true)
        {
            await _proactiveEngine.StopAsync();
        }

        _avatarController?.Shutdown();
        _trayIcon?.Dispose();
        _serviceProvider?.GetRequiredService<GlobalMouseService>().Dispose();
        _mainWindow?.ForceClose();

        _serviceProvider?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();

        logger?.LogInformation("=== Mireos cerrado ===");
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _appCts?.Cancel();
        _trayIcon?.Dispose();
        _serviceProvider?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
