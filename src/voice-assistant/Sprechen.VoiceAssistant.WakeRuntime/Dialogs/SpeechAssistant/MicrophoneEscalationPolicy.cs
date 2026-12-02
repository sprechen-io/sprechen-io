namespace Sprechen.VoiceAssistant.WakeRuntime.Dialogs.SpeechAssistant;

/// <summary>Legt Fehlerschwelle, anfänglichen Ansageabstand und dessen Obergrenze fest.</summary>
public readonly record struct MicrophoneEscalationPolicy(
    int UnavailableThreshold,
    TimeSpan Cooldown,
    TimeSpan MaxCooldown);
