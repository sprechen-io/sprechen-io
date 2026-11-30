using Sprechen.Speech.State;
using Sprechen.Speech.State.Tests.TestDoubles;

namespace Sprechen.Speech.State.Tests;

[Collection(nameof(DialogHostTests))]
public sealed class DialogHostPopTests
{
    [Fact]
    public async Task PopAsync_DisposesTop_ReactivatesPrevious_AndCanResumeWithEvent()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new RecordingDialogFlow<string>();
        await host.PushAsync(modal);

        await host.PopAsync(resumeEvent: "resume");

        Assert.Equal(1, host.Depth);
        Assert.True(modal.IsDisposed);
        Assert.Equal(2, root.ActivatedCount);
        Assert.Single(root.Events);
        Assert.Equal("resume", root.Events[0].Event);
    }

    [Fact]
    public async Task PopAsync_WhenNotStarted_IsNoOp()
    {
        await using var host = new DialogHost<string>();

        await host.PopAsync();

        Assert.Equal(0, host.Depth);
    }

    [Fact]
    public async Task PopAsync_WhenOnlyRoot_RemovesRootAndDoesNotDispatchResumeEvent()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);

        await host.PopAsync(resumeEvent: "resume");

        Assert.Equal(0, host.Depth);
        Assert.True(root.IsDisposed);
        Assert.Empty(root.Events);
    }

    [Fact]
    public async Task PopAsync_WhenRemovedFlowDisposeFails_ReactivatesPreviousFlowAndDoesNotThrow()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new ControllableDialogFlow<string> { DisposeException = new InvalidOperationException("dispose") };
        await host.PushAsync(modal);

        await host.PopAsync(resumeEvent: "resume");

        Assert.Equal(1, host.Depth);
        Assert.Equal(2, root.ActivatedCount);
        Assert.Single(root.Events);
        Assert.Equal("resume", root.Events[0].Event);
        Assert.Equal(1, modal.DeactivatedCount);
        Assert.Equal(1, modal.DisposedCount);
    }

    [Fact]
    public async Task PopAsync_WhenNoResumeEvent_DoesNotDispatchResumeEvent()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new RecordingDialogFlow<string>();
        await host.PushAsync(modal);

        await host.PopAsync();

        Assert.Equal(1, host.Depth);
        Assert.Empty(root.Events);
    }

    [Fact]
    public async Task PopAsync_WhenResumeModeIsInterrupt_ResumesWithInterruptMode()
    {
        await using var host = new DialogHost<string>();
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new RecordingDialogFlow<string>();
        await host.PushAsync(modal);

        await host.PopAsync(resumeEvent: "resume", resumeMode: DispatchMode.Interrupt);

        Assert.Equal(1, host.Depth);
        Assert.Single(root.Events);
        Assert.Equal("resume", root.Events[0].Event);
        Assert.Equal(DispatchMode.Interrupt, root.Events[0].Mode);
    }

    [Fact]
    public async Task PopAsync_WhenReactivatingPreviousFlowFails_RestoresPoppedFlow()
    {
        await using var host = new DialogHost<string>();
        var root = new ControllableDialogFlow<string>();
        await host.StartAsync(root);

        var modal = new ControllableDialogFlow<string>();
        await host.PushAsync(modal);

        root.ActivateException = new InvalidOperationException("reactivate");

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await host.PopAsync().AsTask());

        Assert.Equal(2, host.Depth);
        Assert.Equal(2, root.ActivatedCount);
        Assert.Equal(1, root.DeactivatedCount);
        Assert.Equal(2, modal.ActivatedCount);
        Assert.Equal(1, modal.DeactivatedCount);
        Assert.Equal(0, modal.DisposedCount);

        await host.DispatchToActiveAsync("still-active");

        Assert.Single(modal.Events);
        Assert.Empty(root.Events);
        Assert.Equal("still-active", modal.Events[0].Event);
    }
}
