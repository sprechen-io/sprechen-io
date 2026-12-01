using Sprechen.Mda.Contracts.V1.Catalog;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormDiscoveryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandDiscoveryHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenFieldGroupListCommand_SpeaksRelevantFieldGroups()
    {
        var context = CreateContext(GlobalCommandIds.FieldGroupList);

        var prompt = await ObservePromptAsync(context);

        Assert.Contains("Es gibt 2 relevante Feldgruppen", prompt);
        Assert.Contains("Nummer 1 ist Persönliche Daten", prompt);
        Assert.Contains("Nummer 2 ist Adresse", prompt);
    }

    [Fact]
    public async Task HandleAsync_WhenFieldListCommand_SpeaksFieldsOfCurrentFieldGroup()
    {
        var context = CreateContext(GlobalCommandIds.FieldList);

        Assert.True(await context.Interpreter.TryNavigateToFieldGroupAsync("address"));

        var prompt = await ObservePromptAsync(context);

        Assert.Contains("In der Feldgruppe Adresse gibt es 2 relevante Felder", prompt);
        Assert.Contains("Nummer 1 ist Straße", prompt);
        Assert.Contains("Nummer 2 ist Hausnummer", prompt);
    }

    private static FormVoiceCommandGlobalCommandContext CreateContext(string commandId)
        => FormVoiceCommandContextFixture.CreateGermanFormContext(
            commandId,
            CreateDiscoveryContract(),
            new EvaluationSession("discovery-session", EvaluationChannel.Voice, "test-app", "form-1"));

    private static async Task<string> ObservePromptAsync(FormVoiceCommandGlobalCommandContext context)
    {
        var speechService = new RecordingSpeechService();
        var handler = new FormVoiceCommandDiscoveryHandler(speechService);

        await handler.HandleAsync(context, CancellationToken.None);

        return Assert.Single(speechService.Calls).Text;
    }
}
