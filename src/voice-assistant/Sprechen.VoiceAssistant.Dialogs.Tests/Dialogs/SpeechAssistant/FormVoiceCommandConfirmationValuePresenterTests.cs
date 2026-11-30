using System.Collections.Immutable;
using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmationValuePresenterData;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmationValuePresenterFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandConfirmationValuePresenterTests))]
public sealed class FormVoiceCommandConfirmationValuePresenterTests
{
    [Fact]
    public async Task BuildAsync_WhenSpellingReadbackIsAllowed_PresentsCanonicalSpelledValue()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateField(InputMode.Spelling, speakValueInConfirmation: true),
            capturedValue: "ab-1",
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);
            });

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("fallback"),
            CancellationToken.None);

        Assert.Equal("A wie Anton. B wie Berta. Bindestrich. 1 wie eins", result.Value);
        Assert.True(result.IncludesValue);
    }

    [Fact]
    public async Task BuildAsync_WhenDigitsReadbackIsAllowed_PresentsValueDigitByDigit()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(
            CreateField(InputMode.Digits, speakValueInConfirmation: true),
            capturedValue: "123456",
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);
            });

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("fallback"),
            CancellationToken.None);

        Assert.Equal("1 2 3 4 5 6", result.Value);
        Assert.True(result.IncludesValue);
    }

    [Theory]
    [InlineData("de", "Grün")]
    [InlineData("en", "Green")]
    [InlineData("fr", "Vert")]
    [InlineData("es", "Verde")]
    [InlineData("it", "Verde")]
    public async Task BuildAsync_WhenEnumValueSelected_ReadsBackLocalizedOptionLabelNotCanonicalCode(
        string isoCode,
        string expectedLabel)
    {
        // Gespeicherte Optionscodes anhand der bereitgestellten lokalisierten
        // Bezeichnungen in einen Ansagetext umsetzen.
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var options = ImmutableArray.Create(
            new FormChoiceOption("red", LocalizedColor("red", isoCode)),
            new FormChoiceOption("green", LocalizedColor("green", isoCode)),
            new FormChoiceOption("blue", LocalizedColor("blue", isoCode)));
        var turnContext = CreateTurnContext(
            CreateTypedField(ValueTypeKinds.Enum, options, speakValueInConfirmation: true),
            capturedValue: "green",
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);
            },
            isoCode: isoCode);

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("green"),
            CancellationToken.None);

        Assert.Equal(expectedLabel, result.Value);
        Assert.True(result.IncludesValue);
    }

    [Theory]
    [InlineData("de", "E-Mail, Telefon")]
    [InlineData("en", "Email, Phone")]
    [InlineData("fr", "E-mail, Téléphone")]
    [InlineData("es", "Correo, Teléfono")]
    [InlineData("it", "E-mail, Telefono")]
    public async Task BuildAsync_WhenSetValueSelected_ReadsBackLocalizedLabelsForEveryCode(
        string isoCode,
        string expectedLabels)
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var options = ChannelOptions(isoCode);
        var turnContext = CreateTurnContext(
            CreateTypedField(ValueTypeKinds.Set, options, speakValueInConfirmation: true),
            capturedValue: "email|phone",
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);
            },
            isoCode: isoCode);

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("email"),
            CancellationToken.None);

        Assert.Equal(expectedLabels, result.Value);
        Assert.DoesNotContain("|", result.Value, StringComparison.Ordinal);
        Assert.True(result.IncludesValue);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task BuildAsync_WhenLoneAcronymSetOptionSelected_ReadsBackTheLabelNotThePhoneticSpellOut(string isoCode)
    {
        // Eine aus dem Optionskatalog aufgelöste Bezeichnung bleibt als solche
        // erhalten, auch wenn sie nur aus Großbuchstaben besteht. Der echte
        // Buchstabierformatter macht eine versehentliche Umwandlung im Test sichtbar.
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var options = ImmutableArray.Create(
            new FormChoiceOption("sms", "SMS"),
            new FormChoiceOption("email", "E-Mail"));
        var turnContext = CreateTurnContext(
            CreateTypedField(ValueTypeKinds.Set, options, speakValueInConfirmation: true),
            capturedValue: "sms",
            configurePrivacy: privacy =>
            {
                privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);
            },
            isoCode: isoCode);

        var result = await presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("sms"),
            CancellationToken.None);

        Assert.Equal("SMS", result.Value);
        Assert.DoesNotContain("wie", result.Value, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Samuel", result.Value, StringComparison.Ordinal);
        Assert.True(result.IncludesValue);
    }

    private static string LocalizedColor(string code, string isoCode)
        => (code, isoCode) switch
        {
            ("red", "de") => "Rot",
            ("red", "en") => "Red",
            ("red", "fr") => "Rouge",
            ("red", "es") => "Rojo",
            ("red", "it") => "Rosso",
            ("green", "de") => "Grün",
            ("green", "en") => "Green",
            ("green", "fr") => "Vert",
            ("green", "es") => "Verde",
            ("green", "it") => "Verde",
            ("blue", "de") => "Blau",
            ("blue", "en") => "Blue",
            ("blue", "fr") => "Bleu",
            ("blue", "es") => "Azul",
            ("blue", "it") => "Blu",
            _ => code
        };
}
