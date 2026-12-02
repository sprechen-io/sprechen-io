namespace Sprechen.VoiceAssistant.WakeRuntime.Dialogs.SpeechAssistant;

/// <summary>Enthält lokalisierte Ausfallhinweise und die Entwarnung für einen Zuhörlauf.</summary>
public readonly record struct MicrophoneGuidanceText(
    string DeviceNotFoundText,
    string PermissionDeniedText,
    string UnavailableText,
    string RecoveryText,
    string IsoCode);
