using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogAnchoredHelpTests
{
    // Auch nach unsicherer Buchstabierung muss verankerte Hilfe den Einstieg wieder ermöglichen, ohne eine falsche Nichtverstehensmeldung.
    [Fact]
    public async Task ExecuteAsync_WhenAnchoredHelpAnswersTheSpellingEscalation_HelpSoundsAndTheFieldCompletes()
    {
        var (dialog, _, tts, _, _) = await ArrangeOneFieldDialogAsync(
            () => CreateInputModeContract(InputModes.Voice, InputModes.Keyboard),
            async speechClient =>
            {
                await EnqueueUtterancesAsync(speechClient, 8);
                speechClient.Queue.EnqueueTranscript("befehl buchstabieren an");
                speechClient.Queue.EnqueueTranscript("a wie anton", 40);
                speechClient.Queue.EnqueueTranscript("fertig");
                speechClient.Queue.EnqueueTranscript("befehl hilfe");
                speechClient.Queue.EnqueueTranscript("b wie berta", 90);
                speechClient.Queue.EnqueueTranscript("fertig");
                speechClient.Queue.EnqueueTranscript("übernehmen");
                speechClient.Queue.EnqueueTranscript("absenden");
            });

        var result = await ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);

        var spoken = tts.Calls.Select(call => call.Text).ToList();
        var joined = string.Join(" || ", spoken);
        Assert.True(result.WasSubmitted, $"Prompts={joined}");
        Assert.Equal("b", result.ValuesByVariableId["name"]);

        Assert.Equal(
            1,
            spoken.Count(text => text.Contains("möglicherweise falsch verstanden", StringComparison.Ordinal)));
        var escalationIndex = spoken.FindIndex(text => text.Contains("möglicherweise falsch verstanden", StringComparison.Ordinal));
        var helpIndex = spoken.FindIndex(escalationIndex + 1, text => text.Contains("welche Befehle", StringComparison.Ordinal));
        Assert.True(helpIndex > escalationIndex, $"help must follow the escalation readback. Prompts={joined}");
        Assert.DoesNotContain(spoken, text => text.Contains("nicht verstanden", StringComparison.Ordinal));
    }
}
