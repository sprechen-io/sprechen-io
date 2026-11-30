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

    public static async Task StartAndDisposeAsync(this DialogHost<string> host)
    {
        await host.StartRecordingRootAsync();
        await host.DisposeAsync();
    }
}
