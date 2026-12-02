using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormPromptTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormPromptOwnerTests
{
    [Fact]
    public void InputFeedbackPromptBuilder_UsesModelPromptWhenAvailable()
    {
        var contract = CreatePromptContract(
            FormDialogPromptIds.VoiceInputForbiddenWithFallback,
            "Modell sagt: {{silentInputFallback}}.");

        var result = FormInputModePrompts.GetVoiceInputForbiddenPrompt(
            new FormPromptContext(contract, "de", PolitenessLevel.Formal),
            "Tastatur");

        Assert.Equal("Modell sagt: Tastatur.", result);
    }

    [Fact]
    public void ConfirmationPromptBuilder_InterpolatesConfirmationPrefix()
    {
        var contract = CreatePromptContract(
            FormDialogPromptIds.ReparableConfirmation,
            "{{confirmationPrefix}} aus Modell.");

        var result = FormValueConfirmationPrompts.GetReparableConfirmationPrompt(
            new FormPromptContext(contract, "de", PolitenessLevel.Formal),
            "Name",
            "Max",
            includesValue: true);

        Assert.Equal("Name ist Max aus Modell.", result);
    }

    [Fact]
    public void OptionsPromptBuilder_UsesNoOptionsPromptForEmptyItems()
    {
        var contract = CreatePromptContract(FormDialogPromptIds.OptionsNone, "Keine Modelloptionen.");

        var result = FormOptionsPromptBuilder.FormatOptionsPrompt(
            contract,
            "de",
            PolitenessLevel.Formal,
            []);

        Assert.Equal("Keine Modelloptionen.", result);
    }

    [Fact]
    public void ConstraintViolationPromptFormatter_CombinesMessageAndRemediation()
    {
        var violation = new FormConstraintViolation(
            "field1",
            "constraint1",
            SeverityLevels.Error,
            ConstraintKinds.Required,
            "Feld ist erforderlich.",
            "Bitte eingeben.",
            ConstraintScopes.Field,
            null);

        var result = FormConstraintViolationPromptFormatter.FormatViolationPrompt(
            CreatePromptContract(FormDialogPromptIds.OptionsNone, "Keine Optionen."),
            "de",
            PolitenessLevel.Formal,
            violation,
            new ConstraintViolationRendering(
                FieldLabel: null,
                UnderstoodValue: null,
                IncludesValue: false));

        Assert.Equal("Feld ist erforderlich. Bitte eingeben.", result);
    }
}
