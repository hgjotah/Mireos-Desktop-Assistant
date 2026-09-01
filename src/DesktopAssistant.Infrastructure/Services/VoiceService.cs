using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NAudio.Wave;
using System.Globalization;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Speech.Recognition;
using Whisper.net;
using Whisper.net.Ggml;
using Whisper.net.Wave;

namespace DesktopAssistant.Infrastructure.Services;

[SupportedOSPlatform("windows")]
public sealed class VoiceService : IVoiceService, IDisposable
{
    private enum RecordingMode
    {
        None,
        Whisper,
        LegacySapi
    }

    private static readonly IReadOnlyDictionary<string, string> KnownModelHashes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["tiny"] = "bd577a113a864445d4c299885e0cb97d4ba92b5f",
            ["tiny.en"] = "c78c86eb1a8faa21b369bcd33207cc90d64ae9df",
            ["base"] = "465707469ff3a37a2b9b8d8f89f2f99de7299dac",
            ["base.en"] = "137c40403d78fd54d454da0f9bd998f78703390c",
            ["small"] = "55356645c2b361a969dfd0ef2c5a50d530afd8d5",
            ["small.en"] = "db8a495a91d927739e50b3fc1cc4c6b8f6c2d022",
            ["medium"] = "fd9727b6e1217c2f614f9b698455c4ffd82463b4",
            ["medium.en"] = "8c30f0e44ce9560643ebd10bbe50cd20eafd3723",
            ["large-v1"] = "b1caaf735c4cc1429223d5a74f0f4d0b9b59a299",
            ["large-v2"] = "0f4c8e34f21cf1a914c59d8b3ce882345ad349d6",
            ["large-v3"] = "ad82bf6a9043ceed055076d0fd39f5f186ff8062"
        };

    private readonly ILogger<VoiceService> _logger;
    private readonly VoiceSettings _settings;
    private readonly SemaphoreSlim _sync = new(1, 1);
    private readonly object _factoryLock = new();
    private readonly string _audioDirectory;
    private readonly string _modelDirectory;
    private readonly string _modelName;
    private readonly string _modelPath;
    private readonly string _whisperLanguage;
    private readonly int _threads;
    private SpeechRecognitionEngine? _fallbackRecognizer;
    private WaveInEvent? _waveIn;
    private WaveFileWriter? _waveWriter;
    private string? _tempAudioPath;
    private DateTimeOffset _recordingStartedAt;
    private Task<WhisperFactory>? _factoryTask;
    private bool _isRecording;
    private string _fallbackRecognizedText = string.Empty;
    private RecordingMode _recordingMode;

    public bool IsRecording => _isRecording;

    public VoiceService(ILogger<VoiceService> logger, IOptions<VoiceSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
        _audioDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Mireos",
            "audio");
        _modelDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Mireos",
            "models");
        _modelName = NormalizeModelName(_settings.Model);
        _threads = Math.Max(1, _settings.Threads);

        var culture = ResolveCulture(_settings.Language);
        _whisperLanguage = culture.TwoLetterISOLanguageName;
        _modelPath = Path.Combine(_modelDirectory, $"ggml-{_modelName}.bin");

        InitializeFallbackRecognizer(culture);
        WarmUpWhisperInBackground();
    }

    public void StartRecording()
    {
        if (_isRecording)
        {
            return;
        }

        _fallbackRecognizedText = string.Empty;

        if (_factoryTask?.IsFaulted == true && TryStartLegacyRecognition())
        {
            return;
        }

        StartWhisperCapture();
    }

    public async Task<string?> StopRecordingAndTranscribeAsync()
    {
        if (!_isRecording)
        {
            return null;
        }

        await _sync.WaitAsync();
        try
        {
            _isRecording = false;
            var mode = _recordingMode;
            _recordingMode = RecordingMode.None;

            return mode switch
            {
                RecordingMode.LegacySapi => await StopLegacyRecognitionAsync(),
                RecordingMode.Whisper => await StopWhisperCaptureAndTranscribeAsync(),
                _ => null
            };
        }
        finally
        {
            _sync.Release();
        }
    }

    public void Dispose()
    {
        CleanupRecordingResources();
        _fallbackRecognizer?.Dispose();
        _sync.Dispose();
    }

    private void WarmUpWhisperInBackground()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await EnsureWhisperFactoryAsync();
                _logger.LogInformation("Whisper listo para transcribir.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Whisper no pudo inicializarse en segundo plano.");
            }
        });
    }

    private void StartWhisperCapture()
    {
        try
        {
            Directory.CreateDirectory(_audioDirectory);

            _tempAudioPath = Path.Combine(_audioDirectory, $"voice-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.wav");
            _recordingStartedAt = DateTimeOffset.UtcNow;

            _waveIn = new WaveInEvent
            {
                WaveFormat = new WaveFormat(_settings.SampleRate, 16, 1),
                BufferMilliseconds = 50
            };
            _waveWriter = new WaveFileWriter(_tempAudioPath, _waveIn.WaveFormat);
            _waveIn.DataAvailable += OnWaveDataAvailable;
            _waveIn.RecordingStopped += OnWaveRecordingStopped;

            _waveIn.StartRecording();
            _isRecording = true;
            _recordingMode = RecordingMode.Whisper;
            _ = EnsureWhisperFactoryAsync();

            _logger.LogInformation("Micrófono abierto en modo Whisper.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al abrir el micrófono en modo Whisper.");
            CleanupRecordingResources();
            _recordingMode = RecordingMode.None;
            _isRecording = false;
        }
    }

    private bool TryStartLegacyRecognition()
    {
        if (_fallbackRecognizer is null)
        {
            return false;
        }

        try
        {
            _fallbackRecognizer.RecognizeAsync(RecognizeMode.Multiple);
            _isRecording = true;
            _recordingMode = RecordingMode.LegacySapi;
            _logger.LogInformation("Micrófono abierto en modo SAPI de respaldo.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo iniciar el modo SAPI de respaldo.");
            _recordingMode = RecordingMode.None;
            _isRecording = false;
            return false;
        }
    }

    private async Task<string?> StopLegacyRecognitionAsync()
    {
        try
        {
            _fallbackRecognizer?.RecognizeAsyncStop();
            await Task.Delay(200);
            return CleanTranscript(_fallbackRecognizedText);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al detener la captura SAPI.");
            return null;
        }
    }

    private async Task<string?> StopWhisperCaptureAndTranscribeAsync()
    {
        var audioPath = _tempAudioPath;

        try
        {
            await StopWaveRecordingAsync();
            CleanupRecordingResources();

            if (_settings.SilenceFlushMilliseconds > 0)
            {
                await Task.Delay(_settings.SilenceFlushMilliseconds);
            }

            var duration = DateTimeOffset.UtcNow - _recordingStartedAt;
            if (duration.TotalMilliseconds < _settings.MinimumAudioMilliseconds)
            {
                _logger.LogDebug("Audio demasiado corto: {Duration} ms", duration.TotalMilliseconds);
                return null;
            }

            var transcript = await TranscribeWithWhisperAsync(audioPath);
            return CleanTranscript(transcript);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al transcribir el audio.");
            return null;
        }
        finally
        {
            TryDeleteTemporaryAudio(audioPath);
        }
    }

    private async Task StopWaveRecordingAsync()
    {
        if (_waveIn is null)
        {
            return;
        }

        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler<StoppedEventArgs>? handler = null;
        handler = (_, _) =>
        {
            if (_waveIn is not null)
            {
                _waveIn.RecordingStopped -= handler;
            }

            tcs.TrySetResult();
        };

        _waveIn.RecordingStopped += handler;
        _waveIn.StopRecording();
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(3));
    }

    private void InitializeFallbackRecognizer(CultureInfo requestedCulture)
    {
        try
        {
            var recognizerInfo = SpeechRecognitionEngine.InstalledRecognizers()
                .FirstOrDefault(r => string.Equals(r.Culture.Name, requestedCulture.Name, StringComparison.OrdinalIgnoreCase))
                ?? SpeechRecognitionEngine.InstalledRecognizers()
                    .FirstOrDefault(r => string.Equals(r.Culture.TwoLetterISOLanguageName, requestedCulture.TwoLetterISOLanguageName, StringComparison.OrdinalIgnoreCase));

            if (recognizerInfo is null)
            {
                _logger.LogWarning("No hay un reconocedor SAPI instalado para {Culture}.", requestedCulture.Name);
                return;
            }

            _fallbackRecognizer = new SpeechRecognitionEngine(recognizerInfo);

            var mireosPhrases = new Choices();
            mireosPhrases.Add("Mireos", "Mireosh", "Hola Mireos", "Escuchame Mireos", "Como te llamas");
            mireosPhrases.Add("Abre Google", "Abre Chrome", "Abre la carpeta de descargas", "Organiza archivos");
            mireosPhrases.Add("Sube el volumen", "Baja el volumen", "Silencio", "Toma una captura");
            mireosPhrases.Add("Dime el estado del sistema", "Quien eres", "Que hora es");
            mireosPhrases.Add("Si confirmo", "No cancela", "Vale", "Vale Mireos");

            var gb = new GrammarBuilder { Culture = recognizerInfo.Culture };
            gb.Append(mireosPhrases);

            _fallbackRecognizer.LoadGrammar(new Grammar(gb) { Name = "MireosContext", Priority = 1 });
            _fallbackRecognizer.LoadGrammar(new DictationGrammar());
            _fallbackRecognizer.UpdateRecognizerSetting("ResourceUsage", 100);
            _fallbackRecognizer.SetInputToDefaultAudioDevice();
            _fallbackRecognizer.SpeechRecognized += OnFallbackSpeechRecognized;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "El motor SAPI de respaldo no pudo iniciarse.");
        }
    }

    private void OnFallbackSpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
    {
        if (e.Result.Confidence <= 0.45)
        {
            _logger.LogDebug("Ignorado por baja confianza ({Conf}): {Text}", e.Result.Confidence, e.Result.Text);
            return;
        }

        _fallbackRecognizedText += e.Result.Text + " ";
        _logger.LogInformation("SAPI respaldo: {Text} (Confianza: {Conf})", e.Result.Text, e.Result.Confidence);
    }

    private void OnWaveDataAvailable(object? sender, WaveInEventArgs e)
    {
        _waveWriter?.Write(e.Buffer, 0, e.BytesRecorded);
        _waveWriter?.Flush();
    }

    private void OnWaveRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception is not null)
        {
            _logger.LogWarning(e.Exception, "La grabación se detuvo con error.");
        }
    }

    private Task<WhisperFactory> EnsureWhisperFactoryAsync()
    {
        lock (_factoryLock)
        {
            if (_factoryTask is null || _factoryTask.IsCanceled || _factoryTask.IsFaulted)
            {
                _factoryTask = InitializeWhisperFactoryAsync();
            }

            return _factoryTask;
        }
    }

    private async Task<string?> TranscribeWithWhisperAsync(string? audioPath)
    {
        if (string.IsNullOrWhiteSpace(audioPath) || !File.Exists(audioPath))
        {
            return null;
        }

        try
        {
            var factory = await EnsureWhisperFactoryAsync();
            await using var audioStream = File.OpenRead(audioPath);
            var parser = new WaveParser(audioStream, new WaveParserOptions { AllowLessSamples = true });
            await parser.InitializeAsync();
            var samples = await parser.GetAvgSamplesAsync();

            if (samples.Length == 0)
            {
                _logger.LogDebug("No hay muestras PCM en el audio capturado.");
                return null;
            }

            await using var processor = factory.CreateBuilder()
                .WithThreads(_threads)
                .WithLanguage(_whisperLanguage)
                .WithNoContext()
                .WithSingleSegment()
                .WithPrompt(_settings.Prompt)
                .WithNoSpeechThreshold(_settings.NoSpeechThreshold)
                .WithTemperature(0.0f)
                .Build();

            var parts = new List<string>();
            await foreach (var segment in processor.ProcessAsync(samples))
            {
                if (!string.IsNullOrWhiteSpace(segment.Text))
                {
                    parts.Add(segment.Text.Trim());
                }
            }

            var result = string.Join(' ', parts);
            _logger.LogInformation("Transcripción Whisper: {Preview}",
                result.Length > 120 ? result[..120] + "..." : result);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falló la transcripción Whisper.");
            return null;
        }
    }

    private async Task<WhisperFactory> InitializeWhisperFactoryAsync()
    {
        Directory.CreateDirectory(_modelDirectory);
        await EnsureModelFileReadyAsync();

        var factory = WhisperFactory.FromPath(_modelPath);

        try
        {
            _ = factory.CreateBuilder();
            return factory;
        }
        catch
        {
            factory.Dispose();
            throw;
        }
    }

    private async Task EnsureModelFileReadyAsync()
    {
        if (await IsModelFileValidAsync(_modelPath))
        {
            return;
        }

        _logger.LogWarning("Modelo Whisper ausente o corrupto. Se descargará de nuevo: {Model}", _modelName);

        var tempPath = _modelPath + ".download";
        TryDeleteFile(tempPath);
        TryDeleteFile(_modelPath);

        await using (var sourceStream = await WhisperGgmlDownloader.Default.GetGgmlModelAsync(ParseModelType(_modelName)))
        await using (var targetStream = File.Create(tempPath))
        {
            await sourceStream.CopyToAsync(targetStream);
        }

        if (!await IsModelFileValidAsync(tempPath))
        {
            TryDeleteFile(tempPath);
            throw new InvalidOperationException($"La descarga del modelo Whisper '{_modelName}' no pasó la validación.");
        }

        File.Move(tempPath, _modelPath, overwrite: true);
        _logger.LogInformation("Modelo Whisper validado y listo en {Path}", _modelPath);
    }

    private async Task<bool> IsModelFileValidAsync(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        if (!KnownModelHashes.TryGetValue(_modelName, out var expectedHash))
        {
            return new FileInfo(path).Length > 1024 * 1024;
        }

        await using var stream = File.OpenRead(path);
        var hash = await SHA1.HashDataAsync(stream);
        var actualHash = Convert.ToHexString(hash).ToLowerInvariant();
        return string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeModelName(string model)
    {
        return string.IsNullOrWhiteSpace(model)
            ? "small"
            : model.Trim().ToLowerInvariant();
    }

    private static CultureInfo ResolveCulture(string language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return CultureInfo.GetCultureInfo("es-ES");
        }

        try
        {
            return CultureInfo.GetCultureInfo(language);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.GetCultureInfo("es-ES");
        }
    }

    private static GgmlType ParseModelType(string model)
    {
        return model switch
        {
            "tiny" => GgmlType.Tiny,
            "tiny.en" => GgmlType.TinyEn,
            "base" => GgmlType.Base,
            "base.en" => GgmlType.BaseEn,
            "small" => GgmlType.Small,
            "small.en" => GgmlType.SmallEn,
            "medium" => GgmlType.Medium,
            "medium.en" => GgmlType.MediumEn,
            "large-v1" => GgmlType.LargeV1,
            "large-v2" => GgmlType.LargeV2,
            "large-v3" => GgmlType.LargeV3,
            _ => GgmlType.Small
        };
    }

    private static string? CleanTranscript(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var result = text.Trim();
        result = result.Replace("mireosh", "Mireos", StringComparison.OrdinalIgnoreCase);
        result = result.Replace("mir eos", "Mireos", StringComparison.OrdinalIgnoreCase);
        result = result.Replace("mi reos", "Mireos", StringComparison.OrdinalIgnoreCase);

        while (result.Contains("  ", StringComparison.Ordinal))
        {
            result = result.Replace("  ", " ", StringComparison.Ordinal);
        }

        return result;
    }

    private void CleanupRecordingResources()
    {
        if (_waveIn is not null)
        {
            _waveIn.DataAvailable -= OnWaveDataAvailable;
            _waveIn.RecordingStopped -= OnWaveRecordingStopped;
            _waveIn.Dispose();
            _waveIn = null;
        }

        _waveWriter?.Dispose();
        _waveWriter = null;
        _tempAudioPath = null;
    }

    private void TryDeleteTemporaryAudio(string? audioPath)
    {
        if (string.IsNullOrWhiteSpace(audioPath))
        {
            return;
        }

        TryDeleteFile(audioPath);
    }

    private void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "No se pudo eliminar el archivo {Path}", path);
        }
    }
}
