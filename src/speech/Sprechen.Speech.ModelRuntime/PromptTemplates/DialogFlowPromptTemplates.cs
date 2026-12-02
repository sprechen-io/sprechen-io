using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.ModelRuntime.PromptTemplates;

/// <summary>Setzt Werte in die vom Dialogmodell gewählte Vorlage ein.</summary>
internal static class DialogFlowPromptTemplates
{
    internal static string ResolvePolitenessVariantPrompt(
        string isoCode,
        string promptId,
        PolitenessLevel politenessLevel,
        IReadOnlyDictionary<string, string?> templateParameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(isoCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(promptId);
        ArgumentNullException.ThrowIfNull(templateParameters);

        // Der Katalog wählt Höflichkeitsvariante oder Grundvorlage aus.
        // Hier werden nur die Parameter in die gelieferte Vorlage eingesetzt.
        if (!VoiceInterfaceModelCatalog.Resources.TryGetPromptTemplate(promptId, isoCode, politenessLevel, out var template))
        {
            throw new InvalidOperationException($"Prompt template '{promptId}' is missing for '{isoCode}'.");
        }

        return PromptTemplateFormatter.Apply(template, templateParameters);
    }

    internal static string ResolvePrompt(
        string isoCode,
        string promptId,
        IReadOnlyDictionary<string, string?> templateParameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(isoCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(promptId);
        ArgumentNullException.ThrowIfNull(templateParameters);

        if (!VoiceInterfaceModelCatalog.Resources.TryGetPromptTemplate(promptId, isoCode, out var template))
        {
            throw new InvalidOperationException($"Prompt template '{promptId}' is missing for '{isoCode}'.");
        }

        return PromptTemplateFormatter.Apply(template, templateParameters);
    }
}
