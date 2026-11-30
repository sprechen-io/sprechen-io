using Bunit;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class MicrophoneRecorderBrowserSetup
{
    internal static JSRuntimeInvocationHandler<MicrophoneAcquisitionDto> ArrangeAcquiredSession(
        this BunitJSInterop jsInterop)
    {
        return jsInterop.Setup<MicrophoneAcquisitionDto>("micRecorder.acquire", _ => true)
            .SetResult(new MicrophoneAcquisitionDto { SessionId = "1" });
    }
}
