namespace DesktopAssistant.Core.Interfaces;

public interface IVoiceService
{
    void StartRecording();
    Task<string?> StopRecordingAndTranscribeAsync();
    bool IsRecording { get; }
}
