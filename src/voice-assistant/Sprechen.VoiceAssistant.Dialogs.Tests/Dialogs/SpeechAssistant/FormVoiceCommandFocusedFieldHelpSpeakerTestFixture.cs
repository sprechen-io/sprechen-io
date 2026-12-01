using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandFocusedFieldHelpSpeakerTestFixture
{
    private readonly RecordingSpeechService _speechService = new();
    private readonly FormVoiceCommandFocusedFieldHelpSpeaker _speaker;

    internal FormVoiceCommandFocusedFieldHelpSpeakerTestFixture()
    {
        _speaker = new FormVoiceCommandFocusedFieldHelpSpeaker(_speechService);
    }

    internal IReadOnlyList<(string Text, string IsoCode, double SpeechRate)> Calls => _speechService.Calls;

    internal Task SpeakAsync(
        Mock<IFormDialogRuntime> runtime,
        TestFormVoiceCommandDialogStateTracker? stateTracker = null)
        => _speaker.SpeakAsync(
            runtime.Object,
            stateTracker ?? new TestFormVoiceCommandDialogStateTracker(),
            "de",
            new VoiceDialogSettings(),
            CancellationToken.None);

    internal static async Task<IReadOnlyList<(string Text, string IsoCode, double SpeechRate)>> SpeakFieldHelpAsync(
        FormFieldSnapshot field,
        int index,
        int total)
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        await help.SpeakAsync(CreateRuntime(field, index, total));
        return help.Calls;
    }

    internal static async Task<(FormVoiceCommandFocusedFieldHelpSpeakerTestFixture Help, TestFormVoiceCommandDialogStateTracker StateTracker)>
        SpeakTwiceInSameSessionAsync(FormFieldSnapshot field, int index, int total)
    {
        var help = new FormVoiceCommandFocusedFieldHelpSpeakerTestFixture();
        var stateTracker = new TestFormVoiceCommandDialogStateTracker();
        var runtime = CreateRuntime(field, index, total);

        await help.SpeakAsync(runtime, stateTracker);
        await help.SpeakAsync(runtime, stateTracker);
        return (help, stateTracker);
    }

    internal static Mock<IFormDialogRuntime> CreateRuntime(FormFieldSnapshot field, int index, int total)
    {
        var runtime = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        runtime.SetupGet(item => item.Contract).Returns(CreateContract());
        runtime.SetupGet(item => item.PolitenessLevel).Returns(PolitenessLevel.Formal);
        runtime.Setup(item => item.GetFocusedFieldAsync()).ReturnsAsync(field);
        runtime.Setup(item => item.GetStatusSnapshotAsync()).ReturnsAsync(CreateStatusSnapshot(index, total));
        return runtime;
    }

    private static FormStatusSnapshot CreateStatusSnapshot(int index, int total)
    {
        return new FormStatusSnapshot(
            new FormStatusNavigationPosition(
                CurrentFormId: "current",
                CurrentFormIndex: 1,
                TotalForms: 1,
                CurrentFieldGroupId: "main",
                CurrentFieldGroupIndex: 1,
                TotalFieldGroups: 1,
                CurrentFieldId: "field"),
            new FormStatusCompletionProgress(
                new FormStatusProgressDimension(Completed: index - 1, Total: total),
                new FormStatusProgressDimension(Completed: 0, Total: total),
                new FormStatusProgressDimension(Completed: 0, Total: 1)),
            CurrentFieldLabel: "Feld",
            CurrentFieldIndex: index,
            CurrentFieldGroupTitle: "Main",
            OpenRequiredFieldCount: 0,
            ValidationErrorCount: 0);
    }

    internal static FormFieldSnapshot CreateField(string fieldId = "field")
        => CreateField(fieldId, "Hilfetext", ["Beispielwert", " "], CreateChoiceOptions());

    internal static FormFieldSnapshot CreateFieldWithoutHelp(string fieldId = "field")
        => CreateField(fieldId, helpText: null, [], []);

    internal static FormFieldSnapshot CreateFieldWithWhitespaceHelp()
        => CreateField("field", "   ", [], []);

    internal static FormFieldSnapshot CreateFieldWithOptionsButNoHelp()
        => CreateField("field", helpText: null, [], CreateChoiceOptions());

    private static ImmutableArray<FormChoiceOption> CreateChoiceOptions()
        => [new("a", "Alpha"), new("b", "Beta")];

    private static FormFieldSnapshot CreateField(
        string fieldId,
        string? helpText,
        ImmutableArray<string> examples,
        ImmutableArray<FormChoiceOption> options)
        => new(
            new FormFieldIdentitySnapshot(fieldId, "variable", "main"),
            new FormFieldPresentationSnapshot("Main", "Feld", helpText, examples, options),
            new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));

    private static FormContract CreateContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true
        };
    }
}
