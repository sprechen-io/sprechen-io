using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

/// <summary>
/// Gibt Abschluss, Navigation oder Unterbrechung samt Zustandsdaten an die übergeordnete Assistentensteuerung zurück.
/// </summary>
public sealed record VoiceCommandDialogResult
{
    public bool WasSubmitted => Outcome == EvaluationOutcome.Submitted;

    public bool WasCancelled => Outcome == EvaluationOutcome.Aborted && AbortReason == EvaluationAbortReason.Cancelled;

    public bool WasAbandoned => Outcome == EvaluationOutcome.Aborted && AbortReason == EvaluationAbortReason.Abandoned;

    public bool WasPaused { get; init; }

    public EvaluationOutcome Outcome { get; init; }

    public EvaluationAbortReason? AbortReason { get; init; }

    public string? ApplicationId { get; init; }

    public string? FormId { get; init; }

    public VoiceCommandNavigationKind Navigation { get; init; }

    public string? NavigationFormId { get; init; }

    public string? NavigationLanguageIsoCode { get; init; }

    public PolitenessLevel? NavigationPolitenessLevel { get; init; }

    public bool IsSilentInputRequested { get; init; }

    public FormSilentInputEligibilityProjection? SilentInputEligibility { get; init; }

    public ImmutableDictionary<string, string> ValuesByVariableId { get; init; } =
        ImmutableDictionary.Create<string, string>(StringComparer.Ordinal);

    internal VoiceCommandDialogResult()
    {
    }
}
