using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandUnrecognizedInputEscalationPolicyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandUnrecognizedInputEscalationPolicyTests))]
public sealed class FormVoiceCommandUnrecognizedInputEscalationPolicyFallbackOfferTests
{
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public void SecondFailure_OnDateField_SpeaksTheDateComponentFallbackOffer(string isoCode)
    {
        // Beim zweiten Fehlversuch am Datumsfeld enthält der Text das Angebot zur getrennten Eingabe der Datumsteile.
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Date), isoCode);
        var context = turn.Context;
        var expectedOffer = FormDateComponentPromptBuilder.GetDateComponentEntryAvailablePrompt(
            context.Contract, isoCode, context.VoiceSettings.GetPolitenessLevel());

        turn.SelectPrompt("achter Januar", offerConstructiveFallback: true);
        var second = turn.SelectPrompt("achter Januar", offerConstructiveFallback: true);

        Assert.Contains(expectedOffer, second, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public void SecondFailure_OnFreeTextField_SpeaksTheSpellingFallbackOffer(string isoCode)
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.String), isoCode);
        var context = turn.Context;
        var expectedOffer = FormSpellingOverrideDiscoveryPromptBuilder.GetSpellingOverrideAvailablePrompt(
            context.Contract, isoCode, context.VoiceSettings.GetPolitenessLevel());

        turn.SelectPrompt("unverstaendlich", offerConstructiveFallback: true);
        var second = turn.SelectPrompt("unverstaendlich", offerConstructiveFallback: true);

        Assert.Contains(expectedOffer, second, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public void SecondFailure_OnNumberField_SpeaksTheDigitsFallbackOffer(string isoCode)
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Integer), isoCode);
        var context = turn.Context;
        var expectedOffer = FormDigitsModeDiscoveryPromptBuilder.GetDigitsModeAvailablePrompt(
            context.Contract, isoCode, context.VoiceSettings.GetPolitenessLevel());

        turn.SelectPrompt("sieben", offerConstructiveFallback: true);
        var second = turn.SelectPrompt("sieben", offerConstructiveFallback: true);

        Assert.Contains(expectedOffer, second, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstructiveFallbackOffer_FiresOnceAtSecondFailure_NotOnFirstOrThird()
    {
        // Unter den vier geprüften Rückfragen enthält nur die zweite das alternative Eingabeangebot.
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Date));
        var context = turn.Context;
        var expectedOffer = FormDateComponentPromptBuilder.GetDateComponentEntryAvailablePrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        var first = turn.SelectPrompt("achter Januar", offerConstructiveFallback: true);
        var second = turn.SelectPrompt("achter Januar", offerConstructiveFallback: true);
        var third = turn.SelectPrompt("achter Januar", offerConstructiveFallback: true);
        var fourth = turn.SelectPrompt("achter Januar", offerConstructiveFallback: true);

        Assert.DoesNotContain(expectedOffer, first, StringComparison.Ordinal);
        Assert.Contains(expectedOffer, second, StringComparison.Ordinal);
        Assert.DoesNotContain(expectedOffer, third, StringComparison.Ordinal);
        Assert.DoesNotContain(expectedOffer, fourth, StringComparison.Ordinal);
    }

    [Fact]
    public void SecondFailure_OnDateField_WithoutPrimaryEntryFlag_KeepsThePlainLadder()
    {
        // Ohne Kennzeichnung als direkte Feldeingabe und ohne Freigabe des Alternativangebots bleibt die Rückfrage ohne Modusangebot.
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Date));
        var context = turn.Context;
        var expectedOffer = FormDateComponentPromptBuilder.GetDateComponentEntryAvailablePrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        turn.SelectPrompt("achter Januar", isPrimaryFieldValueEntry: false);
        var second = turn.SelectPrompt("achter Januar", isPrimaryFieldValueEntry: false);

        Assert.Contains("achter Januar", second, StringComparison.Ordinal);
        Assert.DoesNotContain(expectedOffer, second, StringComparison.Ordinal);
    }

    [Theory]
    // Für diese vier Typen verändert die Freigabe eines alternativen Modusangebots den zweiten Rückfragetext nicht.
    [InlineData(ValueTypeKinds.Time)]
    [InlineData(ValueTypeKinds.Enum)]
    [InlineData(ValueTypeKinds.Set)]
    [InlineData(ValueTypeKinds.Boolean)]
    public void SecondFailure_OnTypeWithoutModeSwitch_AppendsNoOffer(string valueTypeKind)
    {
        var context = CreateContext();
        var field = CreateField(valueTypeKind);
        var withOffer = new PromptTurn(context, field);
        var withoutOffer = new PromptTurn(context, field);

        withOffer.SelectPrompt("etwas", offerConstructiveFallback: true);
        var secondWithOffer = withOffer.SelectPrompt("etwas", offerConstructiveFallback: true);

        withoutOffer.SelectPrompt("etwas");
        var secondWithoutOffer = withoutOffer.SelectPrompt("etwas");

        Assert.Equal(secondWithoutOffer, secondWithOffer);
    }
}
