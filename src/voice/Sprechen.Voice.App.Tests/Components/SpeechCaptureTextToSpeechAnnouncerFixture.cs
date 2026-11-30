using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Web.SpeechComponents;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Components;

internal static class SpeechCaptureTextToSpeechAnnouncerFixture
{
    public static ClientMessageBus CreateGermanMessageBus(IServiceCollection services)
    {
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        services.AddSpeechInteractionSignals(messageBus);
        var state = new UserLanguageState();
        state.SetSelectedIsoCode("de");
        services.AddSingleton<IUserLanguageState>(state);
        return messageBus;
    }

    public static RecordingLogger<SpeechCaptureTextToSpeechAnnouncer> RegisterLogger(IServiceCollection services)
    {
        var logger = new RecordingLogger<SpeechCaptureTextToSpeechAnnouncer>();
        services.AddSingleton<ILogger<SpeechCaptureTextToSpeechAnnouncer>>(_ => logger);
        return logger;
    }

    public static string ResolveResourceText(string resourceId, string isoCode)
    {
        Assert.True(VoiceInterfaceModelCatalog.Resources.TryGetResourceText(resourceId, isoCode, out var text));
        return text;
    }
}
