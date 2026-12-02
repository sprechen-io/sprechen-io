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
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum, options: ColorOptions), isoCode);

        var prompt = turn.SelectPrompt("Klar", offerConstructiveFallback: true);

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
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum, options: ColorOptions));

        turn.SelectPrompt("Klar", offerConstructiveFallback: true);
        var second = turn.SelectPrompt("Ja", offerConstructiveFallback: true);

        Assert.DoesNotContain("Klar", second, StringComparison.Ordinal);
        Assert.DoesNotContain("Ja", second, StringComparison.Ordinal);
        Assert.Contains("Rot", second, StringComparison.Ordinal);
        Assert.Contains("Blau", second, StringComparison.Ordinal);
    }

    [Fact]
    public void MultiSelectField_Miss_AlsoSpeaksCooperativeOptionNaming()
    {
        // Für eine Mehrfachauswahl enthält die Rückfrage ebenfalls Optionen statt des nicht zugeordneten Transkripts.
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Set, options: ColorOptions));

        var prompt = turn.SelectPrompt("Klar");

        Assert.Contains("Rot", prompt, StringComparison.Ordinal);
        Assert.Contains("Blau", prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Klar", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstrainedAndFreeTextFields_DivergeOnSecondMiss_OnlyFreeTextEchoes()
    {
        // Bei gleicher Rückfragestufe enthält Freitext das Transkript, die geschlossene Auswahl dagegen nicht.
        var context = CreateContext();

        var freeText = new PromptTurn(context, CreateField(ValueTypeKinds.String));
        freeText.SelectPrompt("egal");
        var freeTextSecond = freeText.SelectPrompt("Hausnummer sieben");

        var constrained = new PromptTurn(context, CreateField(ValueTypeKinds.Enum, options: ColorOptions));
        constrained.SelectPrompt("egal");
        var constrainedSecond = constrained.SelectPrompt("Hausnummer sieben");

        Assert.Contains("Hausnummer sieben", freeTextSecond, StringComparison.Ordinal);
        Assert.DoesNotContain("Hausnummer sieben", constrainedSecond, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstrainedField_ThirdMiss_StillEscalatesToTheHelpPointer()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum, options: ColorOptions));
        var context = turn.Context;
        var expectedThird = FormRecognitionFeedbackPrompts.GetUnrecognizedInputThirdPrompt(
            context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel());

        turn.SelectPrompt("Klar", offerConstructiveFallback: true);
        turn.SelectPrompt("Ja", offerConstructiveFallback: true);
        var third = turn.SelectPrompt("Nein", offerConstructiveFallback: true);

        Assert.Equal(expectedThird, third);
    }

    [Fact]
    public void ConstrainedField_WithoutOptions_FallsBackToThePlainLadder()
    {
        // Ohne modellierte Optionen bleibt beim Auswahlfeld die Rückfrage mit Transkript erhalten.
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum));

        turn.SelectPrompt("Klar");
        var second = turn.SelectPrompt("Klar");

        Assert.Contains("Klar", second, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstrainedField_ReachedViaConfirmationReAsk_DoesNotGetTheCooperativeOptionPrompt()
    {
        // Außerhalb der direkten Werteingabe wird auch am Auswahlfeld die allgemeine Rückfrage ohne Optionsliste verwendet.
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum, options: ColorOptions));
        var context = turn.Context;
        var plainReAsk = FormRecognitionFeedbackPrompts.GetUnrecognizedInputPrompt(
            new FormPromptContext(context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel()));

        var prompt = turn.SelectPrompt(recognizedTranscript: null, isPrimaryFieldValueEntry: false);

        Assert.Equal(plainReAsk, prompt);
        Assert.DoesNotContain("Rot", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstrainedField_ReachedViaCommandRecognitionFailure_DoesNotGetTheCooperativeOptionPrompt()
    {
        // Für eine außerhalb der Werteingabe gemeldete Äußerung nennt die allgemeine Rückfrage das Transkript und keine Feldoptionen.
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum, options: ColorOptions));
        var context = turn.Context;
        var plainGroundedReAsk = FormRecognitionFeedbackPrompts.GetUnrecognizedInputWithTranscriptPrompt(
            context.Contract, context.IsoCode, "mach das Fenster zu", context.VoiceSettings.GetPolitenessLevel());

        var prompt = turn.SelectPrompt("mach das Fenster zu", isPrimaryFieldValueEntry: false);

        Assert.Equal(plainGroundedReAsk, prompt);
        Assert.DoesNotContain("Rot", prompt, StringComparison.Ordinal);
    }
}
