namespace Sprechen.VoiceAssistant.WakeRuntime.Dialogs.SpeechAssistant;

/// <summary>Trägt die optionale Aktivierungshilfe und die Hinweise auf Mikrofonfehler.</summary>
public readonly record struct WakeFeedbackGuidance(
    WakeRecoveryGuidance? RecoveryGuidance,
    MicrophoneAvailabilityGuidance MicrophoneAvailabilityGuidance);
