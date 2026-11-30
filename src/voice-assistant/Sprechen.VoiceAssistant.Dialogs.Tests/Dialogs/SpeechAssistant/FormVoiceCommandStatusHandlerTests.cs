using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandStatusHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenSummaryContainsStoredAndSpokenValues_FormatsSummaryAtPromptingBoundary()
    {
        var speechService = new RecordingSpeechService();
        var handler = new FormVoiceCommandStatusHandler(Mock.Of<IEvaluationFormTelemetry>(), speechService);
        var context = CreateContext(
            FormVoiceCommandSummaryContractFixture.CreateSummaryContract(),
            ImmutableDictionary.Create<string, string>()
                .Add("name", "Max")
                .Add("pin", "1234"));

        await handler.HandleAsync(context, CancellationToken.None);

        var call = Assert.Single(speechService.Calls);
        Assert.Equal("Name ist Max. PIN: aus Modell gespeichert.", call.Text);
        Assert.Equal("de", call.IsoCode);
    }

    [Fact]
    public async Task HandleAsync_WhenSummaryIsEmpty_SpeaksEmptySummaryPrompt()
    {
        var speechService = new RecordingSpeechService();
        var handler = new FormVoiceCommandStatusHandler(Mock.Of<IEvaluationFormTelemetry>(), speechService);
        var context = CreateContext(
            FormVoiceCommandSummaryContractFixture.CreateSummaryContract(),
            ImmutableDictionary<string, string>.Empty);

        await handler.HandleAsync(context, CancellationToken.None);

        var call = Assert.Single(speechService.Calls);
        Assert.Equal(FormSummaryPromptBuilder.GetEmptySummaryPrompt(context.Contract, "de", PolitenessLevel.Formal), call.Text);
        Assert.Equal("de", call.IsoCode);
    }

    [Theory]
    [InlineData("de", "achter Januar neunzehnhundertachtzig", "ja")]
    [InlineData("en", "January 8, nineteen eighty", "yes")]
    [InlineData("fr", "8 janvier 1980", "oui")]
    [InlineData("es", "8 de enero de 1980", "sí")]
    [InlineData("it", "8 gennaio 1980", "sì")]
    public async Task HandleAsync_WhenSummaryHasDateAndBooleanValues_SpeaksLocalizedFormsNotRawCanonicalLiterals(
        string isoCode,
        string expectedSpokenDate,
        string expectedYesWord)
    {
        // Die kanonischen Werte werden im angeforderten Zusammenfassungstext als Datum und Ja-Wort der Sitzungssprache dargestellt.
        var speechService = new RecordingSpeechService();
        var handler = new FormVoiceCommandStatusHandler(Mock.Of<IEvaluationFormTelemetry>(), speechService);
        var context = CreateContext(
            FormVoiceCommandSummaryContractFixture.CreateTemporalSummaryContract(),
            ImmutableDictionary.Create<string, string>()
                .Add("birthDate", "1980-01-08")
                .Add("newsletter", "true"),
            isoCode);

        await handler.HandleAsync(context, CancellationToken.None);

        // Die erwartete Trennung zwischen Bezeichnung und Wert folgt der jeweiligen Sprache.
        var separator = isoCode switch { "fr" => " : ", "de" => " ist ", _ => ": " };
        var call = Assert.Single(speechService.Calls);
        Assert.Contains($"Geburtsdatum{separator}{expectedSpokenDate}", call.Text, StringComparison.Ordinal);
        Assert.Contains($"Newsletter{separator}{expectedYesWord}", call.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("1980-01-08", call.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("true", call.Text, StringComparison.Ordinal);
        Assert.Equal(isoCode, call.IsoCode);
    }

    private static FormVoiceCommandGlobalCommandContext CreateContext(
        FormContract contract,
        ImmutableDictionary<string, string> initialValues,
        string isoCode = "de")
    {
        var interpreter = new FormInterpreterRuntimeOwner(contract, requestedIsoCode: isoCode, initialValues);
        var form = FormVoiceCommandContextFixture.CreateGermanForm("form", "Formular");
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("app", "Anwendung", form);
        return FormVoiceCommandContextFixture.Create(
            new FormVoiceCommandGlobalCommandRequest(GlobalCommandIds.Summary, isoCode, Argument: null),
            FormVoiceCommandContextFixture.CreateSelection(application, form, contract),
            interpreter,
            sessionId: "summary-session");
    }
}
