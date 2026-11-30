using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.LanguageContracts;
using Sprechen.Speech.ModelRuntime.Services;

namespace Sprechen.Speech.TestDoubles;

internal sealed class InMemoryUserLanguageSettingsWorkflow(
    IUserLanguageState userLanguageState,
    IUserLanguageSettingsStore settingsStore) :
    IUserLanguageSelectionWriter,
    IUserLanguageSettingsWorkflow
{
    public ValueTask SaveEntryOfferHeardAsync(string isoCode, CancellationToken cancellationToken)
        // Den Marker gezielt ändern, ohne die übrigen Spracheinstellungen vorher zu lesen und vollständig zurückzuschreiben.
        => settingsStore.SetEntryOfferHeardAsync(isoCode, cancellationToken);

    public async ValueTask<string?> ReadEntryOfferHeardIsoCodeAsync(CancellationToken cancellationToken)
        => (await settingsStore.GetAsync(cancellationToken).ConfigureAwait(false)).EntryOfferHeardIsoCode;

    public async ValueTask<UserLanguageSettings> SaveSelectedLanguageAsync(
        string? selectedIsoCode,
        CancellationToken cancellationToken)
    {
        var isoCode = NormalizeIsoCode(selectedIsoCode);
        var politenessLevel = ResolvePolitenessLevel(isoCode, userLanguageState.SelectedPolitenessLevel);
        return await SaveSettingsAsync(isoCode, politenessLevel, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<UserLanguageSettings> SaveSelectedPolitenessAsync(
        PolitenessLevel? selectedPolitenessLevel,
        CancellationToken cancellationToken)
    {
        var isoCode = NormalizeIsoCode(userLanguageState.SelectedIsoCode);
        var politenessLevel = ResolvePolitenessLevel(isoCode, selectedPolitenessLevel);
        return await SaveSettingsAsync(isoCode, politenessLevel, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask<UserLanguageSettings> SaveSettingsAsync(
        string isoCode,
        PolitenessLevel? politenessLevel,
        CancellationToken cancellationToken)
    {
        var heardIn = (await settingsStore.GetAsync(cancellationToken).ConfigureAwait(false))
            .EntryOfferHeardIsoCode;
        var settings = new UserLanguageSettings(isoCode, politenessLevel, heardIn);
        await settingsStore.SetAsync(settings, cancellationToken).ConfigureAwait(false);
        userLanguageState.SetSelectedIsoCode(isoCode);
        userLanguageState.SetSelectedPolitenessLevel(politenessLevel);
        return settings;
    }

    internal static string NormalizeIsoCode(string? isoCode)
    {
        return string.IsNullOrWhiteSpace(isoCode)
            ? VoiceInterfaceModelCatalog.DefaultLanguage
            : isoCode.Trim().ToLowerInvariant();
    }

    internal static PolitenessLevel? ResolvePolitenessLevel(string isoCode, PolitenessLevel? selectedPolitenessLevel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(isoCode);

        if (!VoiceInterfaceModelCatalog.Lexicon.Politeness.HasProfile(isoCode))
        {
            return null;
        }

        return selectedPolitenessLevel ?? PolitenessLevel.Formal;
    }

    internal static PolitenessLevel? ParsePolitenessLevel(string isoCode, string? selectedPolitenessValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(isoCode);

        if (!VoiceInterfaceModelCatalog.Lexicon.Politeness.HasProfile(isoCode))
        {
            return null;
        }

        return string.Equals(selectedPolitenessValue?.Trim(), "informal", StringComparison.OrdinalIgnoreCase)
            ? PolitenessLevel.Informal
            : PolitenessLevel.Formal;
    }

    internal static string ToPolitenessValue(string isoCode, PolitenessLevel? selectedPolitenessLevel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(isoCode);

        if (!VoiceInterfaceModelCatalog.Lexicon.Politeness.HasProfile(isoCode))
        {
            return string.Empty;
        }

        return selectedPolitenessLevel == PolitenessLevel.Informal
            ? "informal"
            : "formal";
    }
}
