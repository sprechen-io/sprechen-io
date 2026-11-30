using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormsCatalogLanguageChangeTestWorkflow
{
    internal static FormsCatalogLanguageChangeConfirmationRunner CreateConfirmationRunner(
        ScriptedSpeechInputClient speechClient,
        RecordingTextToSpeechPlayer textToSpeechPlayer,
        RecordingSpeechAssistantTrace? trace = null,
        FormsCatalogLanguageChangeWorkflow? workflow = null)
        => new(
            CreateSpeechTurnRunner(speechClient, textToSpeechPlayer),
            CreateIntentParser(),
            workflow ?? CreateLanguageChangeWorkflow(),
            trace ?? new RecordingSpeechAssistantTrace());

    internal static SelectionDialogSpeechTurnRunner CreateSpeechTurnRunner(
        ScriptedSpeechInputClient speechClient,
        RecordingTextToSpeechPlayer textToSpeechPlayer)
        => new(
            new NoOpClientMessageBus().Signals,
            speechClient,
            speechClient,
            new SpeechRecognitionWorker(speechClient),
            textToSpeechPlayer,
            NullLogger<SelectionDialogSpeechTurnRunner>.Instance);

    internal static FormsCatalogLanguageChangeWorkflow CreateLanguageChangeWorkflow(
        IUserLanguageSelectionWriter? languageSelectionWriter = null)
        => new(
            languageSelectionWriter ?? Mock.Of<IUserLanguageSelectionWriter>(),
            new LanguageChangeTargetResolver(VoiceInterfaceLanguageCatalog.CreateDefault()));

    internal static FormsCatalogIntentParser CreateIntentParser()
        => new(new FormsCatalogIntentMatcher(), CatalogIntentParserFixtures.LanguageTargets, CatalogIntentParserFixtures.LanguageCatalog);
}
