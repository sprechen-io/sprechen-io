using Microsoft.Extensions.Logging;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.ModelRuntime.PromptTemplates;
using Sprechen.Speech.State;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant.Logging;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Führt vor dem Hoststart die Sprachauswahl, den optionalen Studieneinstieg
/// und die Einführungsansagen aus.
/// </summary>
internal sealed class SpeechAssistantSessionEntry
{
    private readonly SpeechAssistantSetupDependencies _setupDependencies;
    private readonly SpeechAssistantInteractionDependencies _interactionDependencies;
    private readonly SpeechAssistantLanguageInitializer _languageInitializer;
    private readonly SpeechAssistantSessionOnboardingAnnouncer _onboardingAnnouncer;
    private readonly SessionEntryLanguageOfferTurn _languageOfferTurn;
    private readonly StudyDirectEntry _studyDirectEntry;

    public SpeechAssistantSessionEntry(SpeechAssistantContext context)
    {
        _setupDependencies = context.SetupDependencies;
        _interactionDependencies = context.InteractionDependencies;
        _languageInitializer = new SpeechAssistantLanguageInitializer(_setupDependencies);
        _onboardingAnnouncer = new SpeechAssistantSessionOnboardingAnnouncer(
            _setupDependencies,
            _interactionDependencies);
        _languageOfferTurn = SessionEntryLanguageOfferTurn.Create(context);
        _studyDirectEntry = new StudyDirectEntry(
            _setupDependencies.FormsCatalogDataClient,
            _setupDependencies.OperationalProbeSession,
            _setupDependencies.StudyTelemetryContext);
    }

    /// <returns>Die vorbereitete Sitzung oder <see langword="null"/> nach einem Abbruch am Einstieg.</returns>
    public async ValueTask<PreparedSpeechAssistantSession?> PrepareAsync(CancellationToken cancellationToken)
    {
        var probeContext = _studyDirectEntry.CurrentProbeContext();
        var initialIsoCode = await _languageInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);
        var entryOutcome = await _languageOfferTurn
            .DecideLanguageAsync(initialIsoCode, cancellationToken)
            .ConfigureAwait(false);
        if (entryOutcome.Cancelled)
        {
            await SpeakEntryCancelledAsync(entryOutcome.ContinueInIsoCode, cancellationToken).ConfigureAwait(false);
            return null;
        }

        var selectedIsoCode = entryOutcome.ContinueInIsoCode;
        var studyBind = await _studyDirectEntry
            .TryBindAsync(
                !string.IsNullOrWhiteSpace(_setupDependencies.StudyTelemetryContext.ParticipantId) || probeContext is not null,
                probeContext,
                selectedIsoCode,
                cancellationToken)
            .ConfigureAwait(false);

        if (studyBind is not null)
        {
            var announcement = FormDialogFlowPromptTextResolver.GetStudyEntryStudyAnnouncementPrompt(
                selectedIsoCode,
                studyBind.ApplicationDisplayName);
            await _interactionDependencies.TextToSpeechPlayer
                .SpeakAsync(announcement, selectedIsoCode, cancellationToken)
                .ConfigureAwait(false);
        }

        await _onboardingAnnouncer.AnnounceOnceAsync(selectedIsoCode, cancellationToken).ConfigureAwait(false);
        return new PreparedSpeechAssistantSession(selectedIsoCode, studyBind?.Session);
    }

    /// <summary>
    /// Versucht, den Abbruch am Einstieg und die Möglichkeit eines erneuten Starts
    /// in der Sitzungssprache anzusagen. Gewöhnliche Wiedergabefehler werden protokolliert
    /// und ändern den entschiedenen Abbruch nicht. Abbruch- und Pausensignale werden weitergegeben.
    /// </summary>
    private async ValueTask SpeakEntryCancelledAsync(string isoCode, CancellationToken cancellationToken)
    {
        try
        {
            var politenessLevel = _setupDependencies.UserLanguageState.SelectedPolitenessLevel
                ?? PolitenessLevel.Formal;
            var segment = SessionLanguageOfferPromptTextResolver.GetCancelledSegment(isoCode, politenessLevel);
            await _interactionDependencies.TextToSpeechPlayer
                .SpeakAsync(segment.Text, segment.IsoCode, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not VoiceInputPausedException)
        {
            _interactionDependencies.Logger.LogWarning(
                OrchestrationLogEvents.SessionEntryLanguageDecisionUnavailable,
                ex,
                "Session-entry cancel acknowledgment could not be spoken in {IsoCode}; the cancel stands.",
                isoCode);
        }
    }
}

internal sealed record PreparedSpeechAssistantSession(string SelectedIsoCode, StudySession? StudySession);
