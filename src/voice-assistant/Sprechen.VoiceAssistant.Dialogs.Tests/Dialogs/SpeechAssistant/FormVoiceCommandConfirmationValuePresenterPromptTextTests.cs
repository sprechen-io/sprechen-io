using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmationValuePresenterData;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmationValuePresenterFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandConfirmationValuePresenterTests))]
public sealed class FormVoiceCommandConfirmationValuePresenterPromptTextTests
{
    [Theory]
    [InlineData("de", "keine")]
    [InlineData("en", "none")]
    [InlineData("fr", "aucune")]
    [InlineData("es", "ninguna")]
    [InlineData("it", "nessuna")]
    public async Task BuildAsync_WhenOptionalSetWasCompletedEmpty_ReadsBackLocalizedEmptySelectionWord(
        string isoCode,
        string expectedEmptyWord)
    {
        // Eine gespeicherte leere Auswahl soll mit dem sprachabhängigen Wort
        // für keine Auswahl in der Bestätigungsfrage erscheinen.
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var options = ChannelOptions(isoCode);
        var turnContext = CreateTurnContext(
            CreateTypedField(ValueTypeKinds.Set, options, speakValueInConfirmation: true),
            capturedValue: string.Empty,
            configurePrivacy: _ => { },
            isoCode: isoCode);

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest(string.Empty),
            CancellationToken.None);

        Assert.Equal(expectedEmptyWord, result.Value);
        Assert.True(result.IncludesValue);
        Assert.Contains(expectedEmptyWord, result.Prompt);
    }

    [Theory]
    [InlineData("de", "achter Januar neunzehnhundertachtzig")]
    [InlineData("en", "January 8, nineteen eighty")]
    [InlineData("fr", "8 janvier 1980")]
    [InlineData("es", "8 de enero de 1980")]
    [InlineData("it", "8 gennaio 1980")]
    public async Task BuildAsync_WhenDateValueStored_ReadsBackSpokenDateNotIsoLiteral(
        string isoCode,
        string expectedSpokenDate)
    {
        // Das gespeicherte ISO-Datum in einen Ansagetext der Sitzungssprache
        // umsetzen. Die tatsächliche Aussprache wird hier nicht geprüft.
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateTypedField(ValueTypeKinds.Date, options: [], speakValueInConfirmation: true),
            capturedValue: "1980-01-08",
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);
            },
            isoCode: isoCode);

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("achter Januar 1980"),
            CancellationToken.None);

        Assert.Equal(expectedSpokenDate, result.Value);
        Assert.True(result.IncludesValue);
        Assert.DoesNotContain("1980-01-08", result.Prompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("de", "14 Uhr 30")]
    [InlineData("en", "2:30 PM")]
    [InlineData("fr", "14 heures 30")]
    [InlineData("es", "las 14 y 30")]
    [InlineData("it", "le 14 e 30")]
    public async Task BuildAsync_WhenTimeValueStored_ReadsBackSpokenTimeNotClockLiteral(
        string isoCode,
        string expectedSpokenTime)
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateTypedField(ValueTypeKinds.Time, options: [], speakValueInConfirmation: true),
            capturedValue: "14:30",
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);
            },
            isoCode: isoCode);

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("halb drei"),
            CancellationToken.None);

        Assert.Equal(expectedSpokenTime, result.Value);
        Assert.True(result.IncludesValue);
    }

    [Theory]
    [InlineData("de", "true", "ja")]
    [InlineData("de", "false", "nein")]
    [InlineData("en", "true", "yes")]
    [InlineData("en", "false", "no")]
    [InlineData("fr", "true", "oui")]
    [InlineData("fr", "false", "non")]
    [InlineData("es", "true", "s\u00ed")]
    [InlineData("es", "false", "no")]
    [InlineData("it", "true", "s\u00ec")]
    [InlineData("it", "false", "no")]
    public async Task BuildAsync_WhenBooleanValueStored_ReadsBackPerLanguageYesNoWordNotEnglishLiteral(
        string isoCode,
        string storedValue,
        string expectedSpokenWord)
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateTypedField(ValueTypeKinds.Boolean, options: [], speakValueInConfirmation: true),
            capturedValue: storedValue,
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);
            },
            isoCode: isoCode);

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest(expectedSpokenWord),
            CancellationToken.None);

        Assert.Equal(expectedSpokenWord, result.Value);
        Assert.True(result.IncludesValue);
        Assert.DoesNotContain(storedValue, result.Prompt, StringComparison.Ordinal);
    }
}
