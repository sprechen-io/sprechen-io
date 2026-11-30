using Sprechen.Speech.State;
using Sprechen.Speech.State.Tests.TestDoubles;

namespace Sprechen.Speech.State.Tests;

[Collection(nameof(DialogHostTests))]
public sealed class DialogHostEventDispatchTests
{
    [Fact]
    public async Task DispatchToActiveAsync_SendsOnlyToTopModule()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new RecordingDialogFlow<string>();
        await host.PushAsync(modal);

        await host.DispatchToActiveAsync("hello");

        Assert.Empty(root.Events);
        Assert.Single(modal.Events);
        Assert.Equal("hello", modal.Events[0].Event);
    }

    [Fact]
    public async Task BroadcastAsync_SendsToAllModules()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new RecordingDialogFlow<string>();
        await host.PushAsync(modal);

        await host.BroadcastAsync("broadcast", DispatchMode.Interrupt);

        Assert.Single(root.Events);
        Assert.Single(modal.Events);
        Assert.Equal(DispatchMode.Interrupt, root.Events[0].Mode);
        Assert.Equal(DispatchMode.Interrupt, modal.Events[0].Mode);
        Assert.Equal("broadcast", root.Events[0].Event);
    }

    [Fact]
    public async Task BroadcastAsync_WhenEarlierFlowPopsLaterFlow_SkipsRemovedFlow()
    {
        await using var host = new DialogHost<string>();
        var root = new ControllableDialogFlow<string>
        {
            DispatchCallback = (_, _, cancellationToken) => host.PopAsync(cancellationToken)
        };
        await host.StartAsync(root);

        var modal = new RecordingDialogFlow<string>();
        await host.PushAsync(modal);

        await host.BroadcastAsync("broadcast");

        Assert.Equal(1, host.Depth);
        Assert.Equal(2, root.ActivatedCount);
        Assert.Equal(1, root.DeactivatedCount);
        Assert.True(modal.IsDisposed);
        Assert.Empty(modal.Events);
    }

    [Fact]
    public async Task BroadcastAsync_WhenNotStarted_IsNoOp()
    {
        await using var host = new DialogHost<string>();

        await host.BroadcastAsync("noop");

        Assert.Equal(0, host.Depth);
    }

    [Fact]
    public async Task BroadcastAsync_WhenDisposed_Throws()
    {
        await using var host = new DialogHost<string>();
        await host.StartAsync(new RecordingDialogFlow<string>());

        await host.DisposeAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await host.BroadcastAsync("evt"));
    }

    [Fact]
    public async Task DispatchToActiveAsync_WhenDisposed_Throws()
    {
        await using var host = new DialogHost<string>();
        await host.StartAsync(new RecordingDialogFlow<string>());

        await host.DisposeAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await host.DispatchToActiveAsync("evt"));
    }

    [Fact]
    public async Task DispatchToActiveAsync_WhenNotStarted_Throws()
    {
        await using var host = new DialogHost<string>();

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.DispatchToActiveAsync("evt"));
    }
}
