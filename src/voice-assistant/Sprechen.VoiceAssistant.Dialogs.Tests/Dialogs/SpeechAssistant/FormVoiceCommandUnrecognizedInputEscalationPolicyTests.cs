using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandUnrecognizedInputEscalationPolicyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandUnrecognizedInputEscalationPolicyTests))]
public sealed class FormVoiceCommandUnrecognizedInputEscalationPolicyTests
{
    [Fact]
    public void SelectUnrecognizedInputPrompt_EscalatesAcrossAttempts()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.String);

        var first = policy.SelectUnrecognizedInputPrompt(context, field, "eins", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "zwei", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var third = policy.SelectUnrecognizedInputPrompt(context, field, "drei", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.NotEqual(first, second);
        Assert.NotEqual(second, third);
        Assert.NotEqual(first, third);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_FirstAttempt_WithTranscript_GroundsWhatWasUnderstood()
    {
        // Schon die erste Rückfrage enthält das vorhandene Transkript, damit die Rückmeldung die erfasste Eingabe benennt.
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.String);
        var expected = FormInputFeedbackPromptBuilder.GetUnrecognizedInputWithTranscriptPrompt(
            context.Contract, context.IsoCode, "Hausnummer sieben", context.VoiceSettings.GetPolitenessLevel());

        var first = policy.SelectUnrecognizedInputPrompt(context, field, "Hausnummer sieben", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Equal(expected, first);
        Assert.Contains("Hausnummer sieben", first, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_FirstAttempt_WithoutTranscript_SpeaksTheTranscriptFreeReAsk()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.String);
        var expected = FormInputFeedbackPromptBuilder.GetUnrecognizedInputPrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        var first = policy.SelectUnrecognizedInputPrompt(context, field, recognizedTranscript: null, FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Equal(expected, first);
        Assert.DoesNotContain("\"\"", first, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_FirstAttempt_WithWhitespaceTranscript_SpeaksTheTranscriptFreeReAsk()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.String);
        var expected = FormInputFeedbackPromptBuilder.GetUnrecognizedInputPrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        var first = policy.SelectUnrecognizedInputPrompt(context, field, "   ", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Equal(expected, first);
        Assert.DoesNotContain("\"\"", first, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_SecondAttempt_EchoesRecognizedTranscript()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.String);

        policy.SelectUnrecognizedInputPrompt(context, field, "egal", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "Hausnummer sieben", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Contains("Hausnummer sieben", second, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_SecondAttempt_WithoutTranscript_DoesNotEchoEmptyQuotes()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.String);

        var first = policy.SelectUnrecognizedInputPrompt(context, field, recognizedTranscript: null, FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, recognizedTranscript: null, FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.DoesNotContain("\"\"", second, StringComparison.Ordinal);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Reset_RestartsTheLadderLikeASuccess()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.String);

        var first = policy.SelectUnrecognizedInputPrompt(context, field, "eins", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        policy.SelectUnrecognizedInputPrompt(context, field, "zwei", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        policy.Reset();
        var afterReset = policy.SelectUnrecognizedInputPrompt(context, field, "eins", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Equal(first, afterReset);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_NewField_RestartsTheLadder()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var fieldA = CreateField(ValueTypeKinds.String, fieldId: "fieldA");
        var fieldB = CreateField(ValueTypeKinds.String, fieldId: "fieldB");

        var firstOnFieldA = policy.SelectUnrecognizedInputPrompt(context, fieldA, "eins", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        policy.SelectUnrecognizedInputPrompt(context, fieldA, "zwei", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var firstOnFieldB = policy.SelectUnrecognizedInputPrompt(context, fieldB, "eins", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Equal(firstOnFieldA, firstOnFieldB);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_FieldWhoseValueMayNotBeSpoken_NeverQuotesTheTranscript()
    {
        // Wenn SpeakValueInConfirmation false ist, enthalten die beiden ersten Rückfragen das Transkript nicht.
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.String, speakValueInConfirmation: false);
        var transcriptFreeFirst = FormInputFeedbackPromptBuilder.GetUnrecognizedInputPrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        var first = policy.SelectUnrecognizedInputPrompt(context, field, "DE89 3704 0044", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(context, field, "DE89 3704 0044", FormRepairReason.UnparsedUtterance, offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Equal(transcriptFreeFirst, first);
        Assert.DoesNotContain("DE89", first, StringComparison.Ordinal);
        Assert.DoesNotContain("DE89", second, StringComparison.Ordinal);
    }
}
