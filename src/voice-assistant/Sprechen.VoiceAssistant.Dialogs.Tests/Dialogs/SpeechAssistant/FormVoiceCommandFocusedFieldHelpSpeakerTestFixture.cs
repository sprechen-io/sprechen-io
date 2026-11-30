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

    internal static Mock<IFormDialogRuntime> CreateRuntime(Func<FormFieldSnapshot> createField, int index, int total)
    {
        var runtime = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        runtime.SetupGet(item => item.Contract).Returns(CreateContract());
        runtime.SetupGet(item => item.PolitenessLevel).Returns(PolitenessLevel.Formal);
        runtime.Setup(item => item.GetFocusedFieldAsync()).ReturnsAsync(createField());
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
    {
        return new FormFieldSnapshot(
            new FormFieldIdentitySnapshot(fieldId, "variable", "main"),
            new FormFieldPresentationSnapshot(
                "Main",
                "Feld",
                "Hilfetext",
                ImmutableArray.Create("Beispielwert", " "),
                ImmutableArray.Create(
                    new FormChoiceOption("a", "Alpha"),
                    new FormChoiceOption("b", "Beta"))),
            new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));
    }

    internal static FormFieldSnapshot CreateFieldWithoutHelp(string fieldId = "field")
    {
        return new FormFieldSnapshot(
            new FormFieldIdentitySnapshot(fieldId, "variable", "main"),
            new FormFieldPresentationSnapshot(
                "Main",
                "Feld",
                HelpText: null,
                ImmutableArray<string>.Empty,
                ImmutableArray<FormChoiceOption>.Empty),
            new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));
    }

    internal static FormFieldSnapshot CreateFieldWithWhitespaceHelp(string fieldId = "field")
    {
        return new FormFieldSnapshot(
            new FormFieldIdentitySnapshot(fieldId, "variable", "main"),
            new FormFieldPresentationSnapshot(
                "Main",
                "Feld",
                HelpText: "   ",
                ImmutableArray<string>.Empty,
                ImmutableArray<FormChoiceOption>.Empty),
            new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));
    }

    internal static FormFieldSnapshot CreateFieldWithOptionsButNoHelp(string fieldId = "field")
    {
        return new FormFieldSnapshot(
            new FormFieldIdentitySnapshot(fieldId, "variable", "main"),
            new FormFieldPresentationSnapshot(
                "Main",
                "Feld",
                HelpText: null,
                ImmutableArray<string>.Empty,
                ImmutableArray.Create(
                    new FormChoiceOption("a", "Alpha"),
                    new FormChoiceOption("b", "Beta"))),
            new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));
    }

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
