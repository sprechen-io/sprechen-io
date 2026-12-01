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

    internal static ContractProjections CreateVoiceProjections(params (string PromptId, string DeText)[] prompts)
        => new()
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
        };

    private static FormContract CreateContract(
        List<string> supportedLanguages,
        (string PromptId, string DeText)[] prompts)
        => new()
        {
            SupportedLanguages = supportedLanguages,
            DefaultLanguage = "de",
            Projections = CreateVoiceProjections(prompts)
        };
}
