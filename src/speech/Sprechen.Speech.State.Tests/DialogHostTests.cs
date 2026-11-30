using Sprechen.Speech.State;
using Sprechen.Speech.State.Tests.TestDoubles;

namespace Sprechen.Speech.State.Tests;

[Collection(nameof(DialogHostTests))]
public sealed class DialogHostTests
{
    [Fact]
    public async Task StartAsync_ActivatesRoot()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();

        await host.StartAsync(root);

        Assert.Equal(1, host.Depth);
        Assert.Equal(1, root.ActivatedCount);
        Assert.Equal(0, root.DeactivatedCount);
    }

    [Fact]
    public async Task StartAsync_WhenActivationFails_DisposesFlowAndResetsDepth()
    {
        await using var host = new DialogHost<string>();
        var root = new ControllableDialogFlow<string> { ActivateException = new InvalidOperationException("boom") };

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.StartAsync(root));

        Assert.Equal(0, host.Depth);
        Assert.Equal(1, root.DisposedCount);
    }

    [Fact]
    public async Task DisposeAsync_BestEffortTeardownWhenCallbacksThrow()
    {
        await using var host = new DialogHost<string>();
        var root = new ControllableDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new ControllableDialogFlow<string>
        {
            DeactivateException = new InvalidOperationException("deactivate"),
            DisposeException = new InvalidOperationException("dispose")
        };
        await host.PushAsync(modal);

        await host.DisposeAsync();

        Assert.Equal(0, host.Depth);
    }

    [Fact]
    public async Task DisposeAsync_WhenHostHasInactiveFlows_DeactivatesOnlyActiveFlow()
    {
        await using var host = new DialogHost<string>();
        var root = new ControllableDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new ControllableDialogFlow<string>();
        await host.PushAsync(modal);

        await host.DisposeAsync();

        Assert.Equal(0, host.Depth);
        Assert.Equal(1, root.ActivatedCount);
        Assert.Equal(1, root.DeactivatedCount);
        Assert.Equal(1, root.DisposedCount);
        Assert.Equal(1, modal.ActivatedCount);
        Assert.Equal(1, modal.DeactivatedCount);
        Assert.Equal(1, modal.DisposedCount);
    }

    [Fact]
    public async Task StartAsync_WhenAlreadyStarted_Throws()
    {
        await using var host = new DialogHost<string>();
        await host.StartAsync(new RecordingDialogFlow<string>());

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.StartAsync(new RecordingDialogFlow<string>()));
    }

    [Fact]
    public async Task PushAsync_WhenCalledFromActivationCallback_ThrowsReentrancyError()
    {
        await using var host = new DialogHost<string>();
        await host.StartAsync(new RecordingDialogFlow<string>());

        var reentrant = new ReentrantDialogFlow<string>(async () =>
        {
            await host.PushAsync(new RecordingDialogFlow<string>());
        });

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.PushAsync(reentrant));

        Assert.Equal(1, host.Depth);
    }

    [Fact]
    public async Task DisposeAsync_WhenCalledFromActivationCallback_ThrowsReentrancyError()
    {
        await using var host = new DialogHost<string>();
        await host.StartAsync(new RecordingDialogFlow<string>());

        var reentrant = new ReentrantDialogFlow<string>(async () =>
        {
            await host.DisposeAsync();
        });

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.PushAsync(reentrant));

        Assert.Equal(1, host.Depth);
    }
}
