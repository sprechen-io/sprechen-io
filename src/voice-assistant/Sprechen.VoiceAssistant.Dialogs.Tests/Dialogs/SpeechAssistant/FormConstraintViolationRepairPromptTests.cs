using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormPromptTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormPromptCategoryTestCollection.Name)]
public sealed class FormConstraintViolationRepairPromptTests
{
    [Fact]
    public void FormatViolationPrompt_WithRemediation_CombinesMessageAndRemediation()
    {
        var violation = CreateRequiredFieldViolation("Bitte geben Sie einen Wert ein.");

        var result = FormConstraintViolationPromptFormatter.FormatViolationPrompt(
            CreateRepairPromptContract(),
            "de",
            PolitenessLevel.Formal,
            violation,
            fieldLabel: null,
            understoodValue: null,
            includesValue: false);

        Assert.Contains("Feld ist erforderlich", result);
        Assert.Contains("Bitte geben Sie einen Wert ein", result);
    }

    [Fact]
    public void FormatViolationPrompt_WithoutRemediation_AppendsTheGenericRepairPrompt()
    {
        // Ohne modellierten Korrekturhinweis wird eine allgemeine Aufforderung zur erneuten
        // Eingabe ergänzt. Die Entscheidung hängt von der Textquelle ab, nicht von einer
        // inhaltlichen Bewertung der Meldung; weitere Fälle stehen in FormConstraintViolationPromptFormatterTests.
        var violation = CreateRequiredFieldViolation(null);

        var result = FormConstraintViolationPromptFormatter.FormatViolationPrompt(
            CreateRepairPromptContract(),
            "de",
            PolitenessLevel.Formal,
            violation,
            fieldLabel: null,
            understoodValue: null,
            includesValue: false);

        Assert.Equal("Feld ist erforderlich. Bitte nennen Sie einen neuen Wert.", result);
    }

    [Fact]
    public void FormatViolationPrompt_WithWhitespaceRemediation_AppendsTheGenericRepairPrompt()
    {
        var violation = CreateRequiredFieldViolation("   ");

        var result = FormConstraintViolationPromptFormatter.FormatViolationPrompt(
            CreateRepairPromptContract(),
            "de",
            PolitenessLevel.Formal,
            violation,
            fieldLabel: null,
            understoodValue: null,
            includesValue: false);

        Assert.Equal("Feld ist erforderlich. Bitte nennen Sie einen neuen Wert.", result);
    }

    [Fact]
    public void FormatViolationPrompt_WithFieldLabelAndValue_PrefixesUnderstoodValueContextSentence()
    {
        var violation = new FormConstraintViolation(
            "birthDate",
            "c-date-future",
            "error",
            "future",
            "Das Datum muss in der Zukunft liegen.",
            "Bitte nennen Sie ein Datum in der Zukunft.",
            ConstraintScopes.Field,
            null);

        var result = FormConstraintViolationPromptFormatter.FormatViolationPrompt(
            CreateRepairPromptContract(),
            "de",
            PolitenessLevel.Formal,
            violation,
            fieldLabel: "Geburtsdatum",
            understoodValue: "13. Mai 2026",
            includesValue: true);

        Assert.Equal(
            "Für Geburtsdatum habe ich 13. Mai 2026 verstanden. Das Datum muss in der Zukunft liegen. Bitte nennen Sie ein Datum in der Zukunft.",
            result);
    }

    [Fact]
    public void FormatViolationPrompt_WithMissingModeledMessage_SpeaksGenericFallbackAndNeverTheConstraintId()
    {
        var violation = new FormConstraintViolation(
            "iban",
            "c-iban-format",
            "error",
            "pattern",
            string.Empty,
            null,
            ConstraintScopes.Field,
            null);

        var result = FormConstraintViolationPromptFormatter.FormatViolationPrompt(
            CreateRepairPromptContract(),
            "de",
            PolitenessLevel.Formal,
            violation,
            fieldLabel: "IBAN",
            understoodValue: null,
            includesValue: false);

        Assert.DoesNotContain("c-iban-format", result);
        Assert.Contains("Die Eingabe ist ungültig", result);
        Assert.Contains("IBAN", result);
    }

    [Fact]
    public void FormatViolationPrompt_WhenPrivacyForbidsValue_NamesFieldButNeverSpeaksTheValue()
    {
        var violation = new FormConstraintViolation(
            "password",
            "c-password-strength",
            "error",
            "pattern",
            "Das Passwort ist zu schwach.",
            null,
            ConstraintScopes.Field,
            null);

        var result = FormConstraintViolationPromptFormatter.FormatViolationPrompt(
            CreateRepairPromptContract(),
            "de",
            PolitenessLevel.Formal,
            violation,
            fieldLabel: "Passwort",
            understoodValue: "geheim123",
            includesValue: false);

        Assert.Contains("Passwort", result);
        Assert.DoesNotContain("geheim123", result);
    }

    [Fact]
    public void FormatViolationPrompt_NullViolation_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => FormConstraintViolationPromptFormatter.FormatViolationPrompt(
            CreateRepairPromptContract(),
            "de",
            PolitenessLevel.Formal,
            violation: null!,
            fieldLabel: null,
            understoodValue: null,
            includesValue: false));
    }

    private static FormContract CreateRepairPromptContract()
        => CreatePromptContract(FormDialogPromptIds.OptionsNone, "Keine Optionen.");

    private static FormConstraintViolation CreateRequiredFieldViolation(string? remediation)
        => new(
            "field1",
            "constraint1",
            "error",
            "required",
            "Feld ist erforderlich.",
            remediation,
            ConstraintScopes.Field,
            null);
}
