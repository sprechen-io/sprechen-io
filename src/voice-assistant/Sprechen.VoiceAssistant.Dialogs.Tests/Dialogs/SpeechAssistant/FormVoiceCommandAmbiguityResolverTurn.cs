using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandAmbiguityResolverTurn
{
    private readonly FormVoiceCommandContext _context;
    private readonly FormVoiceCommandStateTracker _stateTracker;
    private readonly EvaluationSession _session;

    internal FormVoiceCommandAmbiguityResolverTurn()
    {
        const string formDisplayName = "Form 1";
        var contract = NameFieldFormTestFixture.CreateMinimalContract(formDisplayName: formDisplayName);
        _context = NameFieldFormTestFixture.CreateContext(
            contract, new VoiceDialogSettings(), sharedAdoptions: [], formDisplayName: formDisplayName);
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        _stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, CreateSession());
        _session = CreateSession();
    }

    internal Task<AmbiguityResolutionResult> ResolveAsync(
        FormVoiceCommandAmbiguityResolver resolver,
        FormVoiceCommandTranscriptInterpretation interpretation,
        CancellationToken cancellationToken)
        => resolver.ResolveAsync(_context, _session, _stateTracker, interpretation, cancellationToken);

    private static EvaluationSession CreateSession()
        => new("session-test", EvaluationChannel.Voice, "app", "app/current");
}
