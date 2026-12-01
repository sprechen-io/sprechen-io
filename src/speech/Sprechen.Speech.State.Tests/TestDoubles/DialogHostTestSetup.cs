namespace Sprechen.Speech.State.Tests.TestDoubles;

internal static class DialogHostTestSetup
{
    public static async Task<RecordingDialogFlow<string>> StartRecordingRootAsync(this DialogHost<string> host)
    {
        var root = new RecordingDialogFlow<string>();
        await host.StartAsync(root);
        return root;
    }

    public static async Task<(RecordingDialogFlow<string> Root, RecordingDialogFlow<string> Modal)>
        StartWithRecordingModalAsync(this DialogHost<string> host)
    {
        var root = await host.StartRecordingRootAsync();
        var modal = new RecordingDialogFlow<string>();
        await host.PushAsync(modal);
        return (root, modal);
    }

    public static async Task<ControllableDialogFlow<string>> StartControllableRootAsync(this DialogHost<string> host)
    {
        var root = new ControllableDialogFlow<string>();
        await host.StartAsync(root);
        return root;
    }

    public static async Task<(ControllableDialogFlow<string> Root, ControllableDialogFlow<string> Modal)>
        StartWithControllableModalAsync(this DialogHost<string> host)
    {
        var root = await host.StartControllableRootAsync();
        var modal = new ControllableDialogFlow<string>();
        await host.PushAsync(modal);
        return (root, modal);
    }

    public static ControllableDialogFlow<string> CreateFlowThatFailsActivation()
        => new() { ActivateException = new InvalidOperationException("boom") };

    public static async Task StartAndDisposeAsync(this DialogHost<string> host)
    {
        await host.StartRecordingRootAsync();
        await host.DisposeAsync();
    }
}
