using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandConfirmationValuePresenterData
{
    internal static FormFieldSnapshot CreateField(InputMode inputMode, bool speakValueInConfirmation)
        => new(
            new FormFieldIdentitySnapshot("name", "name", "main"),
            new FormFieldPresentationSnapshot("Main", "Name", HelpText: null, Examples: [], Options: []),
            new FormFieldInteractionSnapshot(
                CodeStyle: false,
                inputMode,
                EditabilityModes.UserEditable,
                ValueTypeKinds.String,
                speakValueInConfirmation));

    internal static FormFieldSnapshot CreateTypedField(
        string valueTypeKind,
        ImmutableArray<FormChoiceOption> options,
        bool speakValueInConfirmation)
        => new(
            new FormFieldIdentitySnapshot("name", "name", "main"),
            new FormFieldPresentationSnapshot("Main", "Auswahl", HelpText: null, Examples: [], Options: options),
            new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode.Voice,
                EditabilityModes.UserEditable,
                valueTypeKind,
                speakValueInConfirmation));

    internal static ImmutableArray<FormChoiceOption> ChannelOptions(string isoCode)
        => ImmutableArray.Create(
            new FormChoiceOption("email", LocalizedChannel("email", isoCode)),
            new FormChoiceOption("phone", LocalizedChannel("phone", isoCode)));

    private static string LocalizedChannel(string code, string isoCode)
        => (code, isoCode) switch
        {
            ("email", "de") => "E-Mail",
            ("email", "en") => "Email",
            ("email", "fr") => "E-mail",
            ("email", "es") => "Correo",
            ("email", "it") => "E-mail",
            ("phone", "de") => "Telefon",
            ("phone", "en") => "Phone",
            ("phone", "fr") => "Téléphone",
            ("phone", "es") => "Teléfono",
            ("phone", "it") => "Telefono",
            _ => code
        };

    internal static FormVoiceCommandContext CreateContext(string isoCode)
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: isoCode,
                ApplicationId: "app",
                FormId: "current",
                WakeWordActivationForms: []),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: new VoiceDialogSettings(),
                Application: new ApplicationDescriptor
                {
                    ApplicationId = "app",
                    DisplayName = new LocalizedText { ["de"] = "App" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms = [form]
                },
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: new FormContract
                {
                    SchemaVersion = "1",
                    ContractVersion = "1",
                    ApplicationId = "app",
                    FormId = FormId.From("current"),
                    DisplayName = new LocalizedText { ["de"] = "Formular" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    StrictLocalization = true
                }),
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));
    }
}
