using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Speech.App.Contracts.Dialogs.SpeechAssistant;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Erzeugt einen Formularlauf aus Vertragskontext, Sitzungskennung und Transkriptparser.
/// Übernimmt außerdem die Rückmeldung für den Schutz vor endlosen Regelabläufen.
/// </summary>
internal sealed class FormDialogRuntimeFactory : IFormDialogRuntimeFactory
{
    private readonly IFormTranscriptParser _transcriptParser;

    public FormDialogRuntimeFactory(IFormTranscriptParser transcriptParser)
    {
        _transcriptParser = transcriptParser ?? throw new ArgumentNullException(nameof(transcriptParser));
    }

    public IFormDialogRuntime Create(
        IFormDialogRuntimeContext context,
        string sessionId,
        IFormRuleLoopGuardFeedback loopGuardFeedback)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentNullException.ThrowIfNull(loopGuardFeedback);

        return Create(
            context.Contract,
            context.IsoCode,
            context.ValuesByVariableId,
            context.VoiceSettings.GetPolitenessLevel(),
            sessionId.Trim(),
            loopGuardFeedback);
    }

    internal FormInterpreterRuntimeOwner Create(
        FormContract contract,
        string isoCode,
        IReadOnlyDictionary<string, string> valuesByVariableId,
        PolitenessLevel politenessLevel,
        string? sessionId,
        IFormRuleLoopGuardFeedback loopGuardFeedback)
    {
        var composition = FormRuntimeCompositionFactory.Create(
            contract, isoCode, politenessLevel, _transcriptParser, valuesByVariableId, loopGuardFeedback);
        return new FormInterpreterRuntimeOwner(composition, sessionId);
    }
}


