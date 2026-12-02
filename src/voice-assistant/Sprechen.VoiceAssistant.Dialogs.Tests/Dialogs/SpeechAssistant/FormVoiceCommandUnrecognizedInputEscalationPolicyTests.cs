using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandUnrecognizedInputEscalationPolicyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandUnrecognizedInputEscalationPolicyTests))]
public sealed class FormVoiceCommandUnrecognizedInputEscalationPolicyTests
{
    [Fact]
    public void SelectUnrecognizedInputPrompt_EscalatesAcrossAttempts()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.String));

        var first = turn.SelectPrompt("eins");
        var second = turn.SelectPrompt("zwei");
        var third = turn.SelectPrompt("drei");

        Assert.NotEqual(first, second);
        Assert.NotEqual(second, third);
        Assert.NotEqual(first, third);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_FirstAttempt_WithTranscript_GroundsWhatWasUnderstood()
    {
        // Schon die erste Rückfrage enthält das vorhandene Transkript, damit die Rückmeldung die erfasste Eingabe benennt.
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.String));
        var context = turn.Context;
        var expected = FormRecognitionFeedbackPrompts.GetUnrecognizedInputWithTranscriptPrompt(
            context.Contract, context.IsoCode, "Hausnummer sieben", context.VoiceSettings.GetPolitenessLevel());

        var first = turn.SelectPrompt("Hausnummer sieben");

        Assert.Equal(expected, first);
        Assert.Contains("Hausnummer sieben", first, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_FirstAttempt_WithoutTranscript_SpeaksTheTranscriptFreeReAsk()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.String));
        var context = turn.Context;
        var expected = FormRecognitionFeedbackPrompts.GetUnrecognizedInputPrompt(
            new FormPromptContext(context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel()));

        var first = turn.SelectPrompt(recognizedTranscript: null);

        Assert.Equal(expected, first);
        Assert.DoesNotContain("\"\"", first, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_FirstAttempt_WithWhitespaceTranscript_SpeaksTheTranscriptFreeReAsk()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.String));
        var context = turn.Context;
        var expected = FormRecognitionFeedbackPrompts.GetUnrecognizedInputPrompt(
            new FormPromptContext(context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel()));

        var first = turn.SelectPrompt("   ");

        Assert.Equal(expected, first);
        Assert.DoesNotContain("\"\"", first, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_SecondAttempt_EchoesRecognizedTranscript()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.String));

        turn.SelectPrompt("egal");
        var second = turn.SelectPrompt("Hausnummer sieben");

        Assert.Contains("Hausnummer sieben", second, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectUnrecognizedInputPrompt_SecondAttempt_WithoutTranscript_DoesNotEchoEmptyQuotes()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.String));

        var first = turn.SelectPrompt(recognizedTranscript: null);
        var second = turn.SelectPrompt(recognizedTranscript: null);

        Assert.DoesNotContain("\"\"", second, StringComparison.Ordinal);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Reset_RestartsTheLadderLikeASuccess()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.String));

        var first = turn.SelectPrompt("eins");
        turn.SelectPrompt("zwei");
        turn.Policy.Reset();
        var afterReset = turn.SelectPrompt("eins");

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
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.String, speakValueInConfirmation: false));
        var context = turn.Context;
        var transcriptFreeFirst = FormRecognitionFeedbackPrompts.GetUnrecognizedInputPrompt(
            new FormPromptContext(context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel()));

        var first = turn.SelectPrompt("DE89 3704 0044");
        var second = turn.SelectPrompt("DE89 3704 0044");

        Assert.Equal(transcriptFreeFirst, first);
        Assert.DoesNotContain("DE89", first, StringComparison.Ordinal);
        Assert.DoesNotContain("DE89", second, StringComparison.Ordinal);
    }
}
