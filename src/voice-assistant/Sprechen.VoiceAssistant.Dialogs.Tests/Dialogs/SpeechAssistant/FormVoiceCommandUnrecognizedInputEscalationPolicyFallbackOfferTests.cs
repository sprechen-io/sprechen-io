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
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext(isoCode);
        var field = CreateField(ValueTypeKinds.Date);
        var expectedOffer = FormDateComponentPromptBuilder.GetDateComponentEntryAvailablePrompt(
            context.Contract, isoCode, context.VoiceSettings.GetPolitenessLevel());

        policy.SelectUnrecognizedInputPrompt(context, field, "achter Januar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "achter Januar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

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
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext(isoCode);
        var field = CreateField(ValueTypeKinds.String);
        var expectedOffer = FormSpellingOverrideDiscoveryPromptBuilder.GetSpellingOverrideAvailablePrompt(
            context.Contract, isoCode, context.VoiceSettings.GetPolitenessLevel());

        policy.SelectUnrecognizedInputPrompt(context, field, "unverstaendlich", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "unverstaendlich", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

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
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext(isoCode);
        var field = CreateField(ValueTypeKinds.Integer);
        var expectedOffer = FormDigitsModeDiscoveryPromptBuilder.GetDigitsModeAvailablePrompt(
            context.Contract, isoCode, context.VoiceSettings.GetPolitenessLevel());

        policy.SelectUnrecognizedInputPrompt(context, field, "sieben", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "sieben", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Contains(expectedOffer, second, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstructiveFallbackOffer_FiresOnceAtSecondFailure_NotOnFirstOrThird()
    {
        // Unter den vier geprüften Rückfragen enthält nur die zweite das alternative Eingabeangebot.
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Date);
        var expectedOffer = FormDateComponentPromptBuilder.GetDateComponentEntryAvailablePrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        var first = policy.SelectUnrecognizedInputPrompt(context, field, "achter Januar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "achter Januar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var third = policy.SelectUnrecognizedInputPrompt(context, field, "achter Januar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var fourth = policy.SelectUnrecognizedInputPrompt(context, field, "achter Januar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.DoesNotContain(expectedOffer, first, StringComparison.Ordinal);
        Assert.Contains(expectedOffer, second, StringComparison.Ordinal);
        Assert.DoesNotContain(expectedOffer, third, StringComparison.Ordinal);
        Assert.DoesNotContain(expectedOffer, fourth, StringComparison.Ordinal);
    }

    [Fact]
    public void SecondFailure_OnDateField_WithoutPrimaryEntryFlag_KeepsThePlainLadder()
    {
        // Ohne Kennzeichnung als direkte Feldeingabe und ohne Freigabe des Alternativangebots bleibt die Rückfrage ohne Modusangebot.
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Date);
        var expectedOffer = FormDateComponentPromptBuilder.GetDateComponentEntryAvailablePrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        policy.SelectUnrecognizedInputPrompt(context, field, "achter Januar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: false, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "achter Januar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: false, isAutoHelpDue: false);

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
        var withOffer = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var withoutOffer = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(valueTypeKind);

        withOffer.SelectUnrecognizedInputPrompt(context, field, "etwas", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var secondWithOffer = withOffer.SelectUnrecognizedInputPrompt(context, field, "etwas", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        withoutOffer.SelectUnrecognizedInputPrompt(context, field, "etwas", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var secondWithoutOffer = withoutOffer.SelectUnrecognizedInputPrompt(context, field, "etwas", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Equal(secondWithoutOffer, secondWithOffer);
    }
}
