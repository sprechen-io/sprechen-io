using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandAmbiguityTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandAmbiguityLabelResolverTests
{
    private readonly FormVoiceCommandAmbiguityLabelResolver _resolver = new();

    [Fact]
    public void Resolve_WhenCommandLabelExists_ReturnsLocalizedLabel()
    {
        var context = CreateFreeTextContext();
        var interpretation = CreateAmbiguousTextInterpretation(
            parsedCommandId: GlobalCommandIds.Next,
            trimmedTranscript: GlobalCommandIds.Next,
            inputTranscript: GlobalCommandIds.Next,
            hasExplicitCommandPrefix: false);

        var label = _resolver.Resolve(context, interpretation);

        Assert.False(string.IsNullOrWhiteSpace(label));
        Assert.NotEqual(GlobalCommandIds.Next, label);
    }

    [Fact]
    public void Resolve_WhenCommandLabelIsMissing_ReturnsCommandId()
    {
        var context = CreateFreeTextContext();
        const string commandId = "custom-command";
        var interpretation = CreateAmbiguousTextInterpretation(
            parsedCommandId: commandId,
            trimmedTranscript: commandId,
            inputTranscript: commandId,
            hasExplicitCommandPrefix: false);

        var label = _resolver.Resolve(context, interpretation);

        Assert.Equal("custom-command", label);
    }
}
