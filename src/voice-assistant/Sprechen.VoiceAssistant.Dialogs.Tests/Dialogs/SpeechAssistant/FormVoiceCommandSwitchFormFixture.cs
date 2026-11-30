using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandSwitchFormFixture
{
    internal static (ApplicationDescriptor Application, FormDescriptor CurrentForm, FormDescriptor TargetForm)
        CreateApplication()
    {
        var part1 = FormVoiceCommandContextFixture.CreateGermanForm("part1", "Teil 1");
        var part2 = FormVoiceCommandContextFixture.CreateGermanForm("part2", "Teil 2");
        part2.PrerequisiteForms = ["part1"];
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("app", "App", part1, part2);

        return (application, part1, part2);
    }

    internal static Mock<IFormVoiceCommandFormMatcher> CreateFormMatcher(
        ApplicationDescriptor application,
        FormDescriptor targetForm)
    {
        var targetName = "Teil 2";
        var formMatcher = new Mock<IFormVoiceCommandFormMatcher>(MockBehavior.Strict);
        formMatcher
            .Setup(m => m.TryResolveFormByArgument(
                application,
                It.IsAny<ImmutableArray<FormDescriptor>>(),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                "teil 2",
                out targetForm,
                out targetName))
            .Returns(true);
        return formMatcher;
    }

    internal static FormVoiceCommandSwitchFormHandler CreateHandler(
        IEvaluationFormTelemetry telemetry,
        IFormVoiceCommandFormMatcher formMatcher,
        IFormVoiceCommandSpeechService speechService)
        => new(
            new FormVoiceCommandSwitchFormNavigationExit(telemetry, speechService),
            new FormVoiceCommandSwitchFormTargetResolver(telemetry, formMatcher, speechService),
            new FormVoiceCommandSwitchFormPrerequisiteGuard(
                telemetry,
                speechService,
                new FormVoiceCommandSwitchFormPrerequisiteResolver()),
            new FormVoiceCommandSwitchFormConfirmationFlow(speechService));

    internal static FormVoiceCommandGlobalCommandContext CreateContext(
        FormVoiceCommandGlobalCommandRequest request,
        ApplicationDescriptor application,
        FormDescriptor currentForm,
        params string[] completedFormIds)
    {
        var contract = FormVoiceCommandContextFixture.CreateNameFieldContract(application.ApplicationId, currentForm.FormId);
        var interpreter = new FormInterpreterRuntimeOwner(contract, requestedIsoCode: "de", new Dictionary<string, string>());
        return FormVoiceCommandContextFixture.Create(
            request,
            FormVoiceCommandContextFixture.CreateSelection(application, currentForm, contract, completedFormIds),
            interpreter);
    }
}
