using Sprechen.Speech.State;
using Sprechen.Speech.State.Tests.TestDoubles;

namespace Sprechen.Speech.State.Tests;

[Collection(nameof(DialogHostTests))]
public sealed class DialogHostPushAndReplaceTests
{
    [Fact]
    public async Task PushAsync_DeactivatesPrevious_ActivatesNew()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new RecordingDialogFlow<string>();
        await host.PushAsync(modal);

        Assert.Equal(2, host.Depth);
        Assert.Equal(1, root.DeactivatedCount);
        Assert.Equal(1, modal.ActivatedCount);
    }

    [Fact]
    public async Task ReplaceTopAsync_DisposesPreviousTop_AndActivatesNewTop()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);

        var first = new RecordingDialogFlow<string>();
        await host.PushAsync(first);

        var second = new RecordingDialogFlow<string>();
        await host.ReplaceTopAsync(second);

        Assert.Equal(2, host.Depth);
        Assert.True(first.IsDisposed);
        Assert.Equal(1, first.DeactivatedCount);
        Assert.Equal(1, second.ActivatedCount);
        Assert.Equal(1, root.DeactivatedCount);
        Assert.Equal(0, second.DeactivatedCount);
    }

    [Fact]
    public async Task PushAsync_WhenHostIsNotStarted_StartsHostWithFlow()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();

        await host.PushAsync(root);

        Assert.Equal(1, host.Depth);
        Assert.Equal(1, root.ActivatedCount);
    }

    [Fact]
    public async Task PushAsync_WhenNotStartedAndActivationFails_DisposesFlowAndResetsDepth()
    {
        await using var host = new DialogHost<string>();
        var failing = new ControllableDialogFlow<string> { ActivateException = new InvalidOperationException("boom") };

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.PushAsync(failing));

        Assert.Equal(0, host.Depth);
        Assert.Equal(1, failing.DisposedCount);
    }

    [Fact]
    public async Task PushAsync_WhenActivationFails_RestoresPreviousFlowAndDisposesNewFlow()
    {
        await using var host = new DialogHost<string>();
        var root = new ControllableDialogFlow<string>();
        await host.StartAsync(root);

        var failing = new ControllableDialogFlow<string> { ActivateException = new InvalidOperationException("boom") };

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.PushAsync(failing));

        Assert.Equal(1, host.Depth);
        Assert.Equal(2, root.ActivatedCount);
        Assert.Equal(1, root.DeactivatedCount);
        Assert.Equal(1, failing.DisposedCount);
    }

    [Fact]
    public async Task ReplaceTopAsync_WhenActivationFails_RestoresPreviousFlowAndDisposesNewFlow()
    {
        await using var host = new DialogHost<string>();
        var root = new ControllableDialogFlow<string>();
        await host.StartAsync(root);

        var failing = new ControllableDialogFlow<string> { ActivateException = new InvalidOperationException("boom") };

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.ReplaceTopAsync(failing));

        Assert.Equal(1, host.Depth);
        Assert.Equal(2, root.ActivatedCount);
        Assert.Equal(1, root.DeactivatedCount);
        Assert.Equal(1, failing.DisposedCount);
    }

    [Fact]
    public async Task ReplaceTopAsync_WhenPreviousFlowDisposeFails_KeepsReplacementActive()
    {
        await using var host = new DialogHost<string>();
        var root = new ControllableDialogFlow<string> { DisposeException = new InvalidOperationException("dispose") };
        await host.StartAsync(root);

        var replacement = new RecordingDialogFlow<string>();

        await host.ReplaceTopAsync(replacement);
        await host.DispatchToActiveAsync("active");

        Assert.Equal(1, host.Depth);
        Assert.Equal(1, root.DeactivatedCount);
        Assert.Equal(1, root.DisposedCount);
        Assert.Equal(1, replacement.ActivatedCount);
        Assert.Single(replacement.Events);
        Assert.Equal("active", replacement.Events[0].Event);
    }

    [Fact]
    public async Task PushAsync_WhenDisposed_Throws()
    {
        await using var host = new DialogHost<string>();
        await host.StartAsync(new RecordingDialogFlow<string>());

        await host.DisposeAsync();

        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await host.PushAsync(new RecordingDialogFlow<string>()));
    }

    [Fact]
    public async Task ReplaceTopAsync_WhenNotStarted_StartsHostWithModule()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();

        await host.ReplaceTopAsync(root);

        Assert.Equal(1, host.Depth);
        Assert.Equal(1, root.ActivatedCount);
    }

    [Fact]
    public async Task ReplaceTopAsync_WhenNotStartedAndActivationFails_DisposesFlowAndResetsDepth()
    {
        await using var host = new DialogHost<string>();
        var failing = new ControllableDialogFlow<string> { ActivateException = new InvalidOperationException("boom") };

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.ReplaceTopAsync(failing));

        Assert.Equal(0, host.Depth);
        Assert.Equal(1, failing.DisposedCount);
    }
}
