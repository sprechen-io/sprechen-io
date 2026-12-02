using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.WakeRuntime.Dialogs.SpeechAssistant;

/// <summary>Stellt Hinweiston und Sprachausgabe für die Aktivierungserkennung bereit.</summary>
public readonly record struct WakeFeedbackPlayback(
    IEarconPlayer EarconPlayer,
    ITextToSpeechPlayer TextToSpeechPlayer);
