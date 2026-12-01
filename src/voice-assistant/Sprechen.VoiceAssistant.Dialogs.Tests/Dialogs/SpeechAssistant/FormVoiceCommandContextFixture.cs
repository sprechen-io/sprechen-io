using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandContextFixture
{
    internal static FormVoiceCommandGlobalCommandContext Create(
        FormVoiceCommandGlobalCommandRequest request,
        FormVoiceCommandSelectionContext selection,
        IFormDialogRuntime interpreter,
        string sessionId = "test")
        => Create(
            request,
            selection,
            interpreter,
            new EvaluationSession(sessionId, EvaluationChannel.Voice, "test-app", "form-1"));

    internal static FormVoiceCommandGlobalCommandContext CreateGermanFormContext(
        string commandId,
        FormContract contract,
        EvaluationSession session)
    {
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary<string, string>.Empty);
        var form = CreateGermanForm(contract.FormId.Value, "Formular");
        var application = CreateGermanApplication(contract.ApplicationId, "Anwendung", form);

        return Create(
            new FormVoiceCommandGlobalCommandRequest(commandId, "de", Argument: null),
            CreateSelection(application, form, contract),
            interpreter,
            session);
    }

    private static FormVoiceCommandGlobalCommandContext Create(
        FormVoiceCommandGlobalCommandRequest request,
        FormVoiceCommandSelectionContext selection,
        IFormDialogRuntime interpreter,
        EvaluationSession session)
        => new(
            request,
            selection,
            new FormVoiceCommandGlobalCommandRuntime(
                Interpreter: interpreter,
                Session: session,
                StateTracker: new TestFormVoiceCommandDialogStateTracker()));

    internal static FormVoiceCommandSelectionContext CreateSelection(
        ApplicationDescriptor application,
        FormDescriptor form,
        FormContract contract,
        params string[] completedFormIds)
        => new(
            VoiceSettings: new VoiceDialogSettings(),
            Application: application,
            CompletedFormIds: ImmutableHashSet.CreateRange(StringComparer.OrdinalIgnoreCase, completedFormIds),
            Form: form,
            Contract: contract);

    internal static FormVoiceCommandContext CreateEmptyContext(
        FormVoiceCommandSessionIdentity sessionIdentity,
        VoiceDialogSettings voiceSettings,
        ApplicationDescriptor application,
        FormDescriptor form,
        FormContract contract)
        => new(
            sessionIdentity,
            new FormVoiceCommandSelectionContext(
                VoiceSettings: voiceSettings,
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: contract),
            new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));

    internal static FormDescriptor CreateGermanForm(string formId, string title)
        => new()
        {
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { ["de"] = title },
            Description = new LocalizedText { ["de"] = title },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

    internal static ApplicationDescriptor CreateGermanApplication(
        string applicationId,
        string title,
        params FormDescriptor[] forms)
        => new()
        {
            ApplicationId = applicationId,
            DisplayName = new LocalizedText { ["de"] = title },
            Description = new LocalizedText { ["de"] = title },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = [.. forms]
        };

    internal static FormContract CreateNameFieldContract(string applicationId, string formId)
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Fields = [GermanFormTestBuilder.CreateField("name", "name", "Name", FieldEditability.UserEditable)],
            FieldGroups = [GermanFormTestBuilder.CreateGroup("main", "Main", "name")]
        };
}
