using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormPromptTestContract
{
    internal static FormContract CreateNavigationPromptContract(string promptId, string deText)
        => CreateContract(["de", "en"], [(promptId, deText)]);

    internal static FormContract CreatePromptContract(string promptId, string deText)
        => CreatePromptContract([(promptId, deText)]);

    internal static FormContract CreatePromptContract(params (string PromptId, string DeText)[] prompts)
        => CreateContract(["de", "en", "fr", "es", "it"], prompts);

    private static FormContract CreateContract(
        List<string> supportedLanguages,
        (string PromptId, string DeText)[] prompts)
    {
        return new FormContract
        {
            SupportedLanguages = supportedLanguages,
            DefaultLanguage = "de",
            Projections = new ContractProjections
            {
                Voice = new VoiceProjection
                {
                    Hints = new VoiceHintsDefinition
                    {
                        Prompts = [.. prompts.Select(prompt => new VoicePrompt
                        {
                            PromptId = prompt.PromptId,
                            Text = new LocalizedText
                            {
                                ["de"] = prompt.DeText
                            }
                        })]
                    }
                }
            }
        };
    }
}
