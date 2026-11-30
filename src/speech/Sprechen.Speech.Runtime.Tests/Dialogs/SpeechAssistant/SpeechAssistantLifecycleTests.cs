using Moq;
using Sprechen.Speech.State;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant.Exceptions;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SpeechAssistantLifecycleTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class SpeechAssistantLifecycleTests
{
    [Fact]
    public async Task EnsureStartedAsync_WhenCalledTwice_StartsHostOnceAndReturnsSameHost()
    {
        var speechCaptureClient = CreateSpeechCaptureClient();
        var context = CreateContext(speechCaptureClient.Object);
        var host = CreateHost();
        var createdHosts = 0;
        var resetCalls = 0;
        await using var lifecycle = new SpeechAssistantLifecycle(
            context,
            () =>
            {
                createdHosts++;
                return host.Object;
            },
            _ => { },
            () => resetCalls++);

        var first = await lifecycle.EnsureStartedAsync(CancellationToken.None);
        var second = await lifecycle.EnsureStartedAsync(CancellationToken.None);

        Assert.Same(first, second);
        Assert.Equal(1, createdHosts);
        Assert.Equal(1, resetCalls);
        host.Verify(
            h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StopAsync_WhenStarted_DetachesHostResetsRuntimeStateStopsCaptureAndDisposesHost()
    {
        var speechCaptureClient = CreateSpeechCaptureClient();
        var context = CreateContext(speechCaptureClient.Object);
        var host = CreateHost();
        var resetCalls = 0;
        await using var lifecycle = new SpeechAssistantLifecycle(
            context,
            () => host.Object,
            _ => { },
            () => resetCalls++);

        await lifecycle.EnsureStartedAsync(CancellationToken.None);

        await lifecycle.StopAsync(CancellationToken.None);

        Assert.Equal(2, resetCalls);
        Assert.Throws<SpeechAssistantNotStartedException>(() => lifecycle.GetStartedHostOrThrow("test"));
        speechCaptureClient.Verify(c => c.StopAsync(It.IsAny<CancellationToken>()), Times.Once);
        host.Verify(h => h.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task StateMachineFault_WhenDisposalHasStarted_DoesNotRunFaultCleanup()
    {
        var timeout = TimeSpan.FromSeconds(5);
        var observerEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var releaseFault = new ManualResetEventSlim();
        var releasedDuringStop = false;
        var speechCaptureClient = CreateSpeechCaptureClient();
        speechCaptureClient.Setup(c => c.StopAsync(It.IsAny<CancellationToken>()))
            .Callback(releaseFault.Set)
            .Returns(Task.CompletedTask);

        var signals = new Mock<ISpeechInteractionSignals>();
        var logger = new StructuredCapturingLogger<ISpeechAssistantService>();
        var context = CreateContext(speechCaptureClient.Object, signals.Object, logger);
        var dialogHost = DialogHostFactory.Create<SpeechAssistantEvent>();
        var host = CreateHost();
        host.Setup(h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()))
            .Returns((IDialogFlow<SpeechAssistantEvent> flow, CancellationToken token) => dialogHost.StartAsync(flow, token));
        host.Setup(h => h.DisposeAsync()).Returns(dialogHost.DisposeAsync);

        var createdHosts = 0;
        var resetCalls = 0;
        var lifecycle = new SpeechAssistantLifecycle(
            context,
            () =>
            {
                createdHosts++;
                return host.Object;
            },
            _ =>
            {
                observerEntered.SetResult();
                // Capture stop releases the in-flight reducer after the lifecycle marks itself disposed.
                releasedDuringStop = releaseFault.Wait(timeout);
                throw new InvalidOperationException("State observer failed during disposal.");
            },
            () => resetCalls++);

        try
        {
            await lifecycle.EnsureStartedAsync(CancellationToken.None);
            await dialogHost.DispatchToActiveAsync(
                new SpeechAssistantVoiceInputPausedEvent(), DispatchMode.Enqueue, CancellationToken.None);
            await observerEntered.Task.WaitAsync(timeout);
        }
        finally
        {
            // The real host joins the reducer runner, including its fault callback.
            await lifecycle.DisposeAsync();
        }

        Assert.True(releasedDuringStop);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => lifecycle.EnsureStartedAsync(CancellationToken.None));
        Assert.Equal(1, createdHosts);
        Assert.Equal(2, resetCalls);
        Assert.Empty(logger.Entries);
        signals.VerifyNoOtherCalls();
        speechCaptureClient.Verify(c => c.StopAsync(It.IsAny<CancellationToken>()), Times.Once);
        host.Verify(h => h.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task FaultedReducer_WhenStarted_PublishesFailureClearsHostAndAllowsRestart()
    {
        var speechCaptureClient = CreateSpeechCaptureClient();
        var messageBus = new SynchronousClientMessageBus();
        var context = CreateContext(speechCaptureClient.Object, messageBus.Signals);
        var firstHost = CreateHost();
        var secondHost = CreateHost();
        var createdHosts = 0;
        var resetCalls = 0;
        IDialogFlow<SpeechAssistantEvent>? capturedFlow = null;
        var activationStates = new List<SpeechAssistantActivationState>();
        var failureTcs = new TaskCompletionSource<SpeechCaptureFailed>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstHostDisposed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        using var activationSubscription = messageBus.Subscribe<SpeechAssistantActivationStateChanged>(message =>
        {
            activationStates.Add(message.State);
            return ValueTask.CompletedTask;
        });
        using var failureSubscription = messageBus.Subscribe<SpeechCaptureFailed>(message =>
        {
            failureTcs.TrySetResult(message);
            return ValueTask.CompletedTask;
        });

        firstHost.Setup(h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()))
            .Callback<IDialogFlow<SpeechAssistantEvent>, CancellationToken>((flow, _) => capturedFlow = flow)
            .Returns(ValueTask.CompletedTask);
        firstHost.Setup(h => h.DisposeAsync())
            .Callback(() => firstHostDisposed.TrySetResult())
            .Returns(ValueTask.CompletedTask);

        await using var lifecycle = new SpeechAssistantLifecycle(
            context,
            () =>
            {
                createdHosts++;
                return createdHosts == 1 ? firstHost.Object : secondHost.Object;
            },
            _ => { },
            () => resetCalls++);

        await lifecycle.EnsureStartedAsync(CancellationToken.None);

        Assert.NotNull(capturedFlow);

        await capturedFlow.DispatchAsync(
            new SpeechAssistantApplicationSelectedEvent("app", "App", 1, null, null),
            DispatchMode.Enqueue,
            CancellationToken.None);

        var failure = await failureTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Throws<SpeechAssistantNotStartedException>(() => lifecycle.GetStartedHostOrThrow("after fault"));
        Assert.Equal(SpeechErrorCode.Unspecified, failure.ErrorCode);
        Assert.Equal("The speech assistant stopped unexpectedly.", failure.Message);
        Assert.Equal([SpeechAssistantActivationState.Failed], activationStates);
        Assert.Equal(2, resetCalls);
        await firstHostDisposed.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var restarted = await lifecycle.EnsureStartedAsync(CancellationToken.None);

        Assert.Same(secondHost.Object, restarted);
        Assert.Equal(2, createdHosts);
        Assert.Equal(3, resetCalls);
    }
}
