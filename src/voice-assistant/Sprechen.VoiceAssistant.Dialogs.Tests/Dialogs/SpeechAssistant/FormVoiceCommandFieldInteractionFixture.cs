using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionFixture
{
    internal static IReadOnlyList<string> SupportedEntryPromptIsoCodes { get; } = [.. LanguageDescriptors.AllIsoCodes];

    // Der Testvertrag stellt ein vorbelegtes, schreibgeschütztes Hinweisfeld vor das bearbeitbare Namensfeld.
    // Er wird lokal aufgebaut und hängt damit nicht von einem veröffentlichten Formular ab.
    internal static FormContract CreateGuidedNamePairContract()
    {
        var stringValueType = JsonDocument.Parse("""{"kind":"string"}""").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("name"),
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("guidanceName"),
                    Name = "guidanceName",
                    ValueType = stringValueType,
                    InitialValue = JsonDocument.Parse("\"Marta\"").RootElement
                },
                new VariableDefinition
                {
                    VariableId = VariableId.From("name"),
                    Name = "name",
                    ValueType = stringValueType
                }
            ],
            Fields =
            [
                GermanFormTestBuilder.CreateField(
                    "guidanceNameField",
                    "guidanceName",
                    "Vorname. Der vorgegebene Wert lautet: Marta.",
                    FieldEditability.ReadOnly),
                GermanFormTestBuilder.CreateField("nameField", "name", "Vorname", FieldEditability.UserEditable)
            ],
            FieldGroups =
            [
                GermanFormTestBuilder.CreateGroup("name", "Schritt 1: Vorname", "guidanceNameField", "nameField")
            ]
        };
    }

    internal static FormContract CreateTwoGuidedGroupsContract()
    {
        var contract = CreateGuidedNamePairContract();
        var stringType = JsonDocument.Parse("""{"kind":"string"}""").RootElement;
        contract.Variables.Add(new VariableDefinition { VariableId = VariableId.From("nextGuidance"), Name = "nextGuidance", ValueType = stringType, InitialValue = JsonDocument.Parse("\"Lea\"").RootElement });
        contract.Variables.Add(new VariableDefinition { VariableId = VariableId.From("next"), Name = "next", ValueType = stringType });
        contract.Fields.Add(GermanFormTestBuilder.CreateField(
            "nextGuidanceField", "nextGuidance", "Zweiter Hinweis", FieldEditability.ReadOnly));
        contract.Fields.Add(GermanFormTestBuilder.CreateField(
            "nextField", "next", "Zweites Feld", FieldEditability.UserEditable));
        contract.FieldGroups.Add(GermanFormTestBuilder.CreateGroup(
            "nextGroup", "Zweiter Schritt", "nextGuidanceField", "nextField"));
        contract.EntryFieldGroupId = FieldGroupId.From("root");
        contract.FieldGroups.Add(new FieldGroupDefinition
        {
            FieldGroupId = FieldGroupId.From("root"), Title = new LocalizedText { ["de"] = "Beide Schritte" },
            Members = [new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("name") }, new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("nextGroup") }]
        });
        return contract;
    }

    internal static FormVoiceCommandContext CreateGuidedNamePairContext()
    {
        var contract = CreateGuidedNamePairContract();
        return CreateContext(contract) with
        {
            FormProjection = new FormSurfaceDefinition(
                "name",
                new Dictionary<string, FormSurfaceFieldGroupInfo>(StringComparer.OrdinalIgnoreCase)
                {
                    ["name"] = new("name", title: "Schritt 1: Vorname")
                },
                [])
        };
    }

    internal static FormVoiceCommandContext CreateGroupEntryContext(string? voiceSummary)
    {
        var contract = CreateMinimalContract();
        return CreateContext(contract) with
        {
            FormProjection = CreateFormProjection(("main", voiceSummary))
        };
    }

    private static FormSurfaceDefinition CreateFormProjection(params (string FieldGroupId, string? VoiceSummary)[] fieldGroups)
    {
        var fieldGroupsById = fieldGroups.ToDictionary(
            fieldGroup => fieldGroup.FieldGroupId,
            fieldGroup => new FormSurfaceFieldGroupInfo(
                fieldGroup.FieldGroupId,
                title: fieldGroup.FieldGroupId,
                voiceSummary: fieldGroup.VoiceSummary),
            StringComparer.OrdinalIgnoreCase);

        return new FormSurfaceDefinition("main", fieldGroupsById, []);
    }

    internal static FormContract CreateMinimalContract(
        IReadOnlyList<string>? preferredInputModes = null,
        PrivacyClass? privacyClass = null,
        SensitiveDataPolicy? sensitiveDataPolicy = null,
        string? formatHint = null)
    {
        var contract = NameFieldFormTestFixture.CreateMinimalContract(
            privacyClass: privacyClass,
            sensitiveDataPolicy: sensitiveDataPolicy);
        contract.Fields[0].PreferredInputModes = preferredInputModes?.ToList();
        if (formatHint is not null)
        {
            contract.Variables[0].ValueType = JsonDocument.Parse(
                $$"""{"kind":"string","formatHint":"{{formatHint}}"}""").RootElement;
        }

        return contract;
    }

    internal static FormContract CreateTeachingContract(params (string FieldId, string ValueTypeJson)[] fields)
    {
        var variables = fields
            .Select(spec => new VariableDefinition
            {
                VariableId = VariableId.From(spec.FieldId),
                Name = spec.FieldId,
                ValueType = JsonDocument.Parse(spec.ValueTypeJson).RootElement
            })
            .ToList();

        var fieldDefinitions = fields
            .Select(spec => new FieldDefinition
            {
                FieldId = FieldId.From(spec.FieldId),
                VariableId = VariableId.From(spec.FieldId),
                Label = CreateLocalizedText(spec.FieldId),
                Editability = FieldEditability.UserEditable
            })
            .ToList();

        var members = fields
            .Select(spec => new FieldGroupMember { Kind = "field", FieldId = FieldId.From(spec.FieldId) })
            .ToList();

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = CreateLocalizedText("Teil 1"),
            SupportedLanguages = [.. SupportedEntryPromptIsoCodes],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables = variables,
            Fields = fieldDefinitions,
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = CreateLocalizedText("Main"),
                    Members = members
                }
            ]
        };
    }

    internal static FormVoiceCommandContext CreateContext(
        FormContract contract,
        string isoCode = "de",
        VoiceDialogSettings? voiceSettings = null)
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From("current"),
            DisplayName = CreateLocalizedText("Teil 1"),
            Description = CreateLocalizedText("Teil 1"),
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = CreateLocalizedText("App"),
            Description = CreateLocalizedText("App"),
            SupportedLanguages = [.. SupportedEntryPromptIsoCodes],
            DefaultLanguage = "de",
            Forms = [form]
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: isoCode,
                ApplicationId: "app",
                FormId: "current",
                WakeWordActivationForms: ["okay"]),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: voiceSettings ?? new VoiceDialogSettings(),
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: contract),
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));
    }

    internal static LocalizedText CreateLocalizedText(string value)
    {
        var text = new LocalizedText();
        foreach (var isoCode in SupportedEntryPromptIsoCodes)
        {
            text[isoCode] = value;
        }

        return text;
    }
}
