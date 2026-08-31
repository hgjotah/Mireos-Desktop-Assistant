namespace DesktopAssistant.Core.Configuration;

public sealed class VoiceSettings
{
    public const string SectionName = "Voice";

    public string Language { get; set; } = "es-ES";
    public string Model { get; set; } = "small";
    public int SampleRate { get; set; } = 16000;
    public int SilenceFlushMilliseconds { get; set; } = 0;
    public int MinimumAudioMilliseconds { get; set; } = 350;
    public string Prompt { get; set; } =
        "Transcribe en espanol de forma literal y clara comandos de asistente de escritorio, nombres de apps, carpetas y frases cortas.";
    public float NoSpeechThreshold { get; set; } = 0.15f;
    public int Threads { get; set; } = 4;
}
