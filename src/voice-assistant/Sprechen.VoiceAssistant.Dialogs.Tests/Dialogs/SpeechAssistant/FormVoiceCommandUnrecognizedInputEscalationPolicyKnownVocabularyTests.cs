using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandUnrecognizedInputEscalationPolicyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandUnrecognizedInputEscalationPolicyTests))]
public sealed class FormVoiceCommandUnrecognizedInputEscalationPolicyKnownVocabularyTests
{
    // Bekanntes, hier jedoch unzulässiges Vokabular wird in der Rückmeldung ausdrücklich benannt.
    [Fact]
    public void ConstrainedField_KnownVocabulary_NamesTheTokenInsteadOfRepeatingTheOptionList()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Enum, options: ColorOptions);

        var prompt = policy.SelectUnrecognizedInputPrompt(
            context, field, "Ja", FormRepairReason.KnownVocabularyInvalidHere,
            offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.Contains("Ja", prompt, StringComparison.Ordinal);
    }

    // Zwei unmittelbar aufeinanderfolgende Meldungen desselben bekannten Wortes erzeugen unterschiedliche Rückfragetexte.
    [Fact]
    public void ConstrainedField_SameKnownToken_IsNamedOnlyOncePerRun()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Enum, options: ColorOptions);

        var first = policy.SelectUnrecognizedInputPrompt(
            context, field, "Ja", FormRepairReason.KnownVocabularyInvalidHere,
            offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);
        var second = policy.SelectUnrecognizedInputPrompt(
            context, field, "Ja", FormRepairReason.KnownVocabularyInvalidHere,
            offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.NotEqual(first, second);
    }

    // Eine nicht passende Option wird nicht im Rückfragetext wiederholt.
    [Fact]
    public void ConstrainedField_MisheardWord_IsStillNeverQuoted()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Enum, options: ColorOptions);

        var prompt = policy.SelectUnrecognizedInputPrompt(
            context, field, "Blaumeise", FormRepairReason.NoMatchingOption,
            offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.DoesNotContain("Blaumeise", prompt, StringComparison.Ordinal);
    }

    // Bei gesperrtem Rücklesen darf auch bekanntes Vokabular nicht als zitierter Eingabewert erscheinen.
    [Fact]
    public void SensitiveField_NeverNamesTheToken_EvenForKnownVocabulary()
    {
        var policy = new FormVoiceCommandUnrecognizedInputEscalationPolicy();
        var context = CreateContext();
        var field = CreateField(ValueTypeKinds.Enum, options: ColorOptions, speakValueInConfirmation: false);

        var prompt = policy.SelectUnrecognizedInputPrompt(
            context, field, "Ja", FormRepairReason.KnownVocabularyInvalidHere,
            offerConstructiveFallback: false, isPrimaryFieldValueEntry: true, isAutoHelpDue: false);

        Assert.DoesNotContain("\u201EJa\u201C", prompt, StringComparison.Ordinal);
    }
}
