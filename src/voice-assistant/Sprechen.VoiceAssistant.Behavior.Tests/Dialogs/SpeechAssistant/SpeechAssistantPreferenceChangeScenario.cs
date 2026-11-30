using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantPreferenceChangeScenario
{
    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);
    internal static readonly ImmutableDictionary<string, string> PreservedValues =
        ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase).Add("city", "Berlin");

    private readonly SpeechAssistantEndToEndFixture fixture = new();
    private readonly SpeechAssistantSelectionEndToEndHarness harness;

    internal SpeechAssistantPreferenceChangeScenario(PolitenessLevel? initialPoliteness)
    {
        harness = new SpeechAssistantSelectionEndToEndHarness(fixture, initialPoliteness);
    }

    internal UserLanguageState UserLanguageState => harness.UserLanguageState;
    internal QueuedSpeechInputClient SpeechInputClient => harness.SpeechInputClient;
    internal RecordingTextToSpeechPlayer TextToSpeechPlayer { get; } = new();

    internal Task EnqueueSpeechAsync(int recordingCount, params (string Text, int? ConfidencePercent)[] transcripts)
        => harness.EnqueueSessionEntryAndUtterancesAsync(recordingCount, transcripts);

    internal SpeechAssistantService CreateAssistant(PreferenceChangeVoiceCommandDialog dialog)
        => new(harness.CreateContext(
            TextToSpeechPlayer,
            new NoOpEarconPlayer(),
            new FixedFormsCatalogDialog("test-app", "Test Application", 1, "main-form"),
            new FixedFormSelectionDialog("main-form"),
            dialog));

    internal async Task StartAndWaitForSpokenAsync(SpeechAssistantService assistant, string text, string language)
    {
        await assistant.StartAsync(CancellationToken.None);
        await fixture.WaitUntilAsync(
            () => TextToSpeechPlayer.Calls.Any(call => call.Text == text && call.LanguageCode == language),
            EndToEndTimeout);
    }

    internal static void AssertDialogRestarted(PreferenceChangeVoiceCommandDialog dialog, string restartedLanguage)
    {
        Assert.Equal(2, dialog.Executions.Count);
        Assert.Equal("de", dialog.Executions[0].LanguageCode);
        Assert.Equal(restartedLanguage, dialog.Executions[1].LanguageCode);
        Assert.Equal("Berlin", dialog.Executions[1].InitialValuesByVariableId["city"]);
    }
}
