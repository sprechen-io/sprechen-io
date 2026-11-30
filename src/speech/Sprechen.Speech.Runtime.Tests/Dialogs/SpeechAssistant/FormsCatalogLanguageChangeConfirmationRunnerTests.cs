using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestInput;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestTurn;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormsCatalogLanguageChangeTestWorkflow;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(FormsCatalogLanguageChangeTestCollection.Name)]
public sealed class FormsCatalogLanguageChangeConfirmationRunnerTests
{
    [Theory]
    [InlineData("it", "si")]
    [InlineData("it", "corretto")]
    [InlineData("fr", "oui")]
    [InlineData("es", "si")]
    public async Task ConfirmAsync_WhenTheAnswerIsGivenInTheTargetLanguage_Confirms(
        string targetIsoCode,
        string transcript)
    {
        // Die angebotene Sprache wird mit Eigenbezeichnung in dieser Sprache bestätigt; die Antwort darf ebenfalls in ihr erfolgen.
        var speechClient = new ScriptedSpeechInputClient();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var workflow = CreateLanguageChangeWorkflow();
        var runner = CreateConfirmationRunner(speechClient, textToSpeechPlayer, workflow: workflow);
        var context = CreateTurnContext(maxRetries: 2);

        await EnqueueTranscriptAsync(speechClient, transcript);

        var result = await runner.ConfirmAsync(context, targetIsoCode, CancellationToken.None);

        Assert.Equal(FormsCatalogLanguageChangeDecision.Confirmed, result);
        var spokenCalls = textToSpeechPlayer.Calls.ToArray();
        Assert.Equal(targetIsoCode, spokenCalls[0].LanguageCode);
        Assert.Contains(workflow.GetEndonym(targetIsoCode), spokenCalls[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConfirmAsync_WhenTheAnswerIsGivenInTheSessionLanguage_StillConfirms()
    {
        // Auch Ja/Nein in der bisherigen Sitzungssprache bleibt zulässig. Deren Wörter
        // werden zusätzlich als Erkennungshinweise übertragen, während die Erkennung in der Zielsprache läuft.
        var speechClient = new ScriptedSpeechInputClient();
        var runner = CreateConfirmationRunner(speechClient, new RecordingTextToSpeechPlayer());
        var context = CreateTurnContext(maxRetries: 2);

        await EnqueueTranscriptAsync(speechClient, "ja");

        var result = await runner.ConfirmAsync(context, "it", CancellationToken.None);

        Assert.Equal(FormsCatalogLanguageChangeDecision.Confirmed, result);

        var request = Assert.Single(speechClient.SpeechToTextCalls);
        Assert.Equal("it", request.LanguageCode);
        Assert.NotNull(request.Keyterms);
        Assert.Contains("ja", request.Keyterms!.Terms, StringComparer.Ordinal);
        Assert.Contains("nein", request.Keyterms!.Terms, StringComparer.Ordinal);
    }
}
