using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;
using static Sprechen.Speech.TestDoubles.GermanFormOrientationFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormOrientationPromptBuilderTests
{
    [Fact]
    public void BuildOrientationPrompt_ComposesFrameThenGroupsThenProgressThenCommandsPointer()
    {
        var application = CreateApplication();
        var form = application.Forms[0];

        var result = FormOrientationPromptBuilder.BuildOrientationPrompt(
            application,
            form,
            CreateContract(),
            CreateTwoGroupDiscovery(),
            CreateEntryStatus(allFilled: 0, allTotal: 6, groupFilled: 0, groupTotal: 2),
            "de",
            CreateVoiceSettings());

        Assert.StartsWith("Formular Hauptformular.", result, StringComparison.Ordinal);
        Assert.Contains("Es gibt 2 relevante Feldgruppen", result, StringComparison.Ordinal);
        Assert.Contains("Eingabefelder abgeschlossen 0 von 6", result, StringComparison.Ordinal);
        Assert.Contains("welche Befehle", result, StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", result, StringComparison.Ordinal);
        // Der Einstiegstext bleibt auf Formular, Gruppen, Fortschritt und Befehlshinweis
        // begrenzt. Die Erläuterung des Befehlspräfixes gehört zur Hilfe.
        Assert.DoesNotContain("Okay Guide", result, StringComparison.Ordinal);
        Assert.DoesNotContain("{{", result, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildOrientationSegments_SplitsStateFromCommandsPointer()
    {
        var application = CreateApplication();
        var form = application.Forms[0];

        var segments = FormOrientationPromptBuilder.BuildOrientationSegments(
            application,
            form,
            CreateContract(),
            CreateTwoGroupDiscovery(),
            CreateEntryStatus(allFilled: 0, allTotal: 6, groupFilled: 0, groupTotal: 2),
            "de",
            CreateVoiceSettings());

        // Zwei Textsegmente trennen die Zustandsübersicht vom Befehlshinweis.
        // So kann die Sprachausgabe dazwischen pausieren; eine hörbare Pause prüft dieser Test nicht.
        Assert.Equal(2, segments.Count);
        Assert.StartsWith("Formular Hauptformular.", segments[0], StringComparison.Ordinal);
        Assert.Contains("Es gibt 2 relevante Feldgruppen", segments[0], StringComparison.Ordinal);
        Assert.Contains("Eingabefelder abgeschlossen 0 von 6", segments[0], StringComparison.Ordinal);
        Assert.Contains("welche Befehle", segments[1], StringComparison.Ordinal);
        Assert.Contains("Okay Alex Hilfe", segments[1], StringComparison.Ordinal);
        Assert.DoesNotContain("zuerst Okay Alex", segments[1], StringComparison.Ordinal);
        Assert.DoesNotContain("Okay Guide", string.Join(" ", segments), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildOrientationPrompt_ForcesAllFieldsProgress_EvenWhenSettingsConfigureFieldGroupBased()
    {
        var application = CreateApplication();
        var form = application.Forms[0];

        var result = FormOrientationPromptBuilder.BuildOrientationPrompt(
            application,
            form,
            CreateContract(),
            CreateTwoGroupDiscovery(),
            CreateEntryStatus(allFilled: 0, allTotal: 6, groupFilled: 3, groupTotal: 3),
            "de",
            CreateVoiceSettings(progressBasis: ProgressCalculationBasis.FieldGroupBased));

        Assert.Contains("Eingabefelder abgeschlossen 0 von 6", result, StringComparison.Ordinal);
        Assert.DoesNotContain("3 von 3", result, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildOrientationPrompt_WhenStatusNull_ReturnsEmpty()
    {
        var application = CreateApplication();
        var form = application.Forms[0];

        var result = FormOrientationPromptBuilder.BuildOrientationPrompt(
            application,
            form,
            CreateContract(),
            CreateTwoGroupDiscovery(),
            status: null!,
            "de",
            CreateVoiceSettings());

        Assert.Equal(string.Empty, result);
    }
}
