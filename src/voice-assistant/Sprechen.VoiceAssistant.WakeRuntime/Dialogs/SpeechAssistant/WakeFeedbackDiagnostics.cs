using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.WakeRuntime.Dialogs.SpeechAssistant;

/// <summary>Verbindet Aktivierungstelemetrie mit der optionalen Meldung zusammengefasster Fehldiagnosen.</summary>
public readonly record struct WakeFeedbackDiagnostics(
    IWakeWordTelemetrySink WakeWordTelemetrySink,
    IWakeMissDiagnosticsReporter? WakeMissDiagnosticsReporter = null);
