using Bunit;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class MicrophoneRecorderBrowserSetup
{
    internal static JSRuntimeInvocationHandler<MicrophoneAcquisitionDto> ArrangeAcquiredSession(
        this BunitJSInterop jsInterop)
        => jsInterop.ArrangeAcquisition().SetResult(new MicrophoneAcquisitionDto { SessionId = "1" });

    internal static JSRuntimeInvocationHandler<MicrophoneAcquisitionDto> ArrangeAcquisition(
        this BunitJSInterop jsInterop)
        => jsInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true);
}
