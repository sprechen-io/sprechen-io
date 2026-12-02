using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

internal abstract class PreferenceChangeVoiceCommandDialog(
    ImmutableDictionary<string, string> preservedValuesByVariableId) : IVoiceCommandDialog
{
    private readonly ImmutableDictionary<string, string> _preservedValuesByVariableId = preservedValuesByVariableId
        ?? throw new ArgumentNullException(nameof(preservedValuesByVariableId));
    private readonly List<(string LanguageCode, ImmutableDictionary<string, string> InitialValuesByVariableId)> _executions = [];

    public IReadOnlyList<(string LanguageCode, ImmutableDictionary<string, string> InitialValuesByVariableId)> Executions => _executions;

    public async Task<VoiceCommandDialogResult> ExecuteAsync(
        string languageCode,
        string applicationId,
        string? formId,
        SpeechAssistantApplicationSessionState applicationSession,
        IReadOnlyDictionary<string, string> initialValuesByVariableId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(applicationSession);
        ArgumentNullException.ThrowIfNull(initialValuesByVariableId);

        var normalizedLanguageCode = IsoCode.TryNormalizeIso6391(languageCode)
            ?? throw new InvalidOperationException("Expected normalized ISO 639-1 language code.");
        var valuesSnapshot = initialValuesByVariableId.ToImmutableDictionary(StringComparer.Ordinal);

        _executions.Add((normalizedLanguageCode, valuesSnapshot));

        if (_executions.Count == 1)
        {
            return ChangePreference(applicationId, formId, _preservedValuesByVariableId);
        }

        await SpeakFeedbackAsync(normalizedLanguageCode, cancellationToken).ConfigureAwait(false);
        return VoiceCommandLifecycleResults.Abandoned(applicationId, formId, valuesSnapshot);
    }

    protected abstract VoiceCommandDialogResult ChangePreference(
        string applicationId,
        string? formId,
        ImmutableDictionary<string, string> preservedValuesByVariableId);

    protected abstract Task SpeakFeedbackAsync(string languageCode, CancellationToken cancellationToken);
}
