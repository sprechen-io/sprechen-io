using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormReadOnlyFieldJumpFixture
{
    private readonly FormVoiceCommandJumpHandler _handler;

    internal RecordingSpeechService Speech { get; } = new();

    internal Mock<IEvaluationTelemetry> Telemetry { get; } = new(MockBehavior.Loose);

    internal FormReadOnlyFieldJumpFixture()
    {
        _handler = new FormVoiceCommandJumpHandler(Telemetry.Object, Speech);
    }

    internal Task HandleAsync(FormVoiceCommandGlobalCommandContext context)
        => _handler.HandleAsync(context, CancellationToken.None);

    internal static FormVoiceCommandGlobalCommandContext CreateContext(
        FormInterpreterRuntimeOwner interpreter,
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
