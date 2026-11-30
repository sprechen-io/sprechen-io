using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SetTranscriptCaptureTestSetup
{
    internal static IFormTranscriptParser CreateChoiceParser(ImmutableArray<FormChoiceOption> options)
    {
        var parser = new Mock<IFormTranscriptParser>(MockBehavior.Loose);
        parser
            .Setup(p => p.ParseChoice(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<ImmutableArray<FormChoiceOption>>(), true))
            .Returns<string?, string, ImmutableArray<FormChoiceOption>, bool>((_, transcript, _, _) =>
                options.Any(option => string.Equals(option.Code, transcript.Trim(), StringComparison.OrdinalIgnoreCase))
                    ? FormTranscriptParseOutcome.Succeeded(transcript.Trim().ToLowerInvariant())
                    : FormTranscriptParseOutcome.Failed(FormTranscriptParseFailure.NotRecognized));
        return parser.Object;
    }

    internal static Mock<IFormVoiceCommandSpeechService> CreateSpeech(
        Func<string, Action, SpeechKeyterms?, Task<SpeechCaptureResult>> capture)
    {
        var speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speech
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>(
                (prompt, _, _, onStartListening, _, _, keyterms, _) =>
                    capture(prompt, onStartListening, keyterms));
        speech.ForwardSingleAttemptCaptureToValueCapture();
        return speech;
    }

    internal static FormFieldSnapshot CreateSetField(int? minSelected, ImmutableArray<FormChoiceOption> options)
        => new(
            Identity: new FormFieldIdentitySnapshot(FieldId: "contactChannels", VariableId: "contactChannels", FieldGroupId: "main"),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: "Main",
                Label: "Kontaktkanaele",
                HelpText: null,
                Examples: [],
                Options: options),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.Set,
                SpeakValueInConfirmation: true)
            {
                MinSelected = minSelected,
                MaxSelected = 3
            });
}
