using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Stellt den Bestätigungsablauf mit echten Handlern und vorgegebenen Antworten
/// bereit. Simuliert Textantwort, fehlende Eingabe oder Aufnahmefehler und
/// sammelt die angeforderten Ansage- und Aufnahmetexte.
/// </summary>
internal sealed class FormVoiceCommandConfirmationReaskFixture
{
    public const string Silence = " silence";

    public const string TransientFault = " fault";

    private readonly Queue<string> _answers;
    private readonly Mock<IFormVoiceCommandSpeechService> _speech = new(MockBehavior.Loose);
    private readonly Mock<IFormDialogRuntime> _interpreter = new(MockBehavior.Loose);
    private readonly EvaluationSession _session = new("test-session", EvaluationChannel.Voice, "test-app", "form-1");
    private FormVoiceCommandStateTracker? _stateTracker;

    public FormVoiceCommandConfirmationReaskFixture(params string[] answers)
    {
        _answers = new Queue<string>(answers);
        _speech
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, VoiceDialogSettings, CancellationToken>((text, _, _, _) =>
            {
                Spoken.Add(text);
                return Task.CompletedTask;
            });
        _speech
            .Setup(s => s.CaptureConfirmationTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>(
                (prompt, _, _, onStartListening, _, _, _) =>
                {
                    CapturePrompts.Add(prompt);
                    onStartListening();
                    var answer = _answers.Dequeue();
                    return answer switch
                    {
                        Silence => Task.FromException<SpeechCaptureResult>(new NoSpeechDetectedException()),
                        TransientFault => Task.FromException<SpeechCaptureResult>(new SpeechCaptureStreamStalledException()),
                        _ => Task.FromResult(new SpeechCaptureResult(answer, 95))
                    };
                });
        _interpreter
            .Setup(i => i.GetValuesSnapshotAsync())
            .ReturnsAsync(ImmutableDictionary.CreateRange(StringComparer.OrdinalIgnoreCase, [new KeyValuePair<string, string>("name", "max")]));
    }

    public Mock<IEvaluationTelemetry> Telemetry { get; } = new(MockBehavior.Loose);

    public Mock<IFormVoiceCommandGlobalCommandRouter> Router { get; } = new(MockBehavior.Strict);

    public List<string> Spoken { get; } = [];

    public List<string> CapturePrompts { get; } = [];

    public bool FromSpellingOrDigits { get; init; }

    public bool AutoAdvanceAfterCommit { get; init; }

    public Mock<IFormDialogRuntime> Interpreter => _interpreter;

    public int ConfirmationTurnCount => _stateTracker!.ReparableConfirmationTurnCount;

    public void RouterReturnsNull(string commandId)
        => Router
            .Setup(r => r.TryHandleAsync(It.Is<CommandId>(c => c.Value == commandId), It.IsAny<FormVoiceCommandGlobalCommandContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((VoiceCommandDialogResult?)null);

    public async Task<FormVoiceCommandFieldHandlingResult> HandleAsync()
    {
        var handler = FormVoiceCommandConfirmationReaskHandler.Create(Telemetry.Object, Router.Object, _speech.Object);
        var turnContext = FormVoiceCommandConfirmationReaskTurn.Create(
            _interpreter.Object, Telemetry.Object, _session, AutoAdvanceAfterCommit);
        _stateTracker = turnContext.StateTracker;

        return await handler.HandleAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("max", fromSpellingOrDigits: FromSpellingOrDigits),
            CancellationToken.None);
    }

    public static FormFieldSnapshot Field(string fieldId, string fieldGroupId)
        => FormVoiceCommandConfirmationReaskTurn.Field(fieldId, fieldGroupId);
}
