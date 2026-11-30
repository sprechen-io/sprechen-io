using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;
using Xunit;
using static Sprechen.Speech.TestDoubles.GermanFormOrientationFixture;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Trennung zwischen kurzem Einstiegshinweis und ausführlichem Hinweis zum Befehlsanker.
/// Die Orientierung enthält die Einladung zum Auflisten von Befehlen; der separate Hilfetext erklärt weiterhin den Anker.
/// </summary>
public sealed class FormOrientationTrimTests
{
    [Fact]
    public void Orientation_OmitsAnchorHint_While_Help_Retains_It()
    {
        var application = CreateApplication();
        var form = application.Forms[0];
        var contract = CreateContract();

        var orientation = FormOrientationPromptBuilder.BuildOrientationPrompt(
            application,
            form,
            contract,
            CreateTwoGroupDiscovery(),
            CreateEntryStatus(allFilled: 0, allTotal: 6, groupFilled: 0, groupTotal: 2),
            "de",
            CreateVoiceSettings());
        var helpAnchorHint = FormCommandAnchorHintPromptBuilder.BuildPrompt(contract, "de", PolitenessLevel.Formal);

        // Die Orientierung nennt den Hilfe-Befehl und die Befehlsliste, aber nicht den vollständigen Ankerhinweis.
        Assert.DoesNotContain(helpAnchorHint, orientation, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", orientation, StringComparison.Ordinal);
        Assert.Contains("Okay Alex welche Befehle", orientation, StringComparison.Ordinal);

        Assert.Contains("Okay Alex", helpAnchorHint, StringComparison.Ordinal);
    }
}
