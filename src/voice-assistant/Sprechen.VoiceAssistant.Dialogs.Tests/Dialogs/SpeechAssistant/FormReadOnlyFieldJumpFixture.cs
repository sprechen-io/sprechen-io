using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormReadOnlyFieldJumpFixture
{
    private readonly FormVoiceCommandJumpHandler _handler;
    private readonly FormVoiceCommandGlobalCommandContext _context;

    internal RecordingSpeechService Speech { get; } = new();

    internal Mock<IEvaluationTelemetry> Telemetry { get; } = new(MockBehavior.Loose);

    internal FormReadOnlyFieldJumpFixture(IFormDialogRuntime interpreter, string argument)
    {
        _handler = new FormVoiceCommandJumpHandler(Telemetry.Object, Speech);
        _context = CreateContext(interpreter, argument);
    }

    internal Task HandleAsync()
        => _handler.HandleAsync(_context, CancellationToken.None);

    internal void VerifyNoNavigationError()
        => Telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);

    private static FormVoiceCommandGlobalCommandContext CreateContext(
        IFormDialogRuntime interpreter,
        string argument)
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            Description = new LocalizedText { ["de"] = "Formular" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { ["de"] = "Anwendung" },
            Description = new LocalizedText { ["de"] = "Anwendung" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = [form]
        };

        return new FormVoiceCommandGlobalCommandContext(
            Request: new FormVoiceCommandGlobalCommandRequest(
                CommandId: GlobalCommandIds.JumpTo,
                IsoCode: "de",
                Argument: argument),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: new VoiceDialogSettings(),
                Application: application,
                CompletedFormIds: ImmutableHashSet<string>.Empty.WithComparer(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: interpreter.Contract),
            Runtime: new FormVoiceCommandGlobalCommandRuntime(
                Interpreter: interpreter,
                Session: new EvaluationSession("readonly-m3-session", EvaluationChannel.Voice, "app", "form"),
                StateTracker: new TestFormVoiceCommandDialogStateTracker()));
    }
}
