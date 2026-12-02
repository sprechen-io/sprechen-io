using System.Text.Json;
using Sprechen.Mda.Contracts.V1.RuntimeArtifacts;
using Sprechen.Mda.Contracts.V1.VoiceCommands;

namespace Sprechen.VoiceAssistant.CommandParsing.Dialogs.SpeechAssistant;

internal static class EmbeddedVoiceCommandCatalog
{
    internal static VoiceCommandCatalog Load(string relativePath, string expectedModelId)
    {
        var json = MdaEmbeddedRuntimeArtifacts.ReadAllBytes(relativePath);
        var catalog = JsonSerializer.Deserialize<VoiceCommandCatalog>(json)
            ?? throw new InvalidOperationException($"Embedded command catalog '{relativePath}' could not be deserialized.");
        if (!string.Equals(catalog.CommandModelId, expectedModelId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Embedded command catalog model mismatch for '{relativePath}'. Expected '{expectedModelId}', got '{catalog.CommandModelId}'.");
        }

        return catalog;
    }

    internal static IReadOnlyList<ResolvedGlobalCommandDefinition> ProjectWorkflowCommands(VoiceCommandCatalog catalog)
    {
        return catalog.Commands
            .Where(command => command.CommandId != default && command.Utterances.Count > 0)
            .Select(command => new ResolvedGlobalCommandDefinition(
                command.CommandId.Value.Trim(),
                command.Utterances,
                command.Enabled is not false,
                new GlobalCommandLanguagePolicy(
                    catalog.SupportedLanguages,
                    catalog.DefaultLanguage,
                    catalog.StrictLocalization)))
            .ToArray();
    }
}
