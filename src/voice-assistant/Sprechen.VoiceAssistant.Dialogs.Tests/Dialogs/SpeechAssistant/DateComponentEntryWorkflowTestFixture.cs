using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class DateComponentEntryWorkflowTestFixture
{
    internal const string GermanSpokenBirthdate = "achter januar neunzehnhundertachtzig";

    internal static (string? Transcript, int? Confidence)[] GermanBirthdateComponentsWithoutConfidence()
        => [("8", null), ("1", null), ("1980", null)];

    internal static FormFieldSnapshot CreateBirthdateField(string label)
        => new(
            Identity: new FormFieldIdentitySnapshot(FieldId: "birthdate", VariableId: "birthdate", FieldGroupId: "main"),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: "Main",
                Label: label,
                HelpText: null,
                Examples: [],
                Options: []),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Digits,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.Date,
                SpeakValueInConfirmation: true));

    internal static DateComponentEntryWorkflowDriver CreateDriver(
        Func<string, Action, (string? Transcript, int? Confidence)> capture)
    {
        var parser = new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());
        var speech = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose);
        speech.SetupValueCapture()
            .ReturnsCapture(
                (prompt, _, _, onStartListening, _, _, _, _) =>
                {
                    var (transcript, confidence) = capture(prompt, onStartListening);
                    return transcript is null
                        ? Task.FromException<SpeechCaptureResult>(new NoSpeechDetectedException())
                        : Task.FromResult(new SpeechCaptureResult(transcript, confidence));
                });

        return new DateComponentEntryWorkflowDriver(speech.Object, parser, parser);
    }
}
