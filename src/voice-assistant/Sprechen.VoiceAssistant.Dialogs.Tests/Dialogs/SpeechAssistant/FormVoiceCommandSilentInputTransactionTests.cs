using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;
using Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.Infrastructure;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandSilentInputTransactionTests
{
    [Fact]
    public async Task ExecuteAsync_Replace_AppliesOnFreshRuntimeAndMergesSession()
    {
        IFormDialogRuntime interpreter = FormDialogRuntimeTestFixture.CreateInterpreter();
        var otherForm = new SpeechAssistantFormSessionState(
            ImmutableDictionary.Create<string, string>(StringComparer.Ordinal).Add("kept", "yes"),
            IsSubmitted: false);
        var session = new SpeechAssistantApplicationSessionState(
            ImmutableDictionary.Create<string, SpeechAssistantFormSessionState>(StringComparer.OrdinalIgnoreCase)
                .Add("other", otherForm));
        var request = CreateNameReplacement(session);

        var transaction = CreateTransaction(interpreter, FormDialogRuntimeTestFixture.CreateContract());
        var result = await transaction.ExecuteAsync(request, CancellationToken.None);

        Assert.Equal(FormSilentInputResultKind.Applied, result.Kind);
        Assert.Equal("Ada", result.ApplicationSession!.FormsById["form"].ValuesByVariableId["name"]);
        Assert.Equal("yes", result.ApplicationSession.FormsById["other"].ValuesByVariableId["kept"]);
        Assert.Equal("Ada", (await interpreter.GetValuesSnapshotAsync())["name"]);
    }

    [Fact]
    public async Task ExecuteAsync_WhenFormCannotBeLoaded_ReturnsStateChanged()
    {
        var abandoned = VoiceCommandLifecycleResults.AbandonedWithoutContext(ImmutableDictionary<string, string>.Empty);
        var loader = CreateLoader(FormVoiceCommandContextLoadResult.FromAbandoned(abandoned));
        var transaction = new FormVoiceCommandSilentInputTransaction(loader.Object, Mock.Of<IFormDialogRuntimeFactory>());
        var request = CreateNameReplacement(SpeechAssistantApplicationSessionState.Empty);

        var result = await transaction.ExecuteAsync(request, CancellationToken.None);

        Assert.Equal(FormSilentInputResultKind.StateChanged, result.Kind);
        Assert.NotNull(result.Snapshot);
        Assert.Null(result.Eligibility);
    }

    private static FormVoiceCommandSilentInputTransaction CreateTransaction(
        IFormDialogRuntime runtime,
        FormContract contract)
    {
        var form = FormVoiceCommandContextFixture.CreateGermanForm("form", "Formular");
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("app", "Anwendung", form);
        var context = new FormVoiceCommandContext(
            new FormVoiceCommandSessionIdentity("de", "app", "form", []),
            FormVoiceCommandContextFixture.CreateSelection(application, form, contract),
            new FormVoiceCommandValueSnapshot(
                ImmutableDictionary<string, string>.Empty,
                []));

        var loader = CreateLoader(FormVoiceCommandContextLoadResult.FromContext(context));
        var factory = new Mock<IFormDialogRuntimeFactory>(MockBehavior.Strict);
        factory
            .Setup(service => service.Create(
                context,
                It.Is<string>(sessionId => sessionId.StartsWith("silent-input:", StringComparison.Ordinal)),
                It.IsAny<IFormRuleLoopGuardFeedback>()))
            .Returns(runtime);

        return new FormVoiceCommandSilentInputTransaction(loader.Object, factory.Object);
    }

    private static FormSilentInputTransactionRequest CreateNameReplacement(SpeechAssistantApplicationSessionState session)
        => FormSilentInputTransactionRequest.Replace(
            new FormSilentInputFieldIdentity("de", "app", "form", "nameField"),
            SpeechAssistantSilentInputControlKind.Text,
            "Ada",
            session,
            ImmutableDictionary<string, string>.Empty);

    private static Mock<IFormVoiceCommandContextLoader> CreateLoader(FormVoiceCommandContextLoadResult loadResult)
    {
        var loader = new Mock<IFormVoiceCommandContextLoader>(MockBehavior.Strict);
        loader
            .Setup(service => service.LoadAsync(
                "de",
                "app",
                "form",
                It.IsAny<SpeechAssistantApplicationSessionState>(),
                It.IsAny<ImmutableDictionary<string, string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(loadResult);

        return loader;
    }
}
