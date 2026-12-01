using Sprechen.Voice.App.Services;

namespace Sprechen.Voice.App.Tests.Services;

[Collection(nameof(VoiceSettingsCopyTests))]
public sealed class VoiceStartControlCopyTests
{
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public void StartControlCopy_HasAccessibleNameAndInstructionForEverySupportedLanguage(string isoCode)
    {
        var copy = new VoiceSettingsCopy();

        var accessibleName = copy.Chrome.GetStartControlAccessibleName(isoCode);
        var instruction = copy.Chrome.GetStartControlInstruction(isoCode);

        // Der Name der Startschaltfläche und die anfängliche Anleitung erfüllen unterschiedliche Zwecke.
        // Deshalb sollen sie nicht denselben Text verwenden.
        Assert.False(string.IsNullOrWhiteSpace(accessibleName));
        Assert.False(string.IsNullOrWhiteSpace(instruction));
        Assert.NotEqual(accessibleName, instruction);
    }

    [Fact]
    public void StartControlCopy_IsDisplayLanguageSpecificAndStatesTheStartAction()
    {
        var copy = new VoiceSettingsCopy();

        Assert.Equal("Sprachassistent starten - zum Starten aktivieren", copy.Chrome.GetStartControlAccessibleName("de"));
        Assert.Equal("Start voice assistant - activate to begin", copy.Chrome.GetStartControlAccessibleName("en"));
        Assert.NotEqual(
            copy.Chrome.GetStartControlAccessibleName("de"),
            copy.Chrome.GetStartControlAccessibleName("en"));
        Assert.NotEqual(
            copy.Chrome.GetStartControlInstruction("de"),
            copy.Chrome.GetStartControlInstruction("en"));
    }
}
