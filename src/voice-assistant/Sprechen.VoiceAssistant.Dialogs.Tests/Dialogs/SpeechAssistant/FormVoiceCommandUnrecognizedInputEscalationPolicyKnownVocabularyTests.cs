using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandUnrecognizedInputEscalationPolicyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandUnrecognizedInputEscalationPolicyTests))]
public sealed class FormVoiceCommandUnrecognizedInputEscalationPolicyKnownVocabularyTests
{
    // Bekanntes, hier jedoch unzulässiges Vokabular wird in der Rückmeldung ausdrücklich benannt.
    [Fact]
    public void ConstrainedField_KnownVocabulary_NamesTheTokenInsteadOfRepeatingTheOptionList()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum, options: ColorOptions));

        var prompt = turn.SelectPrompt("Ja", FormRepairReason.KnownVocabularyInvalidHere,
            offerConstructiveFallback: false);

        Assert.Contains("Ja", prompt, StringComparison.Ordinal);
    }

    // Zwei unmittelbar aufeinanderfolgende Meldungen desselben bekannten Wortes erzeugen unterschiedliche Rückfragetexte.
    [Fact]
    public void ConstrainedField_SameKnownToken_IsNamedOnlyOncePerRun()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum, options: ColorOptions));

        var first = turn.SelectPrompt("Ja", FormRepairReason.KnownVocabularyInvalidHere,
            offerConstructiveFallback: false);
        var second = turn.SelectPrompt("Ja", FormRepairReason.KnownVocabularyInvalidHere,
            offerConstructiveFallback: false);

        Assert.NotEqual(first, second);
    }

    // Eine nicht passende Option wird nicht im Rückfragetext wiederholt.
    [Fact]
    public void ConstrainedField_MisheardWord_IsStillNeverQuoted()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum, options: ColorOptions));

        var prompt = turn.SelectPrompt("Blaumeise", FormRepairReason.NoMatchingOption,
            offerConstructiveFallback: false);

        Assert.DoesNotContain("Blaumeise", prompt, StringComparison.Ordinal);
    }

    // Bei gesperrtem Rücklesen darf auch bekanntes Vokabular nicht als zitierter Eingabewert erscheinen.
    [Fact]
    public void SensitiveField_NeverNamesTheToken_EvenForKnownVocabulary()
    {
        var turn = CreatePromptTurn(CreateField(ValueTypeKinds.Enum, options: ColorOptions, speakValueInConfirmation: false));

        var prompt = turn.SelectPrompt("Ja", FormRepairReason.KnownVocabularyInvalidHere,
            offerConstructiveFallback: false);

        Assert.DoesNotContain("\u201EJa\u201C", prompt, StringComparison.Ordinal);
    }
}
