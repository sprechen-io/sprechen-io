using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class SpeechAssistantTraceCorrelationIdFlowTests
{
    [Fact]
    public async Task WakeWordActivatedFlow_PropagatesActivationCorrelationIdAcrossActivatedTurnTraceEntries()
    {
        var speechClient = new ScriptedSpeechInputClient();
        await SpeechAssistantWorkflowFixture.EnqueueUtteranceAsync(speechClient, "Okay Alpha");

        var trace = new RecordingSpeechAssistantTrace();
        var dialogs = new ActivatedTurnTraceDialogs();

        var context = SpeechAssistantContextTestFactory.Create(
            new NoOpClientMessageBus().Signals,
            SpeechAssistantContextTestFactory.CreateSetup(
                new UserLanguageState(),
                Mock.Of<IUserLanguageSettingsWorkflow>()),
            new(speechClient, speechClient, speechClient),
            new(new NoOpTextToSpeechPlayer(), new NoOpEarconPlayer()),
            SpeechAssistantContextTestFactory.CreateWakeDetection(new FixedWakeWordProvider(["Okay"])),
            dialogs.Dependencies,
            new(NullLogger<SpeechAssistantService>.Instance, trace));

        await using var host = DialogHostFactory.Create<SpeechAssistantEvent>();
        await host.StartAsync(
            DialogFlowFactory.CreateReducerFlow(SpeechAssistantState.Initial, new SpeechAssistantReducer(), context),
            CancellationToken.None);

        await host.DispatchToActiveAsync(new SpeechAssistantLanguageSelectedEvent("de"), DispatchMode.Interrupt, CancellationToken.None);
        await dialogs.VoiceCommandCalled.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.NotEmpty(trace.Entries);
        Assert.Contains(trace.Entries, entry => entry.Scope == SpeechAssistantTraceScope.WakeWordEffect);
        Assert.Contains(trace.Entries, entry => entry.Scope == SpeechAssistantTraceScope.FormsCatalogEffect);
        Assert.Contains(trace.Entries, entry => entry.Scope == SpeechAssistantTraceScope.VoiceCommandEffect);

        var activatedTurnCorrelationIds = trace.Entries
            .Where(entry =>
                entry.Scope == SpeechAssistantTraceScope.FormsCatalogEffect
                || entry.Scope == SpeechAssistantTraceScope.VoiceCommandEffect)
            .Select(entry => entry.CorrelationId)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var activatedTurnCorrelationId = Assert.Single(activatedTurnCorrelationIds);
        Assert.Contains(
            trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.WakeWordEffect
                && entry.CorrelationId == activatedTurnCorrelationId
                && entry.Message == "Wake word detected with inline command.");
    }
}
