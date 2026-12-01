using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandAllowBargeInTestContext;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandAllowBargeInHandlerTests
{
    private const string EnabledDe = "Unterbrechung ist jetzt aktiv. Sie können mich beim Sprechen unterbrechen.";
    private const string DisabledDe = "Unterbrechung ist jetzt aus. Ich spreche meine Ansagen zu Ende.";
    private const string AlreadyEnabledDe = "Unterbrechung ist bereits aktiv.";
    private const string AlreadyDisabledDe = "Unterbrechung ist bereits aus.";
    private const string EnabledEn = "Interruption is now on. You can interrupt me while I am speaking.";

    private readonly Mock<IVoiceDialogSettingsOverrideStore> store = new(MockBehavior.Strict);
    private readonly Mock<IFormVoiceCommandSpeechService> speechService = new(MockBehavior.Strict);
    private readonly FormVoiceCommandAllowBargeInHandler handler;

    public FormVoiceCommandAllowBargeInHandlerTests()
    {
        handler = new FormVoiceCommandAllowBargeInHandler(store.Object, speechService.Object);
    }

    [Fact]
    public async Task HandleAsync_WhenOnCommand_PersistsDeviceOverrideAndAnnouncesEnabled()
    {
        ExpectDeviceOverride(true);
        speechService.ExpectFeedback("de", EnabledDe);
        var context = CreateContext(GlobalCommandIds.AllowBargeInOn, "de", new VoiceDialogSettings { AllowBargeIn = false });

        var result = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        store.VerifyAll();
        speechService.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenOffCommand_PersistsDeviceOverrideAndAnnouncesDisabled()
    {
        ExpectDeviceOverride(false);
        speechService.ExpectFeedback("de", DisabledDe);
        var context = CreateContext(GlobalCommandIds.AllowBargeInOff, "de", new VoiceDialogSettings { AllowBargeIn = true });

        var result = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        store.VerifyAll();
        speechService.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenAlreadyEnabled_AcknowledgesAndDoesNotRewrite()
    {
        speechService.ExpectFeedback("de", AlreadyEnabledDe);
        var context = CreateContext(GlobalCommandIds.AllowBargeInOn, "de", new VoiceDialogSettings { AllowBargeIn = true });

        var result = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        speechService.VerifyAll();
        store.Verify(
            s => s.SetDeviceAllowBargeInOverrideAsync(It.IsAny<bool?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenAlreadyDisabled_AcknowledgesAndDoesNotRewrite()
    {
        speechService.ExpectFeedback("de", AlreadyDisabledDe);
        // Ohne gesetzten Wert gilt Unterbrechung als ausgeschaltet.
        var context = CreateContext(GlobalCommandIds.AllowBargeInOff, "de", new VoiceDialogSettings());

        var result = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        speechService.VerifyAll();
        store.Verify(
            s => s.SetDeviceAllowBargeInOverrideAsync(It.IsAny<bool?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenOnCommandInEnglish_AnnouncesEnabledInEnglish()
    {
        ExpectDeviceOverride(true);
        speechService.ExpectFeedback("en", EnabledEn);
        var context = CreateContext(GlobalCommandIds.AllowBargeInOn, "en", new VoiceDialogSettings { AllowBargeIn = false });

        var result = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        store.VerifyAll();
        speechService.VerifyAll();
    }

    private void ExpectDeviceOverride(bool enabled)
    {
        store.Setup(s => s.SetDeviceAllowBargeInOverrideAsync(enabled, It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
    }
}
