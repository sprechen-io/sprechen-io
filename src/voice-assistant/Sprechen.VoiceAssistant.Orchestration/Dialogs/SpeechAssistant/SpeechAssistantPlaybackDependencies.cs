using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Stellt die Wiedergabe von gesprochenen Ansagen und Signaltönen für den Assistenten bereit.
/// </summary>
internal sealed class SpeechAssistantPlaybackDependencies
{
    public SpeechAssistantPlaybackDependencies(ITextToSpeechPlayer textToSpeechPlayer, IEarconPlayer earconPlayer)
    {
        TextToSpeechPlayer = textToSpeechPlayer ?? throw new ArgumentNullException(nameof(textToSpeechPlayer));
        EarconPlayer = earconPlayer ?? throw new ArgumentNullException(nameof(earconPlayer));
    }

    public ITextToSpeechPlayer TextToSpeechPlayer { get; }

    public IEarconPlayer EarconPlayer { get; }
}
