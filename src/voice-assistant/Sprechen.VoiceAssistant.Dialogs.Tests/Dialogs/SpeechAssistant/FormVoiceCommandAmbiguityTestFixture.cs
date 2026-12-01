using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandAmbiguityTestFixture
{
    internal static FormVoiceCommandContext CreateFreeTextContext()
    {
        const string formDisplayName = "Formular";
        var contract = NameFieldFormTestFixture.CreateMinimalContract(formDisplayName: formDisplayName);

        return NameFieldFormTestFixture.CreateContext(
            contract,
            new VoiceDialogSettings(),
            sharedAdoptions: [],
            formDisplayName: formDisplayName,
            includeCatalogDescriptions: false);
    }

    internal static FormVoiceCommandTranscriptInterpretation CreateAmbiguousTextInterpretation(
        string parsedCommandId,
        string trimmedTranscript,
        string inputTranscript,
        bool hasExplicitCommandPrefix)
        => new(
            new FormVoiceCommandTranscriptSource(trimmedTranscript, inputTranscript, hasExplicitCommandPrefix),
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: true,
                ParsedCommandId: parsedCommandId,
                ParsedCommandArgument: null,
                CommandSignalClass: CommandSignalClass.Ambiguous),
            new FormVoiceCommandInterpretationMode(
                IsTextField: true,
                IsLiteralMode: false,
                IsDigitsMode: false,
                ShouldExecuteParsedCommand: false,
                ShouldExecuteParsedCommandInDigitsMode: false));
}
