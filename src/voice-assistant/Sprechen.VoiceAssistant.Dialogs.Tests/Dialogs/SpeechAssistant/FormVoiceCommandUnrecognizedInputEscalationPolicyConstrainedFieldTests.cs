using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandUnrecognizedInputEscalationPolicyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandUnrecognizedInputEscalationPolicyTests))]
public sealed class FormVoiceCommandUnrecognizedInputEscalationPolicyConstrainedFieldTests
{
    [Theory]
    // Bei einer nicht zuordenbaren Eingabe nennt die Rückfrage die Optionen und die Auswahl per Nummer in den fünf geprüften Sprachen.
    [InlineData("de", "Nummer")]
    [InlineData("en", "number")]
    [InlineData("fr", "numéro")]
    [InlineData("es", "número")]
    [InlineData("it", "numero")]
    public void ConstrainedField_FirstMiss_NamesOptionsAndNumber_WithoutEchoingTranscript(string isoCode, string numberWord)
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext(isoCode);
        var field = CreateField(ValueTypeKinds.Enum, options: ColorOptions);

        var prompt = policy.SelectUnrecognizedInputPrompt(context, field, "Klar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Contains("Rot", prompt, StringComparison.Ordinal);
        Assert.Contains("Grün", prompt, StringComparison.Ordinal);
        Assert.Contains("Blau", prompt, StringComparison.Ordinal);
        Assert.Contains(numberWord, prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Klar", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstrainedField_SecondMiss_DoesNotEchoTranscript_NamesOptionsInstead()
    {
        // Auch beim zweiten Fehlversuch nennt das Auswahlfeld Optionen, ohne das nicht zugeordnete Transkript zu wiederholen.
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Enum, options: ColorOptions);

        policy.SelectUnrecognizedInputPrompt(context, field, "Klar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "Ja", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.DoesNotContain("Klar", second, StringComparison.Ordinal);
        Assert.DoesNotContain("Ja", second, StringComparison.Ordinal);
        Assert.Contains("Rot", second, StringComparison.Ordinal);
        Assert.Contains("Blau", second, StringComparison.Ordinal);
    }

    [Fact]
    public void MultiSelectField_Miss_AlsoSpeaksCooperativeOptionNaming()
    {
        // Für eine Mehrfachauswahl enthält die Rückfrage ebenfalls Optionen statt des nicht zugeordneten Transkripts.
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Set, options: ColorOptions);

        var prompt = policy.SelectUnrecognizedInputPrompt(context, field, "Klar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Contains("Rot", prompt, StringComparison.Ordinal);
        Assert.Contains("Blau", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Klar", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstrainedAndFreeTextFields_DivergeOnSecondMiss_OnlyFreeTextEchoes()
    {
        // Bei gleicher Rückfragestufe enthält Freitext das Transkript, die geschlossene Auswahl dagegen nicht.
        var context = CreateContext();

        var freeTextPolicy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var freeText = CreateField(ValueTypeKinds.String);
        freeTextPolicy.SelectUnrecognizedInputPrompt(context, freeText, "egal", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var freeTextSecond = freeTextPolicy.SelectUnrecognizedInputPrompt(context, freeText, "Hausnummer sieben", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        var constrainedPolicy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var constrained = CreateField(ValueTypeKinds.Enum, options: ColorOptions);
        constrainedPolicy.SelectUnrecognizedInputPrompt(context, constrained, "egal", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var constrainedSecond = constrainedPolicy.SelectUnrecognizedInputPrompt(context, constrained, "Hausnummer sieben", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Contains("Hausnummer sieben", freeTextSecond, StringComparison.Ordinal);
        Assert.DoesNotContain("Hausnummer sieben", constrainedSecond, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstrainedField_ThirdMiss_StillEscalatesToTheHelpPointer()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Enum, options: ColorOptions);
        var expectedThird = FormInputFeedbackPromptBuilder.GetUnrecognizedInputThirdPrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        policy.SelectUnrecognizedInputPrompt(context, field, "Klar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        policy.SelectUnrecognizedInputPrompt(context, field, "Ja", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var third = policy.SelectUnrecognizedInputPrompt(context, field, "Nein", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: true, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Equal(expectedThird, third);
    }

    [Fact]
    public void ConstrainedField_WithoutOptions_FallsBackToThePlainLadder()
    {
        // Ohne modellierte Optionen bleibt beim Auswahlfeld die Rückfrage mit Transkript erhalten.
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Enum);

        policy.SelectUnrecognizedInputPrompt(context, field, "Klar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "Klar", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Contains("Klar", second, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstrainedField_ReachedViaConfirmationReAsk_DoesNotGetTheCooperativeOptionPrompt()
    {
        // Außerhalb der direkten Werteingabe wird auch am Auswahlfeld die allgemeine Rückfrage ohne Optionsliste verwendet.
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Enum, options: ColorOptions);
        var plainReAsk = FormInputFeedbackPromptBuilder.GetUnrecognizedInputPrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        var prompt = policy.SelectUnrecognizedInputPrompt(
            context, field, recognizedTranscript: null, FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: false, isAutoHelpDue: false);

        Assert.Equal(plainReAsk, prompt);
        Assert.DoesNotContain("Rot", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstrainedField_ReachedViaCommandRecognitionFailure_DoesNotGetTheCooperativeOptionPrompt()
    {
        // Für eine außerhalb der Werteingabe gemeldete Äußerung nennt die allgemeine Rückfrage das Transkript und keine Feldoptionen.
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Enum, options: ColorOptions);
        var plainGroundedReAsk = FormInputFeedbackPromptBuilder.GetUnrecognizedInputWithTranscriptPrompt(
            context.Contract, context.IsoCode, "mach das Fenster zu", context.VoiceSettings.GetPolitenessLevel());

        var prompt = policy.SelectUnrecognizedInputPrompt(
            context, field, "mach das Fenster zu", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: false, isAutoHelpDue: false);

        Assert.Equal(plainGroundedReAsk, prompt);
        Assert.DoesNotContain("Rot", prompt, StringComparison.Ordinal);
    }
}
